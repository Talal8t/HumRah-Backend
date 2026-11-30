using System.Data;
using fyp_Humrah.Data;
using fyp_Humrah.Models;
using fyp_Humrah.DTOs.Notifications;
using Microsoft.EntityFrameworkCore;
using NotificationEntity = fyp_Humrah.Models.Notification;

namespace fyp_Humrah.Services.Common.Notifications
{
    public class RideReminderService
    {
        private readonly customDbContext _db;
        private readonly INotificationService _notifications;
        public RideReminderService(customDbContext db,
            INotificationService notifications)
        {
            _db = db;
            _notifications = notifications;
        }

        public async Task GenerateAsync(CancellationToken ct)
        {
            DateTime now = DateTime.UtcNow;
            DateTime until = now.AddMinutes(15);
            // Sirf upcoming actual rides, recurring template nahi.
            var rides = await _db.Set<RideShare>().AsNoTracking()
                .Where(r => r.RideStatus == "Scheduled" &&
                    r.RideMode == "Scheduled" && r.DepartureTime >= now &&
                    r.DepartureTime <= until)
                .OrderBy(r => r.RideShareId)
                .Select(r => r.RideShareId).ToListAsync(ct);

            foreach (int id in rides)
            {
                ct.ThrowIfCancellationRequested();
                await GenerateForRideAsync(id, ct);
                // Worker ka scoped context purane tracked rows na rakhe.
                _db.ChangeTracker.Clear();
            }
        }

        private async Task GenerateForRideAsync(int id, CancellationToken ct)
        {
            using var tx = await _db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, ct);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireRideAsync(_db, id, ct);
            var ride = await _db.Set<RideShare>()
                .FromSqlInterpolated($@"SELECT * FROM dbo.RideShare
                    WITH (UPDLOCK, HOLDLOCK) WHERE RideShareId = {id}")
                .SingleOrDefaultAsync(ct);
            DateTime now = DateTime.UtcNow;
            if (ride == null || ride.RideStatus != "Scheduled" ||
                ride.RideMode != "Scheduled" || !ride.DepartureTime.HasValue ||
                ride.DepartureTime < now || ride.DepartureTime > now.AddMinutes(15))
            {
                await tx.CommitAsync(ct);
                return;
            }

            // Reschedule ho toh nayi departure ke liye naya key.
            string key = $"reminder:{id}:{ride.DepartureTime.Value.Ticks}";
            if (ride.DriverUserId.HasValue)
                await AddReminderAsync(ride.DriverUserId.Value, id, null, key);

            var bookings = await _db.Set<RideBooking>().AsNoTracking()
                .Where(b => b.RideShareId == id && b.BookingStatus == "Confirmed")
                .ToListAsync(ct);
            foreach (var b in bookings)
            {
                if (b.RiderUserId.HasValue)
                    await AddReminderAsync(b.RiderUserId.Value, id, b.BookingId,
                        key + $":{b.BookingId}");
            }
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }

        private Task AddReminderAsync(int userId, int rideId,
            int? bookingId, string key)
        {
            return _notifications.EnqueueAsync(new CreateNotificationDto
            {
                UserId = userId,
                RideShareId = rideId,
                BookingId = bookingId,
                NotificationType = "UpcomingRide",
                DedupKey = key,
                Title = "Upcoming ride",
                Message = "Your scheduled ride is approaching. Check ride details."
            });
        }
    }
}
