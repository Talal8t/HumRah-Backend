using System.Data;
using System.Text.Json;

using fyp_Humrah.Data;
using fyp_Humrah.Infrastructure;
using fyp_Humrah.Models;
using fyp_Humrah.DTOs.RideLifecycle;

using fyp_Humrah.Services.Booking.SeatAllocation;
using fyp_Humrah.Services.Common.RideTracking;
using fyp_Humrah.Services.Common.RealTime;
using fyp_Humrah.Services.Common.Notifications;
using fyp_Humrah.Services.CostSharing.CostFinalization;
using fyp_Humrah.Services.RideManagement.DriverRide;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

using RequestEntity = fyp_Humrah.Models.RideRequest;
// Namespace aur model ke naam ka conflict avoid karna
using TripPlanEntity = fyp_Humrah.Models.RiderTripPlan;

namespace fyp_Humrah.Services.RideManagement.RideLifecycle
{
    public class RideLifecycleService : IRideLifecycleService
    {
        private readonly customDbContext _db;
        private readonly ISeatAllocationService _seats;
        private readonly RideFareSettlementService _settlement;
        private readonly JourneyTimingOptions _timing;

        // IRealtimeService: transaction ke baad refresh event bhejne wali service.
        private readonly IRealtimeService _realtime;

        // Existing class mein field add karna.
        private readonly RideNotificationService _rideNotifications;

        // Constructor mein required services receive karna
        public RideLifecycleService(
            customDbContext db,
            ISeatAllocationService seats,
            RideFareSettlementService settlement,
            IOptions<JourneyTimingOptions> timing,
            IRealtimeService realtime,
            RideNotificationService rideNotifications)
        {
            _db = db;
            _seats = seats;
            _settlement = settlement;
            _timing = timing.Value;
            _realtime = realtime;
            _rideNotifications = rideNotifications;
        }


        // ==========================================
        // ORIGINAL INTERFACE METHODS
        // ==========================================

        // Ride start karna
        public async Task StartAsync(int userId, int rideId)
        {
            await ChangeRideAsync(
                userId,
                rideId,
                "start"
            );
        }


        // Driver pickup location par pohanch gaya
        public async Task ArriveAsync(
            int userId,
            int rideId,
            int bookingId)
        {
            await ChangePassengerAsync(
                userId,
                rideId,
                bookingId,
                "arrive"
            );
        }


        // Passenger ko gaari mein board karwana
        public async Task PickupAsync(
            int userId,
            int rideId,
            int bookingId)
        {
            await ChangePassengerAsync(
                userId,
                rideId,
                bookingId,
                "pickup"
            );
        }


        // Passenger ko destination par drop karna
        public async Task DropoffAsync(
            int userId,
            int rideId,
            int bookingId)
        {
            await ChangePassengerAsync(
                userId,
                rideId,
                bookingId,
                "dropoff"
            );
        }


        // Passenger ka no-show record karna
        public async Task NoShowAsync(
            int userId,
            int rideId,
            int bookingId)
        {
            await ChangePassengerAsync(
                userId,
                rideId,
                bookingId,
                "no-show"
            );
        }


        // Puri driver journey complete karna
        public async Task CompleteAsync(
            int userId,
            int rideId)
        {
            await ChangeRideAsync(
                userId,
                rideId,
                "complete"
            );
        }


        // Puri scheduled ya instant ride cancel karna
        public async Task CancelAsync(
            int userId,
            int rideId,
            byte[] rowVersion)
        {
            if (rowVersion == null ||
                rowVersion.Length != 8)
            {
                throw new RideOperationException(
                    400,
                    "Invalid ride version."
                );
            }

            await ChangeRideAsync(
                userId,
                rideId,
                "cancel",
                rowVersion
            );
        }


        // Authorized user ko journey status dena
        public Task<RideLifecycleDto> GetAsync(
            int userId,
            int rideId)
        {
            return GetStateAsync(userId, rideId);
        }


        // ==========================================
        // 1. START, COMPLETE OR CANCEL RIDE
        // ==========================================

        // Ride row lock se pehle tamam affected user aur plan IDs jama karo.
        internal async Task<HashSet<(HumrahWriteCoordinator.ResourceKind, int)>> ReadJourneyKeysAsync(int userId, int rideId)
        {
            var keys = new HashSet<(HumrahWriteCoordinator.ResourceKind, int)>
            {
                (HumrahWriteCoordinator.ResourceKind.User, userId)
            };
            if (rideId > 0) keys.Add((HumrahWriteCoordinator.ResourceKind.Ride, rideId));
            var ride = await _db.Set<RideShare>().AsNoTracking().Where(r => r.RideShareId == rideId)
                .Select(r => new { r.DriverUserId, r.GroupId }).SingleOrDefaultAsync();
            if (ride?.DriverUserId is int driver && driver > 0)
                keys.Add((HumrahWriteCoordinator.ResourceKind.User, driver));
            if (ride?.GroupId is int group && group > 0)
                keys.Add((HumrahWriteCoordinator.ResourceKind.Group, group));
            var requests = await _db.Set<RequestEntity>().AsNoTracking()
                .Where(r => r.RideShareId == rideId && (r.RequestStatus == "Accepted" || r.RequestStatus == "Pending"))
                .Select(r => new { r.RiderUserId, r.TripPlanId }).ToListAsync();
            foreach (var request in requests)
            {
                if (request.RiderUserId is int rider && rider > 0)
                    keys.Add((HumrahWriteCoordinator.ResourceKind.User, rider));
                if (request.TripPlanId is int plan && plan > 0)
                    keys.Add((HumrahWriteCoordinator.ResourceKind.TripPlan, plan));
            }
            return keys;
        }

        // Matching ka existing cutoff departure hai. Booked rides ko khud se cancel na karein.
        public static bool ShouldExpireUnbooked(RideShare ride, DateTime nowUtc, bool hasActiveBooking) =>
            ride.RideStatus == "Scheduled" && ride.DepartureTime.HasValue &&
            ride.DepartureTime.Value <= nowUtc && !hasActiveBooking;

