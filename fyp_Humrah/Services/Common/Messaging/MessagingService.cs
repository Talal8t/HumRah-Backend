using System.Data;
using fyp_Humrah.Data;
using fyp_Humrah.DTOs.Messaging;
using fyp_Humrah.DTOs.Notifications;
using fyp_Humrah.Services.Common.Notifications;
using fyp_Humrah.Services.Common.RealTime;
using fyp_Humrah.Services.RideManagement.DriverRide;
using Microsoft.EntityFrameworkCore;
using BookingEntity = fyp_Humrah.Models.RideBooking;
using MessageEntity = fyp_Humrah.Models.RideMessage;
using RideEntity = fyp_Humrah.Models.RideShare;

namespace fyp_Humrah.Services.Common.Messaging
{
    public class RideMessagingService : IRideMessagingService
    {
        private readonly customDbContext _db;
        private readonly INotificationService _notifications;
        private readonly IRealtimeService _realtime;

        // Dependency injection: existing scoped services reuse karna.
        public RideMessagingService(customDbContext db,
            INotificationService notifications,
            IRealtimeService realtime)
        {
            _db = db;
            _notifications = notifications;
            _realtime = realtime;
        }

        // 1. Conversation inbox
        public async Task<ConversationPageDto> GetConversationsAsync(
            int userId, int? beforeBookingId = null, int take = 20)
        {
            ValidatePage(take, beforeBookingId, null);

            // Join: booking ke saath actual ride ka driver retrieve karna.
            // Caller ko sirf apni driver/rider bookings milengi.
            var query = from booking in _db.Set<BookingEntity>()
                            .AsNoTracking()
                        join ride in _db.Set<RideEntity>().AsNoTracking()
                            on (int?)booking.RideShareId
                            equals (int?)ride.RideShareId
                        where ride.DriverUserId > 0 &&
                              booking.RiderUserId > 0 &&
                              ride.DriverUserId != booking.RiderUserId &&
                              (ride.DriverUserId == userId ||
                               booking.RiderUserId == userId) &&
                              (booking.BookingStatus == "Confirmed" ||
                               booking.BookingStatus == "Arrived" ||
                               booking.BookingStatus == "PickedUp" ||
                               booking.BookingStatus == "Completed" ||
                               booking.BookingStatus == "Cancelled" ||
                               booking.BookingStatus == "NoShow")
                        select new { Ride = ride, Booking = booking };

            if (beforeBookingId.HasValue)
                query = query.Where(x => x.Booking.BookingId <
                    beforeBookingId.Value);

            // Take + 1 se pata chalta hai agla page available hai.
            var rows = await query.OrderByDescending(x =>
                x.Booking.BookingId).Take(take + 1).ToListAsync();
            bool more = rows.Count > take;
            var result = new ConversationPageDto();

            // FYP ke liye simple bounded loop; max 50 bookings per page.
            // Large scale par unread/latest ko grouped SQL query banayenge.
            foreach (var row in rows.Take(take))
            {
                int driver = Convert.ToInt32(row.Ride.DriverUserId);
                int rider = Convert.ToInt32(row.Booking.RiderUserId);
                int other = userId == driver ? rider : driver;
                var messages = ChatQuery(row.Ride.RideShareId,
                    row.Booking.BookingId, driver, rider).AsNoTracking();
                var last = await messages.OrderByDescending(m =>
                    m.MessageId).FirstOrDefaultAsync();
                int unread = await messages.CountAsync(m =>
                    m.RecipientUserId == userId && m.ReadAt == null);

                result.Items.Add(new ConversationDto
                {
                    RideShareId = row.Ride.RideShareId,
                    BookingId = row.Booking.BookingId,
                    OtherUserId = other,
                    RideStatus = row.Ride.RideStatus ?? "",
                    BookingStatus = row.Booking.BookingStatus ?? "",
                    CanSend = CanSend(row.Ride, row.Booking),
                    UnreadCount = unread,
                    LastMessage = last == null ? null : Map(last, userId)
                });
            }
            if (more && result.Items.Count > 0)
                result.NextBeforeBookingId = result.Items.Last().BookingId;
            return result;
        }

