using System.Globalization;
using fyp_Humrah.Data;
using fyp_Humrah.Models;
using fyp_Humrah.Hubs;
using fyp_Humrah.DTOs.RealTime;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RequestEntity = fyp_Humrah.Models.RideRequest;

namespace fyp_Humrah.Services.Common.RealTime
{
    public class RealtimeService : IRealtimeService
    {
        // IHubContext: Hub ke bahar controller/service se event bhejna.
        // Is ke paas Caller ya current connection ka context nahi hota.
        private readonly IHubContext<HumRahHub> _hub;

        // ScopeFactory: commit ke baad fresh database scope banana.
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<RealtimeService> _logger;

        public RealtimeService(
            IHubContext<HumRahHub> hub,
            IServiceScopeFactory scopeFactory,
            ILogger<RealtimeService> logger)
        {
            _hub = hub;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        // Sender/receiver client body se nahi, database se lena.
        public Task RequestChangedAsync(int requestId)
        {
            return PublishAsync("RideRequests", async db =>
            {
                var request = await db.Set<RequestEntity>()
                    .AsNoTracking().FirstOrDefaultAsync(r =>
                        r.RequestId == requestId);

                if (request == null || !request.RideShareId.HasValue)
                    return new List<int>();

                var ride = await db.Set<RideShare>().AsNoTracking()
                    .FirstOrDefaultAsync(r =>
                        r.RideShareId == request.RideShareId);

                var ids = new List<int>();
                if (ride != null) AddId(ids, ride.DriverUserId);
                AddId(ids, request.RiderUserId);
                return ids;
            });
        }

        // Booking acceptance se same trip ki doosri requests bhi close
        // hoti hain; un drivers ko bhi apni list refresh karni hai.
        public async Task BookingChangedAsync(int bookingId)
        {
            await PublishAsync("Lifecycle", async db =>
            {
                var booking = await db.Set<RideBooking>().AsNoTracking()
                    .FirstOrDefaultAsync(b => b.BookingId == bookingId);
                var ids = new List<int>();
                if (booking == null || !booking.RideShareId.HasValue)
                    return ids;
                var ride = await db.Set<RideShare>().AsNoTracking()
                    .FirstOrDefaultAsync(r =>
                        r.RideShareId == booking.RideShareId);
                if (ride != null) AddId(ids, ride.DriverUserId);
                AddId(ids, booking.RiderUserId);
                // Naye passenger se existing contributions change ho sakti hain.
                var riders = await db.Set<RideBooking>().AsNoTracking()
                    .Where(b => b.RideShareId == booking.RideShareId &&
                        b.BookingStatus == "Confirmed")
                    .Select(b => b.RiderUserId).ToListAsync();
                foreach (var id in riders) AddId(ids, id);
                return ids;
            });

            await PublishAsync("RideRequests", async db =>
            {
                var request = await (from b in db.Set<RideBooking>()
                    join r in db.Set<RequestEntity>()
                        on b.RequestId equals (int?)r.RequestId
                    where b.BookingId == bookingId
                    select r).AsNoTracking().FirstOrDefaultAsync();
                var ids = new List<int>();
                if (request == null || !request.TripPlanId.HasValue)
                    return ids;
                AddId(ids, request.RiderUserId);
                var drivers = await (from r in db.Set<RequestEntity>()
                    join ride in db.Set<RideShare>()
                        on r.RideShareId equals (int?)ride.RideShareId
                    where r.TripPlanId == request.TripPlanId &&
                        (r.RequestStatus == "Accepted" ||
                         r.RequestStatus == "Cancelled")
                    select ride.DriverUserId).ToListAsync();
                foreach (var id in drivers) AddId(ids, id);
                return ids;
            });
        }

        // Lifecycle history ke affected users ko refresh signal.
        // Terminal booking ka owner bhi apni history refresh karega.
        public Task LifecycleChangedAsync(
            int rideId, int? bookingId = null)
        {
            return PublishAsync("Lifecycle", async db =>
            {
                var ride = await db.Set<RideShare>().AsNoTracking()
                    .FirstOrDefaultAsync(r => r.RideShareId == rideId);
                if (ride == null) return new List<int>();

                var ids = new List<int>();
                AddId(ids, ride.DriverUserId);

                var query = db.Set<RideBooking>().AsNoTracking()
                    .Where(b => b.RideShareId == rideId);

                if (bookingId.HasValue)
                    query = query.Where(b => b.BookingId == bookingId ||
                        b.BookingStatus == "Confirmed" ||
                        b.BookingStatus == "Arrived" ||
                        b.BookingStatus == "PickedUp" ||
                        b.BookingStatus == "Completed");
                else if (ride.RideStatus == "InProgress")
                    query = query.Where(b =>
                        b.BookingStatus == "Confirmed" ||
                        b.BookingStatus == "Arrived" ||
                        b.BookingStatus == "PickedUp");

                // Whole ride completion/cancellation par history owners
                // ko generic hint milta hai, live data bilkul nahi.
                var riders = await query.Select(b => b.RiderUserId)
                    .ToListAsync();
                foreach (var id in riders) AddId(ids, id);

                // Start/cancel se pending requests bhi close ho sakti hain.
                if (!bookingId.HasValue)
                {
                    var requestUsers = await db.Set<RequestEntity>()
                        .AsNoTracking().Where(r => r.RideShareId == rideId)
                        .Select(r => r.RiderUserId).ToListAsync();
                    foreach (var id in requestUsers) AddId(ids, id);
                }
                return ids;
            });
        }

        public Task TrackingChangedAsync(int rideId, int? bookingId)
        {
            return PublishAsync("Tracking", async db =>
            {
                var ride = await db.Set<RideShare>().AsNoTracking()
                    .FirstOrDefaultAsync(r => r.RideShareId == rideId);
                var ids = new List<int>();
                if (ride == null) return ids;

                AddId(ids, ride.DriverUserId);

                // Rider GPS: sirf owner aur driver, doosre riders nahi.
                // Disable ke baad bhi owner ko hide/refresh signal dena.
                if (bookingId.HasValue)
                {
                    var booking = await db.Set<RideBooking>()
                        .AsNoTracking().FirstOrDefaultAsync(b =>
                            b.BookingId == bookingId &&
                            b.RideShareId == rideId);
                    if (booking != null) AddId(ids, booking.RiderUserId);
                    return ids;
                }

                // Driver GPS sirf active journey ke booked riders ko.
                // Consent aur freshness REST endpoint dobara check karega.
                if (ride.RideStatus != "InProgress") return ids;

                var riders = await db.Set<RideBooking>().AsNoTracking()
                    .Where(b => b.RideShareId == rideId &&
                        (b.BookingStatus == "Confirmed" ||
                         b.BookingStatus == "Arrived" ||
                         b.BookingStatus == "PickedUp"))
                    .Select(b => b.RiderUserId).ToListAsync();
                foreach (var id in riders) AddId(ids, id);
                return ids;
            });
        }

        public Task PickupEtaChangedAsync(int rideId)
        {
            return PublishAsync("PickupEta", async db =>
            {
                var ride = await db.Set<RideShare>().AsNoTracking()
                    .FirstOrDefaultAsync(r => r.RideShareId == rideId);
                var ids = new List<int>();
                if (ride == null) return ids;
                AddId(ids, ride.DriverUserId);
                if (ride.RideStatus != "InProgress") return ids;

                // ETA ka signal sirf pickup ka wait karne wale riders.
                var riders = await db.Set<RideBooking>().AsNoTracking()
                    .Where(b => b.RideShareId == rideId &&
                        (b.BookingStatus == "Confirmed" ||
                         b.BookingStatus == "Arrived"))
                    .Select(b => b.RiderUserId).ToListAsync();
                foreach (var id in riders) AddId(ids, id);
                return ids;
            });
        }

        public Task NavigationChangedAsync(int rideId)
        {
            return PublishAsync("Navigation", async db =>
            {
                var ride = await db.Set<RideShare>().AsNoTracking()
                    .FirstOrDefaultAsync(r => r.RideShareId == rideId);
                var ids = new List<int>();
                if (ride != null) AddId(ids, ride.DriverUserId);
                return ids;
            });
        }

        // Yeh public hub method nahi hai; sirf trusted backend call kare.
        public Task UserChangedAsync(int userId, string resource)
        {
            // Sirf trusted refresh events allow karo.
            if (resource != "Notifications" &&
                resource != "Messages" &&
                resource != "Groups" &&
                resource != "GroupInvitations" &&
                resource != "GroupMessages")
            {
                throw new ArgumentException("Invalid user resource.");
            }

            return PublishAsync(resource, db =>
                Task.FromResult(new List<int> { userId }));
        }

        // Nullable database IDs ko safe positive integer list mein add.
        private static void AddId(List<int> ids, int? userId)
        {
            if (userId.HasValue && userId.Value > 0)
                ids.Add(userId.Value);
        }

        // Common sender: recipient lookup + event delivery.
        private async Task PublishAsync(string resource,
            Func<customDbContext, Task<List<int>>> readRecipients)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider
                    .GetRequiredService<customDbContext>();

                // DB query fresh hai; duplicate recipients remove karna.
                var ids = (await readRecipients(db))
                    .Where(id => id > 0).Distinct()
                    .Select(id => id.ToString(CultureInfo.InvariantCulture))
                    .ToList();
                if (ids.Count == 0) return;

                // Clients.Users: multiple authenticated users ki
                // tamam active connections ko event bhejta hai.
                // SendAsync ki success actual device receipt nahi hai.
                using var timeout = new CancellationTokenSource(
                    TimeSpan.FromSeconds(3));

                await _hub.Clients.Users(ids).SendAsync(
                    "RealtimeChanged", new RealtimeChangedDto
                    {
                        Resource = resource,
                        ServerTime = DateTimeOffset.UtcNow
                    }, timeout.Token);
            }
            catch (Exception ex)
            {
                // SQL commit ho chuka hai. Realtime failure ki wajah
                // se successful booking/location ko failed nahi kehna.
                // JWT, coordinates ya private payload log nahi karna.
                _logger.LogWarning(
                    "Realtime hint failed for {Resource}: {ErrorType}",
                    resource, ex.GetType().Name);
            }
        }
    }
}
