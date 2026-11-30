using System.Data;
using fyp_Humrah.Data;
using fyp_Humrah.DTOs.Notifications;
using fyp_Humrah.Services.Common.RealTime;
using fyp_Humrah.Services.RideManagement.DriverRide;
using Microsoft.EntityFrameworkCore;
using NotificationEntity = fyp_Humrah.Models.Notification;

namespace fyp_Humrah.Services.Common.Notifications
{
    public class NotificationService : INotificationService
    {
        private readonly customDbContext _db;
        private readonly IRealtimeService _realtime;

        public NotificationService(customDbContext db,
            IRealtimeService realtime)
        {
            _db = db;
            _realtime = realtime;
        }

        public async Task EnqueueAsync(CreateNotificationDto input)
        {
            // Transactional outbox: business data aur notification
            // aik hi transaction mein save hon. Rollback dono ka hoga.
            if (_db.Database.CurrentTransaction == null)
                throw new InvalidOperationException(
                    "Notification requires a business transaction.");

            // DedupKey: same business event dobara aaye toh
            // doosri notification insert na ho.
            if (input.UserId <= 0 ||
                string.IsNullOrWhiteSpace(input.DedupKey) ||
                string.IsNullOrWhiteSpace(input.Title) ||
                string.IsNullOrWhiteSpace(input.Message) ||
                string.IsNullOrWhiteSpace(input.NotificationType))
                throw new ArgumentException("Invalid notification.");

            // Unsaved tracked rows bhi check karni hain.
            var rows = _db.Set<NotificationEntity>();
            if (rows.Local.Any(n => n.UserId == input.UserId &&
                n.DedupKey == input.DedupKey)) return;

            if (await rows.AnyAsync(n => n.UserId == input.UserId &&
                n.DedupKey == input.DedupKey)) return;

            DateTime now = DateTime.UtcNow;
            rows.Add(new NotificationEntity
            {
                UserId = input.UserId,
                Title = input.Title,
                Message = input.Message,
                NotificationType = input.NotificationType,
                DedupKey = input.DedupKey,
                RideShareId = input.RideShareId,
                BookingId = input.BookingId,
                RideEventId = input.RideEventId,
                IsRead = false,
                DeliveryStatus = "Pending",
                AttemptCount = 0,
                CreatedAt = now,
                NextAttemptAt = now
            });
            // SaveChanges parent service karegi. Unique SQL index
            // concurrent duplicate inserts ke khilaf final protection hai.
        }

        public async Task<NotificationPageDto> GetAsync(int userId,
            int? beforeId = null, int take = 30)
        {
            if (take < 1 || take > 100 || beforeId <= 0)
                throw new RideOperationException(400, "Invalid page.");

            // Ownership: JWT user sirf apni notifications read kare.
            var query = _db.Set<NotificationEntity>().AsNoTracking()
                .Where(n => n.UserId == userId);

            // Cursor pagination: new records aane se old page shift nahi.
            if (beforeId.HasValue)
                query = query.Where(n => n.NotificationId < beforeId.Value);
            var rows = await query.OrderByDescending(n => n.NotificationId)
                .Take(take + 1).ToListAsync();
            bool more = rows.Count > take;
            if (more) rows.RemoveAt(rows.Count - 1);
            return new NotificationPageDto
            {
                Items = rows.Select(Map).ToList(),
                NextBeforeId = more ? rows.Last().NotificationId : null
            };
        }

        public async Task<NotificationDto> GetByIdAsync(int userId, int id)
        {
            var row = await _db.Set<NotificationEntity>().AsNoTracking()
                .FirstOrDefaultAsync(n => n.UserId == userId &&
                    n.NotificationId == id);
            if (row == null)
                throw new RideOperationException(404, "Notification not found.");
            return Map(row);
        }

        public Task<int> GetUnreadCountAsync(int userId)
        {
            return _db.Set<NotificationEntity>().CountAsync(n =>
                n.UserId == userId && n.IsRead != true);
        }

        public Task AcknowledgeAsync(int userId, int id)
        {
            return UpdateAsync(userId, id, false);
        }

        public Task MarkReadAsync(int userId, int id)
        {
            // Read ka matlab receipt bhi confirm ho gayi.
            return UpdateAsync(userId, id, true);
        }

        private async Task UpdateAsync(int userId, int id, bool read)
        {
            using var tx = await _db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

            // Notification rows pe SQL ke update locks aur final predicates protection dete hain.

            // UPDLOCK: worker aur ACK same row ko concurrently
            // overwrite na karein. UserId SQL mein hi check karna.
            var row = await _db.Set<NotificationEntity>()
                .FromSqlInterpolated($@"SELECT * FROM dbo.Notification
                    WITH (UPDLOCK, HOLDLOCK)
                    WHERE NotificationId = {id} AND UserId = {userId}")
                .SingleOrDefaultAsync();
            if (row == null)
                throw new RideOperationException(404, "Notification not found.");

            bool changed = ConfirmReceipt(row, read, DateTime.UtcNow);
            if (changed) await _db.SaveChangesAsync();
            await tx.CommitAsync();

            // ACK-only par event nahi bhejna, warna refresh loop banega.
            // Read action par doosri devices ki badge update karni hai.
            if (changed && read)
                await _realtime.UserChangedAsync(userId, "Notifications");
        }

        public async Task MarkAllReadAsync(int userId)
        {
            using var tx = await _db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

            // Notification rows pe SQL ke update locks aur final predicates protection dete hain.
            // Sirf is user ki current unread rows; new notification
            // baad mein aaye toh woh unread hi rahegi.
            var rows = await _db.Set<NotificationEntity>()
                .FromSqlInterpolated($@"SELECT * FROM dbo.Notification
                    WITH (UPDLOCK, HOLDLOCK) WHERE UserId = {userId}
                    AND (IsRead = 0 OR IsRead IS NULL)")
                .ToListAsync();
            DateTime now = DateTime.UtcNow;
            foreach (var row in rows) ConfirmReceipt(row, true, now);
            if (rows.Count > 0) await _db.SaveChangesAsync();
            await tx.CommitAsync();
            if (rows.Count > 0)
                await _realtime.UserChangedAsync(userId, "Notifications");
        }

        private static bool ConfirmReceipt(NotificationEntity row,
            bool read, DateTime now)
        {
            // Idempotent: repeated ACK se original time change nahi hoga.
            bool changed = row.DeliveryStatus != "Acknowledged" ||
                !row.AcknowledgedAt.HasValue || row.NextAttemptAt.HasValue;
            row.DeliveryStatus = "Acknowledged";
            row.AcknowledgedAt ??= now;
            row.NextAttemptAt = null;
            if (read && row.IsRead != true)
            {
                row.IsRead = true;
                changed = true;
            }
            return changed;
        }

        private static NotificationDto Map(NotificationEntity n)
        {
            return new NotificationDto
            {
                NotificationId = n.NotificationId,
                Title = n.Title ?? "",
                Message = n.Message ?? "",
                NotificationType = n.NotificationType ?? "",
                RideShareId = n.RideShareId,
                BookingId = n.BookingId,
                RideEventId = n.RideEventId,
                IsRead = n.IsRead == true,
                DeliveryStatus = n.DeliveryStatus ?? "",
                AcknowledgedAt = Utc(n.AcknowledgedAt),
                CreatedAt = Utc(n.CreatedAt)
            };
        }

        private static DateTimeOffset? Utc(DateTime? time)
        {
            return time.HasValue ? new DateTimeOffset(
                DateTime.SpecifyKind(time.Value, DateTimeKind.Utc)) : null;
        }
    }
}