        // 2. Chat history aur new-message synchronization
        public async Task<RideMessagePageDto> GetMessagesAsync(int userId,
            int rideId, int bookingId, int? beforeId = null,
            int? afterId = null, int take = 30)
        {
            ValidatePage(take, beforeId, afterId);

            // Read operation bhi ownership check karegi.
            // Same lock se lifecycle ke saath consistent CanSend milta hai.
            await using var transaction = await _db.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireRideAsync(_db, rideId);
            var ride = await LockRideAsync(rideId);
            var booking = await GetBookingAsync(ride, bookingId, userId);
            int driver = Convert.ToInt32(ride.DriverUserId);
            int rider = Convert.ToInt32(booking.RiderUserId);
            var query = ChatQuery(rideId, bookingId, driver, rider)
                .AsNoTracking();

            if (beforeId.HasValue)
                query = query.Where(m => m.MessageId < beforeId.Value);
            if (afterId.HasValue)
                query = query.Where(m => m.MessageId > afterId.Value);

            // Older history descending ID se; new messages ascending ID se.
            var ordered = afterId.HasValue
                ? query.OrderBy(m => m.MessageId)
                : query.OrderByDescending(m => m.MessageId);
            var rows = await ordered.Take(take + 1).ToListAsync();
            bool more = rows.Count > take;
            var items = rows.Take(take).OrderBy(m => m.MessageId)
                .Select(m => Map(m, userId)).ToList();

            var result = new RideMessagePageDto
            {
                RideShareId = rideId,
                BookingId = bookingId,
                OtherUserId = userId == driver ? rider : driver,
                CanSend = CanSend(ride, booking),
                Items = items,
                HasMore = more,
                NextBeforeId = !afterId.HasValue && more && items.Count > 0
                    ? items.First().MessageId : null,
                LastMessageId = items.Count > 0
                    ? items.Last().MessageId : null
            };
            await transaction.CommitAsync();
            return result;
        }