        public async Task ExpireUnstartedAsync(CancellationToken ct = default)
        {
            DateTime cutoff = DateTime.UtcNow;
            var candidates = await _db.Set<RideShare>().AsNoTracking()
                .Where(r => r.RideStatus == "Scheduled" && r.DriverUserId.HasValue &&
                    r.DepartureTime <= cutoff &&
                    (!_db.Set<RideBooking>().Any(b => b.RideShareId == r.RideShareId &&
                        (b.BookingStatus == "Confirmed" || b.BookingStatus == "Arrived" || b.BookingStatus == "PickedUp")) ||
                     _db.Set<RequestEntity>().Any(q => q.RideShareId == r.RideShareId && q.RequestStatus == "Pending")))
                .OrderBy(r => r.DepartureTime).ThenBy(r => r.RideShareId)
                .Select(r => new { r.RideShareId, DriverId = r.DriverUserId!.Value })
                .Take(100).ToListAsync(ct);
            foreach (var candidate in candidates)
            {
                ct.ThrowIfCancellationRequested();
                var keys = await ReadJourneyKeysAsync(candidate.DriverId, candidate.RideShareId);
                using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
                await HumrahWriteCoordinator.AcquireResourcesAsync(_db, keys, ct);
                var freshKeys = await ReadJourneyKeysAsync(candidate.DriverId, candidate.RideShareId);
                if (!freshKeys.SetEquals(keys)) { await tx.RollbackAsync(ct); _db.ChangeTracker.Clear(); continue; }
                var ride = await LockRideAsync(candidate.RideShareId);
                DateTime now = DateTime.UtcNow;
                if (ride.RideStatus != "Scheduled" || !ride.DepartureTime.HasValue || ride.DepartureTime > now)
                { await tx.CommitAsync(ct); _db.ChangeTracker.Clear(); continue; }
                bool booked = await _db.Set<RideBooking>().AnyAsync(b => b.RideShareId == ride.RideShareId &&
                    (b.BookingStatus == "Confirmed" || b.BookingStatus == "Arrived" || b.BookingStatus == "PickedUp"), ct);
                var pending = await _db.Set<RequestEntity>().Where(q =>
                    q.RideShareId == ride.RideShareId && q.RequestStatus == "Pending").ToListAsync(ct);
                foreach (var request in pending)
                {
                    request.RequestStatus = "Expired";
                    await _rideNotifications.RequestAsync(request, ride, "expired");
                }
                bool expired = ShouldExpireUnbooked(ride, now, booked);
                if (expired)
                {
                    ride.RideStatus = "Expired";
                    await RemainingRideStops.InvalidateEstimatesAsync(_db, ride.RideShareId);
                    await _rideNotifications.RideExpiredAsync(ride);
                }
                // Koi booking, seat ya locked fare tabdeel nahi hota; physical event bhi nahi banta.
                await _db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                if (expired || pending.Count > 0) await _realtime.LifecycleChangedAsync(ride.RideShareId);
                _db.ChangeTracker.Clear();
            }
        }

        public async Task<RideLifecycleDto> ChangeRideAsync(
            int userId,
            int rideId,
            string action,
            byte[]? expectedVersion = null)
        {
            // Tamam changes aik transaction mein karna
            var keys = await ReadJourneyKeysAsync(userId, rideId);
            using var transaction =
                await _db.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable
                );
            await HumrahWriteCoordinator.AcquireResourcesAsync(_db, keys);
            var freshKeys = await ReadJourneyKeysAsync(userId, rideId);
            if (!freshKeys.SetEquals(keys))
                throw new RideOperationException(409, "Journey participation changed. Refresh and try again.");

            // Competing operations prevent karne ke liye
            // ride row par database lock lena
            var ride = await LockRideAsync(rideId);

            // Sirf ride ka owner driver action perform karega
            if (ride.DriverUserId != userId)
            {
                throw new RideOperationException(
                    404,
                    "Ride not found."
                );
            }

            // Agar rowversion receive hui hai toh validate karna
            if (expectedVersion != null &&
                !(action == "cancel" && ride.RideStatus == "Cancelled") &&
                (expectedVersion.Length != 8 ||
                 !ride.RowVersion.SequenceEqual(expectedVersion)))
            {
                throw new RideOperationException(
                    409,
                    "Ride has changed. Refresh and try again."
                );
            }

            // Action ke mutabiq operation perform karna
            // Ride ki pehle wali state preserve karna
            string? previousRideStatus = ride.RideStatus;

            switch (action)
            {
                case "start":
                    // Ride lock pehle, phir participant accounts hamesha ID order mein lock karo.
                    // Booking acceptance bhi ride lock leti hai, is liye participant list stable hai.
                    if (ride.RideStatus == "Scheduled")
                    {
                        var passengerIds = await _db.Set<RideBooking>()
                            .Where(booking => booking.RideShareId == rideId &&
                                booking.RiderUserId.HasValue &&
                                (booking.BookingStatus == "Confirmed" || booking.BookingStatus == "Arrived" ||
                                    booking.BookingStatus == "PickedUp"))
                            .Select(booking => booking.RiderUserId!.Value)
                            .Distinct()
                            .ToListAsync();

                        foreach (int participantId in passengerIds.Append(userId).Distinct().Order())
                            await AccountWriteLock.AcquireAsync(_db, participantId);
                    }
                    await StartRideAsync(ride, userId);
                    break;

                case "complete":
                    await CompleteRideAsync(ride, userId);
                    break;

                case "cancel":
                    await CancelRideAsync(ride, userId);
                    break;

                default:
                    throw new RideOperationException(
                        400,
                        "Invalid ride action."
                    );
            }

            // Ride start, complete ya cancel hone par old ETA clear karna
            if (previousRideStatus != ride.RideStatus)
            {
                await RemainingRideStops.InvalidateEstimatesAsync(_db, rideId);
            }

            // Tamam database changes save karna
            // Sirf is action ke naye events save se pehle capture karna.
            var newNotificationEvents = _db.ChangeTracker.Entries<RideEvent>()
                .Where(x => x.State == EntityState.Added &&
                    x.Entity.RideShareId == rideId)
                .Select(x => x.Entity).ToList();

            // Ride action se sirf abhi band hui pending requests notify karna.
            var closedRequests = _db.ChangeTracker.Entries<RequestEntity>()
                .Where(x => x.State == EntityState.Modified &&
                    x.Entity.RideShareId == rideId &&
                    x.Property(r => r.RequestStatus).OriginalValue == "Pending" &&
                    (x.Entity.RequestStatus == "Expired" ||
                     x.Entity.RequestStatus == "Cancelled"))
                .Select(x => x.Entity).ToList();

            await _db.SaveChangesAsync();

            await _rideNotifications.LifecycleAsync(ride, newNotificationEvents);
            if (newNotificationEvents.Any(e => e.EventType == "RideCompleted"))
                await _rideNotifications.FareFinalizedAsync(ride);

            foreach (var request in closedRequests)
            {
                await _rideNotifications.RequestAsync(request, ride,
                    request.RequestStatus == "Expired" ? "expired" : "ride-cancelled");
            }

            if (newNotificationEvents.Count > 0 || closedRequests.Count > 0)
                await _db.SaveChangesAsync();

            // Transaction complete karna
            await transaction.CommitAsync();

            // Start, complete ya cancel successful commit ke baad refresh.
            await _realtime.LifecycleChangedAsync(rideId);

            // Updated ride state return karna
            return await GetStateAsync(userId, rideId);
        }