        // 3. Send private text message
        public async Task<RideMessageDto> SendAsync(int userId, int rideId,
            int bookingId, SendRideMessageDto input)
        {
            string text = MessageIdempotencyPolicy.Validate(_db.MessageIdempotencyEnabled,
                input.ClientMessageId, input.MessageText);
            try
            {
                return await SendOnceAsync(userId, rideId, bookingId, input, text);
            }
            catch (DbUpdateException ex) when (_db.MessageIdempotencyEnabled &&
                input.ClientMessageId.HasValue && MessageIdempotencyPolicy.IsIdentifierConflict(ex))
            {
                // Failed transaction helper mein rollback/dispose ho chuki hai.
                // Fresh transaction authorization aur committed row dobara verify karega.
                await using var retry = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireRideAsync(_db, rideId);
                var ride = await LockRideAsync(rideId);
                var booking = await GetBookingAsync(ride, bookingId, userId);
                var existing = await FindRetryAsync(userId, ride, booking, input.ClientMessageId, text);
                if (existing == null) throw;
                await retry.CommitAsync();
                return existing; // Retry par notification ya SignalR hint dobara nahi.
            }
        }
        private async Task<RideMessageDto?> FindRetryAsync(int userId, RideEntity ride,
            BookingEntity booking, Guid? clientId, string text)
        {
            if (!_db.MessageIdempotencyEnabled || !clientId.HasValue) return null;
            // Sender UUID ki missing-key range par update lock: do readers insert par deadlock na karein.
            var existing = await _db.RideMessages.FromSqlInterpolated($@"SELECT * FROM dbo.RideMessage
                WITH (UPDLOCK, HOLDLOCK) WHERE SenderUserId={userId} AND ClientMessageId={clientId.Value}")
                .AsNoTracking().SingleOrDefaultAsync();
            if (existing == null) return null;
            int recipient = userId == ride.DriverUserId
                ? Convert.ToInt32(booking.RiderUserId) : Convert.ToInt32(ride.DriverUserId);
            MessageIdempotencyPolicy.ValidateRetry(existing, userId, ride.RideShareId,
                booking.BookingId, recipient, text);
            return Map(existing, userId);
        }
        private async Task<RideMessageDto> SendOnceAsync(int userId, int rideId,
            int bookingId, SendRideMessageDto input, string text)
        {
            // Rollback ke baad sirf is attempt ki tracked rows detach karni hain.
            var prior = _db.ChangeTracker.Entries().Select(e => e.Entity)
                .ToHashSet(ReferenceEqualityComparer.Instance);
            // Transaction: message aur notification dono save honge
            // ya dono rollback honge. Half-success avoid karna hai.
            await using var transaction = await _db.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireRideAsync(_db, rideId);
            var ride = await LockRideAsync(rideId);
            var booking = await GetBookingAsync(ride, bookingId, userId);

            var existing = await FindRetryAsync(userId, ride, booking, input.ClientMessageId, text);
            if (existing != null)
            {
                // Authorized committed retry terminal ride par bhi mil sakti hai.
                await transaction.CommitAsync();
                return existing;
            }
            // Terminal ride/booking mein naya message nahi bhejna.
            if (!CanSend(ride, booking))
                throw new RideOperationException(409,
                    "This conversation is closed for new messages.");

            int driver = Convert.ToInt32(ride.DriverUserId);
            int rider = Convert.ToInt32(booking.RiderUserId);
            int recipient = userId == driver ? rider : driver;
            var message = new MessageEntity
            {
                RideShareId = rideId,
                BookingId = bookingId,
                ClientMessageId = _db.MessageIdempotencyEnabled ? input.ClientMessageId : null,
                SenderUserId = userId,
                RecipientUserId = recipient,
                MessageText = text,
                SentAt = DateTime.UtcNow,
                ReadAt = null
            };
            try
            {
                _db.Set<MessageEntity>().Add(message);
                // Identity ID database se generate ho jayegi, abhi commit nahi.
                await _db.SaveChangesAsync();

                // Transactional outbox: existing notification service ko
                // same DbContext transaction mein call karna.
                // DedupKey same message ki notification duplicate nahi hone deta.
                // Notification preview mein private chat text expose nahi karna.
                await _notifications.EnqueueAsync(new CreateNotificationDto
                {
                    UserId = recipient,
                    RideShareId = rideId,
                    BookingId = bookingId,
                    NotificationType = "NewMessage",
                    DedupKey = $"message:{message.MessageId}",
                    Title = "New message",
                    Message = "You have a new message in your ride conversation."
                });
                await _db.SaveChangesAsync();
                await transaction.CommitAsync();

            }
            catch (Exception original)
            {
                try { await transaction.RollbackAsync(); }
                catch (InvalidOperationException) when (MessageIdempotencyPolicy.SqlErrorNumber(original) == 1205)
                {
                    // Deadlock victim ka transaction SQL Server pehle hi rollback kar chuka hota hai.
                }
                finally
                {
                    foreach (var entry in _db.ChangeTracker.Entries().ToList())
                        if (!prior.Contains(entry.Entity)) entry.State = EntityState.Detached;
                }
                throw;
            }
            // IRealtimeService internally IHubContext use karta hai.
            // RealtimeChanged / Messages sirf refresh hint hai.
            // Client authenticated GET se actual text retrieve karega.
            // Commit ke baad send: rollback hua data broadcast nahi hoga.
            await _realtime.UserChangedAsync(userId, "Messages");
            await _realtime.UserChangedAsync(recipient, "Messages");
            return Map(message, userId);
        }

        // 4. Mark incoming messages read through an existing message ID
        public async Task MarkReadAsync(int userId, int rideId,
            int bookingId, MarkMessagesReadDto input)
        {
            if (input.ThroughMessageId <= 0)
                throw new RideOperationException(400,
                    "Invalid message ID.");
            await using var transaction = await _db.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireRideAsync(_db, rideId);
            var ride = await LockRideAsync(rideId);
            var booking = await GetBookingAsync(ride, bookingId, userId);
            int driver = Convert.ToInt32(ride.DriverUserId);
            int rider = Convert.ToInt32(booking.RiderUserId);
            var query = ChatQuery(rideId, bookingId, driver, rider);

            // Anchor: read cursor isi conversation ka hona chahiye.
            // Doosri chat ki ID use karke messages mark nahi kar sakte.
            bool exists = await query.AnyAsync(m =>
                m.MessageId == input.ThroughMessageId);
            if (!exists)
                throw new RideOperationException(404, "Message not found.");

            DateTime now = DateTime.UtcNow;
            // ExecuteUpdate: aik SQL statement mein unread incoming rows
            // update karna; sender apne messages read mark nahi kar sakta.
            // Idempotency: pehle read ho chuke records ka waqt preserve hoga.
            int changed = await query.Where(m =>
                m.RecipientUserId == userId && m.ReadAt == null &&
                m.MessageId <= input.ThroughMessageId)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.ReadAt,
                    (DateTime?)now));
            await transaction.CommitAsync();

            // Read receipt: sender ki UI mein Seen state update hogi.
            // Doosre device par recipient ka unread count bhi refresh hoga.
            if (changed > 0)
            {
                int other = userId == driver ? rider : driver;
                await _realtime.UserChangedAsync(userId, "Messages");
                await _realtime.UserChangedAsync(other, "Messages");
            }
        }