        // ==========================================
        // 2. START INSTANT OR SCHEDULED RIDE
        // ==========================================

        private async Task StartRideAsync(
            RideShare ride,
            int driverId)
        {
            // Agar ride already start hai toh duplicate event nahi banana
            if (ride.RideStatus == "InProgress")
            {
                return;
            }

            // Sirf scheduled state wali ride start ho sakti hai
            // Instant ride bhi start se pehle Scheduled state mein hogi
            if (ride.RideStatus != "Scheduled" ||
                !ride.DepartureTime.HasValue)
            {
                throw new RideOperationException(
                    409,
                    "Ride cannot be started."
                );
            }

            DateTime now = DateTime.UtcNow;

            bool hasActiveBooking = await _db.Set<RideBooking>().AnyAsync(b =>
                b.RideShareId == ride.RideShareId && (b.BookingStatus == "Confirmed" ||
                    b.BookingStatus == "Arrived" || b.BookingStatus == "PickedUp"));
            if (ShouldExpireUnbooked(ride, now, hasActiveBooking))
                throw new RideOperationException(409, "This unbooked ride has expired.");

            // Driver kitni jaldi ride start kar sakta hai
            DateTime earliestStart =
                ride.DepartureTime.Value.AddMinutes(
                    -_timing.EarlyStartMinutes
                );

            if (now < earliestStart)
            {
                throw new RideOperationException(
                    409,
                    "It is too early to start this ride."
                );
            }

            // Driver ki selected vehicle verify karna
            bool verifiedVehicle =
                await fyp_Humrah.Services.VehicleManagement.VehicleEligibility.Query(_db)
                    .AnyAsync(v =>
                        v.VehicleId == ride.VehicleId &&
                        v.UserId == driverId &&
                        v.IsVerified == true
                    );

            // Pakistan date ke mutabiq licence expiry check karna
            DateOnly today =
                DateOnly.FromDateTime(now.AddHours(5));

            bool validLicense =
                await _db.Set<DriverDocument>()
                    .AnyAsync(d =>
                        d.UserId == driverId &&
                        d.DocumentType == "LICENSE" &&
                        d.VerificationStatus == "Approved" &&
                        d.ExpiryDate.HasValue &&
                        d.ExpiryDate.Value >= today
                    );

            if (!verifiedVehicle || !validLicense)
            {
                throw new RideOperationException(
                    409,
                    "Driver license or vehicle is invalid."
                );
            }

            // Instant aur scheduled dono ki common active state
            ride.RideStatus = "InProgress";

            // Ride start hone ke baad pending requests expire karna
            var pendingRequests =
                await _db.Set<RequestEntity>()
                    .Where(r =>
                        r.RideShareId == ride.RideShareId &&
                        r.RequestStatus == "Pending"
                    )
                    .ToListAsync();

            foreach (var request in pendingRequests)
            {
                request.RequestStatus = "Expired";
            }

            // Ride start ki history record karna
            AddEvent(
                ride.RideShareId,
                null,
                driverId,
                "RideStarted",
                new
                {
                    rideMode = ride.RideMode,
                    scheduledDeparture = ride.DepartureTime
                }
            );
        }


        // ==========================================
        // 3. CHANGE INDIVIDUAL PASSENGER STATE
        // ==========================================

        public async Task<RideLifecycleDto> ChangePassengerAsync(
            int userId,
            int rideId,
            int bookingId,
            string action)
        {
            var keys = await ReadJourneyKeysAsync(userId, rideId);
            using var transaction =
                await _db.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable
                );
            await HumrahWriteCoordinator.AcquireResourcesAsync(_db, keys);
            var freshKeys = await ReadJourneyKeysAsync(userId, rideId);
            if (!freshKeys.SetEquals(keys))
                throw new RideOperationException(409, "Journey participation changed. Refresh and try again.");

            // Ride ko transaction ke andar lock karna
            var ride = await LockRideAsync(rideId);

            // Booking isi ride ki honi chahiye
            var booking =
                await _db.Set<RideBooking>()
                    .FirstOrDefaultAsync(b =>
                        b.BookingId == bookingId &&
                        b.RideShareId == rideId
                    );

            if (booking == null)
            {
                throw new RideOperationException(
                    404,
                    "Booking not found."
                );
            }

            // Current user ka role identify karna
            bool isDriver = ride.DriverUserId == userId;

            bool isRider = booking.RiderUserId == userId;

            // Unrelated user ko access nahi dena
            if (!isDriver && !isRider)
            {
                throw new RideOperationException(
                    404,
                    "Booking not found."
                );
            }

            // Cancellation ke ilawa sirf driver action karega
            if (action != "cancel" && !isDriver)
            {
                throw new RideOperationException(
                    403,
                    "Only the driver can perform this action."
                );
            }

            await ApplyPassengerActionAsync(userId, ride, booking, action);

            await transaction.CommitAsync();

            // Arrival, pickup, dropoff, cancellation aur no-show ka hint.
            await _realtime.LifecycleChangedAsync(rideId, bookingId);

            return await GetStateAsync(userId, rideId);
        }


        // Caller pehle ride aur tamam participant keys lock karega.
        internal async Task CancelTripPlanBookingAsync(int userId, int rideId, RideBooking booking)
        {
            var ride = await LockRideAsync(rideId);
            if (booking.RideShareId != rideId || booking.RiderUserId != userId)
                throw new RideOperationException(409, "Booking does not belong to this trip plan.");

            await ApplyPassengerActionAsync(userId, ride, booking, "cancel");
        }

        private async Task ApplyPassengerActionAsync(int userId, RideShare ride,
            RideBooking booking, string action)
        {
            int rideId = ride.RideShareId;
            // Check karna ke passenger ride se remove hua hai
            bool passengerRemoved = false;

            // Passenger ki pehle wali booking state
            string? previousBookingStatus = booking.BookingStatus;

            switch (action)
            {
                case "arrive":

                    await ArriveAsync(
                        ride,
                        booking,
                        userId
                    );

                    break;

                case "pickup":

                    await PickupAsync(
                        ride,
                        booking,
                        userId
                    );

                    break;

                case "dropoff":

                    await DropoffAsync(
                        ride,
                        booking,
                        userId
                    );

                    break;

                case "no-show":

                    passengerRemoved =
                        await NoShowAsync(
                            ride,
                            booking,
                            userId
                        );

                    break;

                case "cancel":

                    passengerRemoved =
                        await CancelPassengerAsync(
                            ride,
                            booking,
                            userId
                        );

                    break;

                default:

                    throw new RideOperationException(
                        400,
                        "Invalid passenger action."
                    );
            }

            // Passenger state change se old progress aur ETA invalid ho sakti hai
            if (previousBookingStatus != booking.BookingStatus)
            {
                await RemainingRideStops.InvalidateEstimatesAsync(_db, rideId);
                await RemainingRideStops.ClearNavigationProgressAsync(_db, rideId);
            }

            // Child record change par parent rowversion update karna
            TouchRide(ride);

            // SaveChanges se pehle naye events ki references preserve karna.
            var newNotificationEvents = _db.ChangeTracker.Entries<RideEvent>()
                .Where(x => x.State == EntityState.Added &&
                    x.Entity.RideShareId == rideId)
                .Select(x => x.Entity).ToList();

            await _db.SaveChangesAsync();

            // Agar passenger cancel ya no-show hua hai
            // toh remaining passengers ki fare recalculate karna
            if (passengerRemoved)
            {
                // Stops delete hone ke baad baqi sequence dobara number karna.
                await RemainingRideStops.ReorderAsync(_db, rideId);

                await _settlement.SettleAsync(
                    ride,
                    finalize: false
                );

                await _db.SaveChangesAsync();
            }

            await _rideNotifications.LifecycleAsync(ride, newNotificationEvents);
            if (newNotificationEvents.Count > 0)
                await _db.SaveChangesAsync();

        }

        // ==========================================
        // 4. DRIVER ARRIVED AT PASSENGER PICKUP
        // ==========================================

        private async Task ArriveAsync(
            RideShare ride,
            RideBooking booking,
            int driverId)
        {
            // Ride active honi chahiye
            EnsureInProgress(ride);

            // Duplicate arrival event prevent karna
            if (booking.BookingStatus == "Arrived")
            {
                return;
            }

            // Sirf confirmed passenger ke pickup par arrive karna
            if (booking.BookingStatus != "Confirmed")
            {
                throw new RideOperationException(
                    409,
                    "Passenger is not waiting for pickup."
                );
            }

            // Passenger stops ki correct sequence follow karna
            var retiredDriverStopIds = await EnsureNextPassengerStopAsync(
                ride.RideShareId,
                booking.BookingId,
                "Pickup"
            );

            booking.BookingStatus = "Arrived";

            // Arrival ka actual time RideEvent mein save karna
            AddEvent(
                ride.RideShareId,
                booking.BookingId,
                driverId,
                "DriverArrived",
                new { retiredDriverStopIds }
            );
        }


        // ==========================================
        // 5. CONFIRM PASSENGER BOARDING
        // ==========================================

        private async Task PickupAsync(
            RideShare ride,
            RideBooking booking,
            int driverId)
        {
            EnsureInProgress(ride);

            // Passenger already onboard hai
            if (booking.BookingStatus == "PickedUp")
            {
                return;
            }

            // Driver ko pehle pickup location par arrive karna hoga
            if (booking.BookingStatus != "Arrived" ||
                booking.PickupTime.HasValue)
            {
                throw new RideOperationException(
                    409,
                    "Driver must arrive before confirming pickup."
                );
            }

            // Correct passenger pickup sequence validate karna
            var retiredDriverStopIds = await EnsureNextPassengerStopAsync(
                ride.RideShareId,
                booking.BookingId,
                "Pickup"
            );

            // Actual pickup time server generate karega
            booking.PickupTime = DateTime.UtcNow;

            booking.BookingStatus = "PickedUp";

            // Passenger boarding ka event record karna
            AddEvent(
                ride.RideShareId,
                booking.BookingId,
                driverId,
                "PassengerPickedUp",
                new { retiredDriverStopIds }
            );
        }


        // ==========================================
        // 6. CONFIRM PASSENGER DROPOFF
        // ==========================================

        // ==========================================
        // END LOCATION TRACKING
        // ==========================================

        private async Task EndTrackingAsync(
            int rideId,
            int? bookingId,
            string finalStatus)
        {
            DateTime now = DateTime.UtcNow;

            // Booking ID null ho toh poori ride ki tracking close karna
            // Warna sirf specific passenger ki tracking close karna
            var locations = await _db.Set<RideLiveStatus>()
                .Where(s =>
                    s.RideShareId == rideId &&
                    (
                        bookingId == null ||
                        s.BookingId == bookingId
                    )
                )
                .ToListAsync();

            foreach (var location in locations)
            {
                // Location sharing permanently close karna
                location.LocationSharingEnabled = false;

                // Pehle se closed passenger ka end time preserve karna
                location.TrackingEndedAt ??= now;

                // Sirf active participant ka final status update karna
                if (bookingId.HasValue ||
                    location.ParticipantRole == "Driver")
                {
                    location.TravelStatus = finalStatus;

                    location.StatusChangedAt = now;
                }

                // Private GPS coordinates clear karna
                location.Latitude = null;

                location.Longitude = null;

                location.LocationAccuracyMeters = null;

                location.HeadingDegrees = null;

                location.SpeedKmh = null;

                location.RouteProgressKm = null;

                location.ExpectedReadyAt = null;

                location.LocationReceivedAt = null;

                location.LastUpdatedAt = now;
            }

            // Poori ride complete/cancel ho toh private active route remove karna
            if (bookingId == null)
            {
                await RemainingRideStops.RemoveNavigationAsync(_db, rideId);
            }

            // SaveChanges parent lifecycle transaction karegi
        }

        private async Task DropoffAsync(
            RideShare ride,
            RideBooking booking,
            int driverId)
        {
            EnsureInProgress(ride);

            // Passenger already destination par drop ho chuka hai
            if (booking.BookingStatus == "Completed")
            {
                return;
            }

            // Passenger pickup ke baghair dropoff nahi ho sakta
            if (booking.BookingStatus != "PickedUp" ||
                !booking.PickupTime.HasValue ||
                booking.DropoffTime.HasValue)
            {
                throw new RideOperationException(
                    409,
                    "Passenger has not been picked up."
                );
            }

            // Correct passenger dropoff sequence validate karna
            var retiredDriverStopIds = await EnsureNextPassengerStopAsync(
                ride.RideShareId,
                booking.BookingId,
                "Dropoff"
            );

            // Actual dropoff time save karna
            booking.DropoffTime = DateTime.UtcNow;

            booking.BookingStatus = "Completed";

            // Passenger destination par pohanch gaya
            // Ab is passenger ki live tracking close karna
            await EndTrackingAsync(
                ride.RideShareId,
                booking.BookingId,
                "Completed"
            );

            AddEvent(
                ride.RideShareId,
                booking.BookingId,
                driverId,
                "PassengerDroppedOff",
                new { retiredDriverStopIds }
            );

            // Sirf passenger ki journey complete hui hai
            // Driver ki ride abhi InProgress rahegi
            // Final fare puri ride complete hone par settle hoga
        }


        // ==========================================
        // 7. PASSENGER NO-SHOW
        // ==========================================

        private async Task<bool> NoShowAsync(
            RideShare ride,
            RideBooking booking,
            int driverId)
        {
            EnsureInProgress(ride);

            if (booking.BookingStatus == "NoShow")
            {
                return false;
            }

            // Driver arrival confirm kiye baghair
            // passenger ko no-show mark nahi kar sakta
            if (booking.BookingStatus != "Arrived" ||
                booking.PickupTime.HasValue)
            {
                throw new RideOperationException(
                    409,
                    "Passenger cannot be marked as no-show."
                );
            }

            // Driver ka actual arrival time retrieve karna
            DateTime? arrivedAt =
                await GetArrivalTimeAsync(
                    ride.RideShareId,
                    booking.BookingId
                );

            if (!arrivedAt.HasValue ||
                !booking.ScheduledPickupAt.HasValue)
            {
                throw new RideOperationException(
                    409,
                    "Passenger arrival information is unavailable."
                );
            }

            // Driver agar jaldi pohanch gaya hai toh
            // scheduled pickup time se waiting start hogi
            DateTime waitingStart = arrivedAt.Value;

            if (booking.ScheduledPickupAt.Value > waitingStart)
            {
                waitingStart =
                    booking.ScheduledPickupAt.Value;
            }

            // Configured waiting period calculate karna
            DateTime noShowAllowedAt =
                waitingStart.AddMinutes(
                    _timing.NoShowWaitMinutes
                );

            if (DateTime.UtcNow < noShowAllowedAt)
            {
                throw new RideOperationException(
                    409,
                    "Passenger waiting period is not complete."
                );
            }

            // Passenger ki booking aur resources remove karna
            await RemovePassengerAsync(
                ride,
                booking,
                driverId,
                "NoShow"
            );

            return true;
        }


        // ==========================================
        // 8. CANCEL INDIVIDUAL PASSENGER BOOKING
        // ==========================================

        private async Task<bool> CancelPassengerAsync(
            RideShare ride,
            RideBooking booking,
            int userId)
        {
            // Already cancelled booking ko dobara cancel nahi karna
            if (booking.BookingStatus == "Cancelled")
            {
                return false;
            }

            // Ordinary booking cancellation sirf departure se pehle hoti hai.
            if (!CanCancelBooking(ride, booking, DateTime.UtcNow))
            {
                throw new RideOperationException(
                    409,
                    "Booking cannot be cancelled at this stage."
                );
            }

            await RemovePassengerAsync(
                ride,
                booking,
                userId,
                "Cancelled"
            );

            return true;
        }

        private static bool CanCancelBooking(RideShare ride, RideBooking booking, DateTime now)
        {
            return ride.RideStatus == "Scheduled" &&
                ride.DepartureTime.HasValue && ride.DepartureTime.Value > now &&
                booking.BookingStatus == "Confirmed" && !booking.PickupTime.HasValue;
        }

        // ==========================================
        // 9. RELEASE PASSENGER RESOURCES
        // ==========================================

        private async Task RemovePassengerAsync(
            RideShare ride,
            RideBooking booking,
            int actorId,
            string newStatus)
        {
            // Booking ki associated accepted request retrieve karna
            var request =
                await _db.Set<RequestEntity>()
                    .FirstOrDefaultAsync(r =>
                        r.RequestId == booking.RequestId &&
                        r.RideShareId == ride.RideShareId &&
                        r.RiderUserId == booking.RiderUserId
                    );

            if (request == null ||
                request.RequestStatus != "Accepted")
            {
                throw new RideOperationException(
                    409,
                    "Associated ride request is invalid."
                );
            }

            // Passenger ka original trip plan retrieve karna
            var plan =
                await _db.Set<TripPlanEntity>()
                    .FirstOrDefaultAsync(p =>
                        p.TripPlanId == request.TripPlanId &&
                        p.UserId == booking.RiderUserId
                    );

            if (plan == null ||
                plan.PlanStatus != "Matched")
            {
                throw new RideOperationException(
                    409,
                    "Associated trip plan is invalid."
                );
            }

            // Passenger ki allocated seats release karna
            await _seats.ReleaseAsync(
                ride.RideShareId,
                booking.BookingId
            );

            // Cancelled passenger ke stops retrieve karna
            var stops =
                await _db.Set<Stopover>()
                    .Where(s =>
                        s.RideShareId == ride.RideShareId &&
                        s.BookingId == booking.BookingId
                    )
                    .ToListAsync();

            // Sirf is passenger ke stops remove karna
            _db.Set<Stopover>().RemoveRange(stops);

            // Passenger ki locked fare information retrieve karna
            var calculation =
                await _db.Set<RideCostCalculation>()
                    .SingleOrDefaultAsync(c =>
                        c.RequestId == request.RequestId
                    );

            if (calculation == null ||
                calculation.CalculationStatus != "Locked")
            {
                throw new RideOperationException(
                    409,
                    "Passenger fare is invalid."
                );
            }

            // Initial FYP mein cancellation aur no-show charge zero
            calculation.CalculationStatus = "Cancelled";

            calculation.CurrentAmount = 0;

            calculation.FinalAmount = null;

            calculation.LastCalculatedAt = DateTime.UtcNow;

            // Booking delete nahi karni, history preserve karni hai
            booking.BookingStatus = newStatus;

            request.RequestStatus = "Cancelled";

            // Cancelled ya no-show passenger ki tracking close karna
            await EndTrackingAsync(
                ride.RideShareId,
                booking.BookingId,
                newStatus
            );

            DateTime now = DateTime.UtcNow;

            // Agar rider ka trip abhi expire nahi hua
            // toh cancellation ke baad dobara active karna
            if (newStatus == "Cancelled" &&
                plan.ExpiresAt.HasValue &&
                plan.ExpiresAt.Value > now &&
                plan.DepartureWindowEnd.HasValue &&
                plan.DepartureWindowEnd.Value > now)
            {
                plan.PlanStatus = "Active";
            }
            else
            {
                plan.PlanStatus = "Expired";
            }

            // Cancellation ya no-show ki history preserve karna
            AddEvent(
                ride.RideShareId,
                booking.BookingId,
                actorId,
                newStatus == "NoShow"
                    ? "PassengerNoShow"
                    : "BookingCancelled",
                new
                {
                    bookingStatus = newStatus,

                    previousStopIds = stops
                        .Select(s => s.StopoverId)
                        .ToList()
                }
            );
        }


        // ==========================================
        // 10. COMPLETE DRIVER JOURNEY
        // ==========================================

        private async Task CompleteRideAsync(
            RideShare ride,
            int driverId)
        {
            // Already completed ride ki fare dobara finalize nahi karni
            if (ride.RideStatus == "Completed")
            {
                return;
            }

            EnsureInProgress(ride);

            // Check karna ke kisi passenger ki journey
            // abhi pending ya in progress toh nahi hai
            bool unfinishedPassengers =
                await _db.Set<RideBooking>()
                    .AnyAsync(b =>
                        b.RideShareId == ride.RideShareId &&
                        b.BookingStatus != "Completed" &&
                        b.BookingStatus != "Cancelled" &&
                        b.BookingStatus != "NoShow"
                    );

            if (unfinishedPassengers)
            {
                throw new RideOperationException(
                    409,
                    "Complete all passenger journeys first."
                );
            }

            // Passenger bookings terminal hain; baqi optional stops completion nahin rokte.
            var remaining = await RemainingRideStops.LoadAsync(_db, ride.RideShareId);
            var retiredDriverStopIds = remaining.Where(s => !s.BookingId.HasValue)
                .Select(s => s.StopoverId).ToList();

            // Tamam completed passengers ki final fare calculate karna
            await _settlement.SettleAsync(
                ride,
                finalize: true
            );

            // Driver ki overall journey complete karna
            ride.RideStatus = "Completed";

            // Poori ride ki live tracking close karna
            await EndTrackingAsync(
                ride.RideShareId,
                null,
                "Completed"
            );

            // Journey completion ka event record karna
            AddEvent(
                ride.RideShareId,
                null,
                driverId,
                "RideCompleted",
                new { retiredDriverStopIds }
            );
        }


        // ==========================================
        // 11. CANCEL ENTIRE DRIVER RIDE
        // ==========================================

        private async Task CancelRideAsync(
            RideShare ride,
            int driverId)
        {
            // Already cancelled ride
            if (ride.RideStatus == "Cancelled")
            {
                return;
            }

            // Sirf unstarted ride ordinary cancel ho sakti hai
            if (ride.RideStatus != "Scheduled")
            {
                throw new RideOperationException(
                    409,
                    "Only an unstarted ride can be cancelled."
                );
            }

            // Safety check: koi passenger onboard na ho
            bool onboardPassenger =
                await _db.Set<RideBooking>()
                    .AnyAsync(b =>
                        b.RideShareId == ride.RideShareId &&
                        (
                            b.BookingStatus == "PickedUp" ||
                            b.BookingStatus == "Completed" ||
                            b.PickupTime != null
                        )
                    );

            if (onboardPassenger)
            {
                throw new RideOperationException(
                    409,
                    "Ride contains a started passenger journey."
                );
            }

            // Tamam confirmed passenger bookings retrieve karna
            var bookings =
                await _db.Set<RideBooking>()
                    .Where(b =>
                        b.RideShareId == ride.RideShareId &&
                        (
                            b.BookingStatus == "Confirmed" ||
                            b.BookingStatus == "Arrived"
                        )
                    )
                    .ToListAsync();

            // Har passenger ki booking cancel karna
            foreach (var booking in bookings)
            {
                await RemovePassengerAsync(
                    ride,
                    booking,
                    driverId,
                    "Cancelled"
                );
            }

            // Remaining pending requests retrieve karna
            var pendingRequests =
                await _db.Set<RequestEntity>()
                    .Where(r =>
                        r.RideShareId == ride.RideShareId &&
                        r.RequestStatus == "Pending"
                    )
                    .ToListAsync();

            // Pending requests bhi cancel karna
            foreach (var request in pendingRequests)
            {
                request.RequestStatus = "Cancelled";
            }

            // Driver ki puri ride cancel karna
            ride.RideStatus = "Cancelled";

            // Cancelled ride ki tamam live locations clear karna
            await EndTrackingAsync(
                ride.RideShareId,
                null,
                "Cancelled"
            );

            // Cancellation ka actual timestamp event mein store karna
            AddEvent(
                ride.RideShareId,
                null,
                driverId,
                "RideCancelled"
            );
        }


        // ==========================================
        // 12. FIND NEXT PASSENGER STOP
        // ==========================================

        private async Task<Stopover?> GetNextPassengerStopAsync(int rideId)
        {
            // Sirf mandatory passenger stops action ko rok sakte hain; optional waypoint nahin.
            var remaining = await RemainingRideStops.LoadAsync(_db, rideId);
            return remaining.FirstOrDefault(s => s.BookingId.HasValue);
        }


        // ==========================================
        // 13. VALIDATE PASSENGER STOP SEQUENCE
        // ==========================================

        private async Task<List<int>> EnsureNextPassengerStopAsync(
            int rideId,
            int bookingId,
            string stopType)
        {
            // Journey ka next pending stop retrieve karna
            var nextStop =
                await GetNextPassengerStopAsync(rideId);

            // Driver preceding passenger stop skip nahin kar sakta; DriverStop optional hai.
            if (nextStop == null ||
                nextStop.BookingId != bookingId ||
                nextStop.StopType != stopType)
            {
                throw new RideOperationException(
                    409,
                    "Complete the preceding passenger stop first."
                );
            }

            // Isi confirmed passenger action ke event mein pehle optional stops retire karo.
            // Stable list order RouteKm aur StopoverId se aata hai.
            var remaining = await RemainingRideStops.LoadAsync(_db, rideId);
            return remaining.TakeWhile(s => s.StopoverId != nextStop.StopoverId)
                .Where(s => !s.BookingId.HasValue)
                .Select(s => s.StopoverId).ToList();
        }


        // ==========================================
        // 14. GET CURRENT LIFECYCLE STATE
        // ==========================================

        public async Task<RideLifecycleDto> GetStateAsync(
            int userId,
            int rideId)
        {
            // Published ride retrieve karna
            var ride =
                await _db.Set<RideShare>()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(r =>
                        r.RideShareId == rideId
                    );

            if (ride == null)
            {
                throw new RideOperationException(
                    404,
                    "Ride not found."
                );
            }

            // Check karna current user driver hai ya rider
            bool isDriver = ride.DriverUserId == userId;

            // Driver ko tamam passengers nazar aayenge
            // Rider ko sirf apni booking nazar aayegi
            var bookings =
                await _db.Set<RideBooking>()
                    .AsNoTracking()
                    .Where(b =>
                        b.RideShareId == rideId &&
                        (
                            isDriver ||
                            b.RiderUserId == userId
                        )
                    )
                    .ToListAsync();

            // Unrelated rider ko journey access nahi dena
            if (!isDriver && bookings.Count == 0)
            {
                throw new RideOperationException(
                    404,
                    "Ride not found."
                );
            }

            // Authorization ke baad sirf display fields load karo.
            var driver = await _db.Users.AsNoTracking()
                .Where(u => u.UserId == ride.DriverUserId)
                .Select(u => new { u.FullName, u.ProfileImageUrl }).SingleOrDefaultAsync();
            var vehicle = await _db.Set<Vehicle>().AsNoTracking()
                .Where(v => v.VehicleId == ride.VehicleId && v.UserId == ride.DriverUserId)
                .Select(v => new LifecycleVehicleDto
                {
                    VehicleId = v.VehicleId, Make = v.Make, Model = v.Model,
                    Color = v.Color, RegistrationNumber = v.RegistrationNumber
                }).SingleOrDefaultAsync();
            var riderIds = bookings.Select(b => b.RiderUserId).ToList();
            var riders = await _db.Users.AsNoTracking().Where(u => riderIds.Contains(u.UserId))
                .Select(u => new { u.UserId, u.FullName, u.ProfileImageUrl })
                .ToDictionaryAsync(u => u.UserId);
            var bookingIds = bookings.Select(b => b.BookingId).ToList();
            var seats = await _db.Set<RideSeat>().AsNoTracking()
                .Where(seat => seat.RideShareId == rideId && seat.BookingId.HasValue &&
                    bookingIds.Contains(seat.BookingId.Value) && seat.SeatNumber.HasValue)
                .Select(seat => new { BookingId = seat.BookingId!.Value, Number = seat.SeatNumber!.Value })
                .ToListAsync();

            DateTime now = DateTime.UtcNow;

            bool inProgress =
                ride.RideStatus == "InProgress";

            bool scheduled =
                ride.RideStatus == "Scheduled";

            Stopover? nextStop = null;
            Stopover? nextPassengerStop = null;

            // Driver ke navigation stop aur mandatory passenger action alag nikaalna
            if (isDriver && inProgress)
            {
                var remaining = await RemainingRideStops.LoadAsync(_db, rideId);
                // Navigation ka optional stop aur passenger ka mandatory action alag hain.
                nextStop = remaining.FirstOrDefault();
                nextPassengerStop = remaining.FirstOrDefault(s => s.BookingId.HasValue);
            }

            // ==========================================
            // DRIVER JOURNEY RESPONSE
            // ==========================================

            RideLifecycleDto result = new RideLifecycleDto
            {
                RideShareId = rideId,
                // Driver ko journey ka agla pending stop batana
                NextStopId = nextStop?.StopoverId,

                NextStopType = nextStop?.StopType,

                NextStopOrder = nextStop?.StopOrder,

                // Agla DriverStop manual complete karna optional hai; passenger flags alag hain.
                CanCompleteDriverStop =
    isDriver &&
    inProgress &&
    nextStop != null &&
    nextStop.StopType == "DriverStop" &&
    nextStop.BookingId == null,
                DriverName = driver?.FullName,
                DriverProfileImageUrl = driver?.ProfileImageUrl,
                Vehicle = vehicle,

                DriverUserId =
                    Convert.ToInt32(ride.DriverUserId),

                RideMode = ride.RideMode,

                RideStatus = ride.RideStatus ?? "",

                Origin = ride.Origin ?? "",

                Destination = ride.Destination ?? "",

                DepartureTime =
                    AsUtc(ride.DepartureTime),

                // Ride start hone ka actual time
                StartedAt = AsUtc(
                    await GetEventTimeAsync(
                        rideId,
                        null,
                        "RideStarted"
                    )
                ),

                // Ride complete hone ka actual time
                CompletedAt = AsUtc(
                    await GetEventTimeAsync(
                        rideId,
                        null,
                        "RideCompleted"
                    )
                ),

                // Ride cancel hone ka actual time
                CancelledAt = AsUtc(
                    await GetEventTimeAsync(
                        rideId,
                        null,
                        "RideCancelled"
                    )
                ),

                RowVersion = ride.RowVersion,

                // Driver ride start kar sakta hai ya nahi
                CanStart =
                    isDriver &&
                    scheduled &&
                    !ShouldExpireUnbooked(ride, now, bookings.Any(b => b.BookingStatus == "Confirmed" || b.BookingStatus == "Arrived" || b.BookingStatus == "PickedUp")) &&
                    ride.DepartureTime.HasValue &&
                    now >= ride.DepartureTime.Value.AddMinutes(
                        -_timing.EarlyStartMinutes
                    ),

                // Tamam passengers finish ho chuke hain
                CanComplete =
                    isDriver &&
                    inProgress &&
                    nextPassengerStop == null &&
                    bookings.All(b =>
                        b.BookingStatus == "Completed" ||
                        b.BookingStatus == "Cancelled" ||
                        b.BookingStatus == "NoShow"
                    ),

                // Sirf driver unstarted ride cancel kar sakta hai
                CanCancel =
                    isDriver && scheduled
            };


            // ==========================================
            // PASSENGER LIFECYCLE RESPONSE
            // ==========================================

            foreach (var booking in bookings)
            {
                // Passenger ki original ride request retrieve karna
                var request =
                    await _db.Set<RequestEntity>()
                        .AsNoTracking()
                        .FirstOrDefaultAsync(r =>
                            r.RequestId == booking.RequestId &&
                            r.RideShareId == rideId &&
                            r.RiderUserId == booking.RiderUserId
                        );

                if (request == null)
                {
                    throw new RideOperationException(
                        409,
                        "Passenger request is unavailable."
                    );
                }

                // Passenger ki current aur final fare retrieve karna
                var fare =
                    await _db.Set<RideCostCalculation>()
                        .AsNoTracking()
                        .SingleOrDefaultAsync(c =>
                            c.RequestId == request.RequestId
                        );

                // Driver arrival time retrieve karna
                DateTime? arrivedAt =
                    await GetArrivalTimeAsync(
                        rideId,
                        booking.BookingId
                    );

                // Yeh passenger next pickup hai ya nahi
                bool isNextPickup =
                    nextPassengerStop?.BookingId == booking.BookingId &&
                    nextPassengerStop?.StopType == "Pickup";

                // Yeh passenger next dropoff hai ya nahi
                bool isNextDropoff =
                    nextPassengerStop?.BookingId == booking.BookingId &&
                    nextPassengerStop?.StopType == "Dropoff";

                bool arrived =
                    booking.BookingStatus == "Arrived";

                bool confirmed =
                    booking.BookingStatus == "Confirmed";

                bool canNoShow = false;

                // Passenger ka no-show waiting time check karna
                if (isDriver &&
                    inProgress &&
                    arrived &&
                    arrivedAt.HasValue &&
                    booking.ScheduledPickupAt.HasValue)
                {
                    DateTime waitingStart =
                        arrivedAt.Value >
                        booking.ScheduledPickupAt.Value

                            ? arrivedAt.Value

                            : booking.ScheduledPickupAt.Value;

                    canNoShow =
                        now >= waitingStart.AddMinutes(
                            _timing.NoShowWaitMinutes
                        );
                }

                // Passenger ki information response mein add karna
                result.Passengers.Add(
                    new PassengerLifecycleDto
                    {
                        BookingId = booking.BookingId,
                        RiderName = riders.GetValueOrDefault(booking.RiderUserId ?? 0)?.FullName,
                        RiderProfileImageUrl = riders.GetValueOrDefault(booking.RiderUserId ?? 0)?.ProfileImageUrl,
                        SeatNumbers = seats.Where(seat => seat.BookingId == booking.BookingId)
                            .Select(seat => seat.Number).Distinct().OrderBy(number => number).ToList(),

                        RiderUserId =
                            Convert.ToInt32(booking.RiderUserId),

                        BookingStatus =
                            booking.BookingStatus ?? "",

                        PickupLocation =
                            request.PickupLocation ?? "",

                        DropoffLocation =
                            request.DropoffLocation ?? "",

                        RequestedSeats =
                            Convert.ToInt32(request.RequestedSeats),

                        ScheduledPickupAt =
                            AsUtc(booking.ScheduledPickupAt),

                        ArrivedAt =
                            AsUtc(arrivedAt),

                        PickupTime =
                            AsUtc(booking.PickupTime),

                        DropoffTime =
                            AsUtc(booking.DropoffTime),

                        CurrentAmount =
                            fare?.CurrentAmount,

                        FinalAmount =
                            fare?.FinalAmount,

                        // Driver arrive button show karna
                        CanArrive =
                            isDriver &&
                            inProgress &&
                            confirmed &&
                            isNextPickup,

                        // Passenger pickup button show karna
                        CanPickup =
                            isDriver &&
                            inProgress &&
                            arrived &&
                            isNextPickup,

                        // Passenger dropoff button show karna
                        CanDropoff =
                            isDriver &&
                            inProgress &&
                            booking.BookingStatus == "PickedUp" &&
                            isNextDropoff,

                        // No-show button show karna
                        CanMarkNoShow =
                            canNoShow,

                        // Wohi cancellation rule jo API command enforce karti hai.
                        CanCancel =
                            CanCancelBooking(ride, booking, now)
                    }
                );
            }


            // ==========================================
            // AUTHORIZED JOURNEY EVENT HISTORY
            // ==========================================

            // Current user ki authorized booking IDs
            var authorizedBookingIds =
                bookings.Select(b => b.BookingId).ToList();

            // Driver tamam ride events dekh sakta hai
            // Rider sirf common ride events aur apne booking events
            var events =
                await _db.Set<RideEvent>()
                    .AsNoTracking()
                    .Where(e =>
                        e.RideShareId == rideId &&
                        (
                            isDriver ||

                            e.BookingId == null ||

                            (
                                e.BookingId.HasValue &&
                                authorizedBookingIds.Contains(
                                    e.BookingId.Value
                                )
                            )
                        )
                    )
                    .OrderBy(e => e.OccurredAt)
                    .ThenBy(e => e.EventId)
                    .ToListAsync();

            // Database events ko RideEventDto mein convert karna
            foreach (var rideEvent in events)
            {
                result.Events.Add(
                    new RideEventDto
                    {
                        EventId = rideEvent.EventId,

                        BookingId = rideEvent.BookingId,

                        EventType = rideEvent.EventType ?? "",

                        OccurredAt =
                            AsUtc(rideEvent.OccurredAt)
                    }
                );
            }

            // Complete lifecycle response return karna
            return result;
        }


        // ==========================================
        // 15. RECORD RIDE EVENT
        // ==========================================

        private void AddEvent(
            int rideId,
            int? bookingId,
            int userId,
            string eventType,
            object? eventData = null)
        {
            // New historical event banana
            RideEvent rideEvent = new RideEvent
            {
                RideShareId = rideId,

                BookingId = bookingId,

                UserId = userId,

                EventType = eventType,

                OccurredAt = DateTime.UtcNow,

                // Optional additional event information
                EventDataJson =
                    eventData == null

                        ? null

                        : JsonSerializer.Serialize(eventData)
            };

            // RideEvent table mein event add karna
            _db.Set<RideEvent>().Add(rideEvent);

            // SaveChanges parent transaction karegi
        }


        // ==========================================
        // 16. RETRIEVE EVENT TIME
        // ==========================================

        private async Task<DateTime?> GetEventTimeAsync(
            int rideId,
            int? bookingId,
            string eventType)
        {
            // Required event ka latest timestamp retrieve karna
            return await _db.Set<RideEvent>()
                .AsNoTracking()
                .Where(e =>
                    e.RideShareId == rideId &&
                    e.BookingId == bookingId &&
                    e.EventType == eventType
                )
                .OrderByDescending(e => e.OccurredAt)
                .Select(e => (DateTime?)e.OccurredAt)
                .FirstOrDefaultAsync();
        }


        // Driver arrival ka actual timestamp retrieve karna
        private Task<DateTime?> GetArrivalTimeAsync(
            int rideId,
            int bookingId)
        {
            return GetEventTimeAsync(
                rideId,
                bookingId,
                "DriverArrived"
            );
        }


        // ==========================================
        // 17. LOCK RIDE FOR ATOMIC OPERATIONS
        // ==========================================

        private async Task<RideShare> LockRideAsync(int rideId)
        {
            // UPDLOCK aur HOLDLOCK ki madad se competing
            // booking aur lifecycle operations control karna
            var ride =
                await _db.Set<RideShare>()
                    .FromSqlInterpolated($@"
                        SELECT *
                        FROM dbo.RideShare WITH (UPDLOCK, HOLDLOCK)
                        WHERE RideShareId = {rideId}
                    ")
                    .SingleOrDefaultAsync();

            if (ride == null)
            {
                throw new RideOperationException(
                    404,
                    "Ride not found."
                );
            }

            return ride;
        }


        // ==========================================
        // 18. COMMON VALIDATION METHODS
        // ==========================================

        private static void EnsureInProgress(RideShare ride)
        {
            // Passenger lifecycle actions ke liye
            // driver journey active honi chahiye
            if (ride.RideStatus != "InProgress")
            {
                throw new RideOperationException(
                    409,
                    "Ride is not in progress."
                );
            }
        }


        // ==========================================
        // 19. UPDATE RIDE ROWVERSION
        // ==========================================

        private void TouchRide(RideShare ride)
        {
            // Child records change hone par parent ride ki
            // rowversion automatically update nahi hoti
            // Is liye parent property modified mark karna

            _db.Entry(ride)
                .Property(r => r.DepartureTime)
                .IsModified = true;
        }


        // ==========================================
        // 20. CONVERT DATABASE TIME TO UTC
        // ==========================================

        private static DateTimeOffset? AsUtc(DateTime? time)
        {
            if (!time.HasValue)
            {
                return null;
            }

            // SQL Server se receive hone wale time ko UTC banana
            return new DateTimeOffset(
                DateTime.SpecifyKind(
                    time.Value,
                    DateTimeKind.Utc
                )
            );
        }
    }
}