        // 5. Shared conversation filter (defence in depth)
        private IQueryable<MessageEntity> ChatQuery(int rideId,
            int bookingId, int driver, int rider)
        {
            // Booking ID ke saath ride aur dono participant IDs bhi check.
            // Malformed legacy rows ko authorized chat mein include na karna.
            return _db.Set<MessageEntity>().Where(m =>
                m.RideShareId == rideId && m.BookingId == bookingId &&
                ((m.SenderUserId == driver && m.RecipientUserId == rider) ||
                 (m.SenderUserId == rider && m.RecipientUserId == driver)));
        }

        // 6. Same ride lock as booking/lifecycle/tracking
        private async Task<RideEntity> LockRideAsync(int rideId)
        {
            // UPDLOCK: concurrent state update ko serialize karna.
            // HOLDLOCK: transaction end tak lock preserve karna.
            var ride = await _db.Set<RideEntity>()
                .FromSqlInterpolated($@"SELECT * FROM dbo.RideShare
                    WITH (UPDLOCK, HOLDLOCK)
                    WHERE RideShareId = {rideId}")
                .AsNoTracking() // Recovery mein pehle attempt ka tracked snapshot reuse nahi karna.
                .SingleOrDefaultAsync();
            if (ride == null)
                throw new RideOperationException(404, "Ride not found.");
            return ride;
        }

        // 7. Resource-based authorization
        private async Task<BookingEntity> GetBookingAsync(RideEntity ride,
            int bookingId, int userId)
        {
            var booking = await _db.Set<BookingEntity>().AsNoTracking()
                .SingleOrDefaultAsync(b => b.BookingId == bookingId &&
                    b.RideShareId == ride.RideShareId);

            // JWT user ko actual driver ya actual rider hona zaroori hai.
            // Unknown booking aur unauthorized booking dono 404 return.
            if (booking == null || !(ride.DriverUserId > 0) ||
                !(booking.RiderUserId > 0) ||
                ride.DriverUserId == booking.RiderUserId ||
                (ride.DriverUserId != userId &&
                    booking.RiderUserId != userId) ||
                !HasHistoryAccess(booking.BookingStatus))
                throw new RideOperationException(404,
                    "Conversation not found.");
            return booking;
        }

        private static bool HasHistoryAccess(string? status)
        {
            return status == "Confirmed" || status == "Arrived" ||
                status == "PickedUp" || status == "Completed" ||
                status == "Cancelled" || status == "NoShow";
        }

        private static bool CanSend(RideEntity ride, BookingEntity booking)
        {
            // Chat ka write access ride lifecycle se derive karna.
            return (ride.RideStatus == "Scheduled" ||
                    ride.RideStatus == "InProgress") &&
                (booking.BookingStatus == "Confirmed" ||
                 booking.BookingStatus == "Arrived" ||
                 booking.BookingStatus == "PickedUp");
        }

        private static void ValidatePage(int take, int? beforeId,
            int? afterId)
        {
            // Cursor limit: unbounded data retrieve nahi karna.
            if (take < 1 || take > 50 ||
                (beforeId.HasValue && beforeId.Value <= 0) ||
                (afterId.HasValue && afterId.Value <= 0) ||
                (beforeId.HasValue && afterId.HasValue))
                throw new RideOperationException(400,
                    "Invalid pagination parameters.");
        }

        private static RideMessageDto Map(MessageEntity m, int userId)
        {
            return new RideMessageDto
            {
                MessageId = m.MessageId,
                ClientMessageId = m.ClientMessageId,
                RideShareId = Convert.ToInt32(m.RideShareId),
                BookingId = Convert.ToInt32(m.BookingId),
                SenderUserId = Convert.ToInt32(m.SenderUserId),
                RecipientUserId = Convert.ToInt32(m.RecipientUserId),
                MessageText = m.MessageText ?? "",
                SentAt = AsUtc(m.SentAt),
                ReadAt = AsUtc(m.ReadAt),
                IsMine = m.SenderUserId == userId
            };
        }

        private static DateTimeOffset? AsUtc(DateTime? value)
        {
            // SQL datetime2 ka Kind unspecified ho sakta hai.
            // Stored UTC value ko UTC offset ke saath return karna.
            return value.HasValue ? new DateTimeOffset(DateTime.SpecifyKind(
                value.Value, DateTimeKind.Utc)) : null;
        }
    }
}
