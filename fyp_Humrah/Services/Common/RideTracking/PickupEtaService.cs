using System.Data;
using System.Text.Json;
using fyp_Humrah.Data;
using fyp_Humrah.Models;
using fyp_Humrah.DTOs.RideTracking;
using fyp_Humrah.Services.RideManagement.DriverRide;
using fyp_Humrah.Services.Common.RealTime;
using fyp_Humrah.Services.Common.Notifications;
using HumRah.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace fyp_Humrah.Services.Common.RideTracking
{
    public class PickupEtaService : IPickupEtaService
    {
        private readonly customDbContext _db;
        private readonly IRoutingService _routing;
        private readonly PickupEtaOptions _eta;
        private readonly TrackingOptions _tracking;

        // IRealtimeService: transaction ke baad refresh event bhejne wali service.
        private readonly IRealtimeService _realtime;

        // Existing class mein field add karna.
        private readonly RideNotificationService _rideNotifications;

        public PickupEtaService(
            customDbContext db,
            IRoutingService routing,
            IOptions<PickupEtaOptions> eta,
            IOptions<TrackingOptions> tracking,
            IRealtimeService realtime,
            RideNotificationService rideNotifications)
        {
            _db = db;
            _routing = routing;
            _eta = eta.Value;
            _tracking = tracking.Value;
            _realtime = realtime;
            _rideNotifications = rideNotifications;
        }

        // OSRM call se pehle database ki current state snapshot lena
        private class EtaSnapshot
        {
            public byte[] RideVersion { get; set; } = Array.Empty<byte>();
            public CoordinateDto DriverLocation { get; set; } = new();
            public CoordinateDto Destination { get; set; } = new();
            public DateTime CapturedAt { get; set; }
            public DateTime ReceivedAt { get; set; }
            public List<Stopover> Stops { get; set; } = new();
            public Dictionary<int, RideBooking> Bookings { get; set; }
                = new();
        }

        private class EtaPrediction
        {
            public int BookingId { get; set; }
            public decimal DistanceKm { get; set; }
            public short Minutes { get; set; }
            public DateTime ArrivalAt { get; set; }
        }

        // ==========================================
        // 1. REFRESH MULTI-PASSENGER PICKUP ETA
        // ==========================================
        public async Task<PickupEtaDto> RefreshAsync(
            int userId, int rideId,
            CancellationToken cancellationToken = default)
        {
            // Short transaction mein consistent snapshot read karna
            var snapshot = await CaptureAsync(userId, rideId);
            if (snapshot == null)
                return await GetAsync(userId, rideId);

            // Database lock ke baghair local OSRM call karna
            var routeRequest = new RouteRequestDto
            {
                Pickup = snapshot.DriverLocation,
                Destination = snapshot.Destination,
                Stopovers = snapshot.Stops.Select(s =>
                    (CoordinateDto?)ReadCoordinate(
                        s.Latitude, s.Longitude)).ToList(),
                IncludeAlternatives = false
            };

            var route = await _routing.GetRoutesAsync(
                routeRequest, cancellationToken);

            // Har stop aur destination ke liye aik route leg honi chahiye
            if (route.Routes.Count == 0 ||
                route.Waypoints.Count != snapshot.Stops.Count + 2 ||
                route.Waypoints.Any(w =>
                    !double.IsFinite(w.SnapDistanceMeters) ||
                    w.SnapDistanceMeters < 0 ||
                    w.SnapDistanceMeters > _eta.MaximumSnapDistanceMeters))
            {
                throw new RideOperationException(
                    409, "Remaining route could not be matched to roads.");
            }

            var selected = route.Routes[0];
            if (selected.Legs.Count != snapshot.Stops.Count + 1)
            {
                throw new RideOperationException(
                    502, "Routing engine returned invalid route legs.");
            }

            // Invalid routing values ko database mein save nahi karna
            foreach (var leg in selected.Legs)
            {
                if (!double.IsFinite(leg.DistanceMeters) ||
                    !double.IsFinite(leg.DurationSeconds) ||
                    leg.DistanceMeters < 0 || leg.DurationSeconds < 0)
                {
                    throw new RideOperationException(
                        502, "Routing engine returned invalid distances or durations.");
                }
            }

            DateTime calculatedAt = DateTime.UtcNow;
            var predictions = CalculatePredictions(
                snapshot, selected, calculatedAt);

            // Snapshot ab bhi current hai ya nahi, save se pehle check karna
            await SavePredictionsAsync(
                userId, rideId, snapshot, predictions, calculatedAt);

            return await GetAsync(userId, rideId);
        }

        // ==========================================
        // 2. CAPTURE ROUTE INPUTS UNDER RIDE LOCK
        // ==========================================
        private async Task<EtaSnapshot?> CaptureAsync(
            int userId, int rideId)
        {
            using var transaction = await _db.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireRideAsync(_db, rideId);

            var ride = await LockRideAsync(rideId);
            EnsureDriver(ride, userId);
            EnsureInProgress(ride);

            DateTime now = DateTime.UtcNow;
            var bookings = await _db.Set<RideBooking>()
                .AsNoTracking()
                .Where(b => b.RideShareId == rideId)
                .ToDictionaryAsync(b => b.BookingId);

            var waitingIds = bookings.Values
                .Where(b => b.BookingStatus == "Confirmed")
                .Select(b => b.BookingId).ToList();

            // Agar koi rider pickup ka wait nahi kar raha toh refresh nahi
            if (waitingIds.Count == 0)
            {
                await transaction.CommitAsync();
                return null;
            }

            var driver = await ReadDriverLocationAsync(ride);
            if (!HasFreshGps(driver, now, navigationAccuracy: true))
            {
                throw new RideOperationException(
                    409, "A fresh accurate driver GPS location is required.");
            }

            // Har confirmed rider ka recent estimate hai toh OSRM call skip
            var recentCount = await _db.Set<BookingPickupEstimate>()
                .CountAsync(e => waitingIds.Contains(e.BookingId) &&
                    e.CalculatedAt >= now.AddSeconds(-_eta.RefreshSeconds) &&
                    e.DriverEstimatedArrivalAt >= now &&
                    e.DriverLocationCapturedAt != null &&
                    e.DriverDistanceToPickupKm != null &&
                    e.DriverEtaToPickupMinutes != null &&
                    e.EstimateMethod == "OSRM");

            if (recentCount == waitingIds.Count)
            {
                await transaction.CommitAsync();
                return null;
            }

            var stops = await RemainingRideStops.LoadAsync(_db, rideId);

            // Existing internal OSRM limit ke andar rehna
            if (stops.Count > 60)
            {
                throw new RideOperationException(
                    409, "Too many remaining journey stops.");
            }

            var result = new EtaSnapshot
            {
                RideVersion = ride.RowVersion.ToArray(),
                DriverLocation = ReadCoordinate(
                    driver!.Latitude, driver.Longitude),
                Destination = ReadCoordinate(
                    ride.DestinationLatitude, ride.DestinationLongitude),
                CapturedAt = driver.LocationCapturedAt!.Value,
                ReceivedAt = driver.LocationReceivedAt!.Value,
                Stops = stops,
                Bookings = bookings
            };

            await transaction.CommitAsync();
            return result;
        }

        // ==========================================
        // 3. CALCULATE CUMULATIVE ROUTE DISTANCE AND ETA
        // ==========================================
        private List<EtaPrediction> CalculatePredictions(
            EtaSnapshot snapshot,
            RouteOptionDto route,
            DateTime calculatedAt)
        {
            double travelledMeters = 0;
            double elapsedSeconds = 0;
            List<EtaPrediction> result = new();

            for (int i = 0; i < snapshot.Stops.Count; i++)
            {
                var stop = snapshot.Stops[i];
                var leg = route.Legs[i];

                // Pehle wale tamam stops ki distance aur duration add karna
                travelledMeters += leg.DistanceMeters;
                elapsedSeconds += leg.DurationSeconds;

                // Invalid ya unrealistic total duration reject karna
                if (!double.IsFinite(travelledMeters) ||
                    !double.IsFinite(elapsedSeconds) ||
                    travelledMeters >= 100000000 ||
                    elapsedSeconds > short.MaxValue * 60.0)
                {
                    throw new RideOperationException(
                        409, "Remaining journey estimate is too large.");
                }

                DateTime arrivalAt = calculatedAt.AddSeconds(elapsedSeconds);

                if (stop.StopType == "DriverStop")
                {
                    // Intermediate stop par expected rukne ka waqt
                    elapsedSeconds += _eta.DriverStopDwellSeconds;
                    continue;
                }

                var booking = snapshot.Bookings[stop.BookingId!.Value];

                if (stop.StopType == "Pickup")
                {
                    // Sirf un riders ki prediction jo abhi pickup wait karte hain
                    // Arrived status ko lifecycle screen se show karna
                    if (booking.BookingStatus == "Confirmed")
                    {
                        result.Add(new EtaPrediction
                        {
                            BookingId = booking.BookingId,
                            DistanceKm = Math.Round(
                                (decimal)(travelledMeters / 1000), 3),
                            Minutes = (short)Math.Ceiling(elapsedSeconds / 60),
                            ArrivalAt = arrivalAt
                        });
                    }

                    // Driver jaldi aaye toh confirmed pickup time tak rukna
                    if (!booking.ScheduledPickupAt.HasValue)
                    {
                        throw new RideOperationException(
                            409, "Confirmed pickup time is missing.");
                    }

                    double earlyWait = (
                        booking.ScheduledPickupAt.Value - arrivalAt
                    ).TotalSeconds;

                    if (earlyWait > 0)
                        elapsedSeconds += earlyWait;

                    // Agle passenger ke ETA mein boarding time add karna
                    elapsedSeconds += _eta.PickupDwellSeconds;
                }
                else if (stop.StopType == "Dropoff")
                {
                    elapsedSeconds += _eta.DropoffDwellSeconds;
                }
            }

            return result;
        }

        // ==========================================
        // 4. SAVE PREDICTIONS ATOMICALLY
        // ==========================================
        private async Task SavePredictionsAsync(
            int userId, int rideId,
            EtaSnapshot snapshot,
            List<EtaPrediction> predictions,
            DateTime calculatedAt)
        {
            using var transaction = await _db.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireRideAsync(_db, rideId);

            // Pehli transaction se tracked ride entity reuse nahi karni
            var ride = await LockRideAsync(rideId);
            EnsureDriver(ride, userId);
            EnsureInProgress(ride);

            var driver = await ReadDriverLocationAsync(ride);
            DateTime now = DateTime.UtcNow;

            // Booking cancel, stop complete ya latest GPS update ho sakti hai
            if (!ride.RowVersion.SequenceEqual(snapshot.RideVersion) ||
                !HasFreshGps(driver, now, navigationAccuracy: true) ||
                driver!.LocationCapturedAt != snapshot.CapturedAt ||
                driver.LocationReceivedAt != snapshot.ReceivedAt ||
                calculatedAt < now.AddSeconds(-_eta.StaleSeconds))
            {
                throw new RideOperationException(
                    409, "Journey changed during calculation. Refresh again.");
            }

            var bookingIds = await _db.Set<RideBooking>()
                .AsNoTracking()
                .Where(b => b.RideShareId == rideId &&
                    b.BookingStatus == "Confirmed")
                .Select(b => b.BookingId).ToListAsync();

            // Har waiting booking ka estimate lazmi hona chahiye
            if (predictions.Count != bookingIds.Count ||
                !predictions.Select(p => p.BookingId).ToHashSet()
                    .SetEquals(bookingIds))
            {
                throw new RideOperationException(
                    409, "Pickup estimate inputs changed.");
            }

            var existing = await _db.Set<BookingPickupEstimate>()
                .Where(e => _db.Set<RideBooking>().Any(b =>
                    b.BookingId == e.BookingId && b.RideShareId == rideId))
                .ToListAsync();

            // Purani calculation nayi prediction overwrite na kare
            if (existing.Any(e => e.CalculatedAt > calculatedAt))
            {
                await transaction.CommitAsync();
                return;
            }

            // Arrived, completed ya cancelled rider ki prediction hata dena
            var unused = existing.Where(e =>
                !bookingIds.Contains(e.BookingId)).ToList();
            _db.Set<BookingPickupEstimate>().RemoveRange(unused);

            foreach (var prediction in predictions)
            {
                var estimate = existing.SingleOrDefault(e =>
                    e.BookingId == prediction.BookingId);

                if (estimate == null)
                {
                    estimate = new BookingPickupEstimate
                    {
                        BookingId = prediction.BookingId
                    };
                    _db.Set<BookingPickupEstimate>().Add(estimate);
                }

                estimate.DriverDistanceToPickupKm = prediction.DistanceKm;
                estimate.DriverEtaToPickupMinutes = prediction.Minutes;
                estimate.DriverEstimatedArrivalAt = prediction.ArrivalAt;
                estimate.DriverLocationCapturedAt = snapshot.CapturedAt;
                estimate.CalculatedAt = calculatedAt;
                estimate.EstimateMethod = "OSRM";

                // Car routing ko pedestrian routing nahi samajhna
                estimate.RiderDistanceToPickupKm = null;
                estimate.RiderEtaToPickupMinutes = null;
                estimate.RiderLocationCapturedAt = null;

                // Sirf revalidated waiting passenger ke liye ETA threshold alert.
                var currentBooking = await _db.Set<RideBooking>().SingleAsync(b =>
                    b.BookingId == prediction.BookingId && b.RideShareId == rideId);
                await _rideNotifications.PickupEstimateAsync(currentBooking,
                    prediction.Minutes, prediction.ArrivalAt);
            }

            // GPS prediction se ride ki rowversion change nahi karni
            int changes = await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            // Latest ETA ya estimate invalidation save ho gayi hai.
            if (changes > 0)
                await _realtime.PickupEtaChangedAsync(rideId);
        }

        // ==========================================
        // 5. GET AUTHORIZED PICKUP ESTIMATES
        // ==========================================
        public async Task<PickupEtaDto> GetAsync(int userId, int rideId)
        {
            using var transaction = await _db.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireRideAsync(_db, rideId);

            var ride = await LockRideAsync(rideId);
            bool isDriver = ride.DriverUserId == userId;

            if (ride.RideStatus != "Scheduled" &&
                ride.RideStatus != "InProgress")
            {
                throw new RideOperationException(404, "Active ride not found.");
            }

            // Rider ko kisi doosre passenger ki prediction nahi deni
            var bookings = await _db.Set<RideBooking>()
                .AsNoTracking()
                .Where(b => b.RideShareId == rideId &&
                    (isDriver || b.RiderUserId == userId) &&
                    (b.BookingStatus == "Confirmed" ||
                     b.BookingStatus == "Arrived" ||
                     b.BookingStatus == "PickedUp"))
                .ToListAsync();

            if (!isDriver && bookings.Count == 0)
                throw new RideOperationException(404, "Active ride not found.");

            DateTime now = DateTime.UtcNow;
            var driver = await ReadDriverLocationAsync(ride);
            bool fresh = ride.RideStatus == "InProgress" &&
                HasFreshGps(driver, now, navigationAccuracy: true);

            var result = new PickupEtaDto
            {
                RideShareId = rideId,
                RideMode = ride.RideMode,
                RideStatus = ride.RideStatus ?? "",
                ServerTime = new DateTimeOffset(now),
                HasFreshDriverLocation = fresh
            };

            // Next stop ki private details sirf driver ke liye
            if (isDriver && ride.RideStatus == "InProgress")
            {
                var stops = await RemainingRideStops.LoadAsync(_db, rideId);
                var next = stops.FirstOrDefault();
                result.NextStopId = next?.StopoverId;
                result.NextStopType = next?.StopType;
                result.NextBookingId = next?.BookingId;
                result.CanCompleteDriverStop = next?.StopType == "DriverStop";
            }

            var ids = bookings.Select(b => b.BookingId).ToList();
            var estimates = await _db.Set<BookingPickupEstimate>()
                .AsNoTracking()
                .Where(e => ids.Contains(e.BookingId))
                .ToDictionaryAsync(e => e.BookingId);

            foreach (var booking in bookings)
            {
                estimates.TryGetValue(booking.BookingId, out var estimate);

                // Purani prediction ya sharing band hone par data hide karna
                bool available = fresh &&
                    booking.BookingStatus == "Confirmed" &&
                    estimate != null && estimate.EstimateMethod == "OSRM" &&
                    estimate.CalculatedAt.HasValue &&
                    estimate.CalculatedAt >= now.AddSeconds(-_eta.StaleSeconds) &&
                    estimate.DriverLocationCapturedAt.HasValue &&
                    estimate.DriverLocationCapturedAt <= driver!.LocationCapturedAt &&
                    estimate.DriverDistanceToPickupKm.HasValue &&
                    estimate.DriverEtaToPickupMinutes.HasValue &&
                    estimate.DriverEstimatedArrivalAt.HasValue &&
                    estimate.DriverEstimatedArrivalAt >= now;

                var item = new PassengerPickupEtaDto
                {
                    BookingId = booking.BookingId,
                    BookingStatus = booking.BookingStatus ?? "",
                    ScheduledPickupAt = AsUtc(booking.ScheduledPickupAt),
                    IsEstimateAvailable = available
                };

                if (available)
                {
                    // Saved prediction ki remaining minutes current time se
                    item.DriverDistanceToPickupKm =
                        estimate!.DriverDistanceToPickupKm;
                    item.DriverEtaToPickupMinutes = (short)Math.Clamp(
                        Math.Ceiling((estimate.DriverEstimatedArrivalAt!.Value -
                            now).TotalMinutes), 0, short.MaxValue);
                    item.DriverEstimatedArrivalAt =
                        AsUtc(estimate.DriverEstimatedArrivalAt);
                    item.CalculatedAt = AsUtc(estimate.CalculatedAt);
                    item.EstimateMethod = estimate.EstimateMethod;
                }

                result.Passengers.Add(item);
            }

            await transaction.CommitAsync();
            return result;
        }

        // ==========================================
        // 6. COMPLETE AN INTERMEDIATE DRIVER STOP
        // ==========================================
        public async Task<PickupEtaDto> CompleteDriverStopAsync(
            int userId, int rideId, int stopId)
        {
            using var transaction = await _db.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireRideAsync(_db, rideId);

            // Ride entity update ke liye tracking enabled karna
            var ride = await LockRideAsync(rideId, track: true);
            EnsureDriver(ride, userId);
            EnsureInProgress(ride);

            var stops = await RemainingRideStops.LoadAsync(_db, rideId);
            var next = stops.FirstOrDefault();
            if (next == null || next.StopoverId != stopId ||
                next.BookingId.HasValue || next.StopType != "DriverStop")
            {
                throw new RideOperationException(
                    409, "Only the next driver stop can be completed.");
            }

            // Driver ne stop complete kiya, history mein record karna
            _db.Set<RideEvent>().Add(new RideEvent
            {
                RideShareId = rideId,
                BookingId = null,
                UserId = userId,
                EventType = "DriverStopCompleted",
                EventDataJson = JsonSerializer.Serialize(new
                {
                    stopoverId = stopId
                }),
                OccurredAt = DateTime.UtcNow
            });

            // Remaining route badal gayi, old predictions invalid karna
            await RemainingRideStops.InvalidateEstimatesAsync(_db, rideId);

            // Driver stop complete hone par previous navigation progress clear karna
            await RemainingRideStops.ClearNavigationProgressAsync(_db, rideId);

            // In-flight route calculation ko stale banane ke liye rowversion
            _db.Entry(ride).Property(r => r.DepartureTime).IsModified = true;

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
            // Driver stop complete hua; remaining route aur ETA refresh karna.
            await _realtime.LifecycleChangedAsync(rideId);
            return await GetAsync(userId, rideId);
        }

        // ==========================================
        // 7. GPS AND SQL HELPERS
        // ==========================================
        private Task<RideLiveStatus?> ReadDriverLocationAsync(RideShare ride)
        {
            return _db.Set<RideLiveStatus>()
                .AsNoTracking()
                .SingleOrDefaultAsync(s =>
                    s.RideShareId == ride.RideShareId &&
                    s.UserId == ride.DriverUserId &&
                    s.BookingId == null && s.ParticipantRole == "Driver");
        }

        private bool HasFreshGps(
            RideLiveStatus? driver, DateTime now, bool navigationAccuracy)
        {
            decimal limit = navigationAccuracy
                ? _tracking.NavigationAccuracyMeters
                : _tracking.MaximumAccuracyMeters;

            return driver != null &&
                driver.LocationSharingEnabled == true &&
                !driver.TrackingEndedAt.HasValue &&
                driver.Latitude.HasValue && driver.Longitude.HasValue &&
                driver.Latitude.Value >= -90 && driver.Latitude.Value <= 90 &&
                driver.Longitude.Value >= -180 && driver.Longitude.Value <= 180 &&
                driver.LocationAccuracyMeters.HasValue &&
                driver.LocationAccuracyMeters.Value > 0 &&
                driver.LocationAccuracyMeters.Value <= limit &&
                driver.LocationCapturedAt.HasValue &&
                driver.LocationReceivedAt.HasValue &&
                driver.LocationCapturedAt.Value >=
                    now.AddSeconds(-_tracking.StaleLocationSeconds) &&
                driver.LocationReceivedAt.Value >=
                    now.AddSeconds(-_tracking.StaleLocationSeconds) &&
                driver.LocationCapturedAt.Value <=
                    now.AddSeconds(_tracking.MaximumFutureSeconds) &&
                driver.LocationReceivedAt.Value <= now;
        }

        private static CoordinateDto ReadCoordinate(
            decimal? latitude, decimal? longitude)
        {
            if (!latitude.HasValue || !longitude.HasValue ||
                latitude.Value < -90 || latitude.Value > 90 ||
                longitude.Value < -180 || longitude.Value > 180)
            {
                throw new RideOperationException(
                    409, "Journey coordinates are invalid.");
            }

            return new CoordinateDto
            {
                Latitude = (double)latitude.Value,
                Longitude = (double)longitude.Value
            };
        }

        private async Task<RideShare> LockRideAsync(
            int rideId, bool track = false)
        {
            // Booking aur lifecycle ki same database lock strategy
            var query = _db.Set<RideShare>().FromSqlInterpolated($@"
                SELECT * FROM dbo.RideShare WITH (UPDLOCK, HOLDLOCK)
                WHERE RideShareId = {rideId}");

            // Snapshot aur save recheck hamesha fresh read karein
            var ride = track
                ? await query.SingleOrDefaultAsync()
                : await query.AsNoTracking().SingleOrDefaultAsync();

            if (ride == null)
                throw new RideOperationException(404, "Ride not found.");

            return ride;
        }

        private static void EnsureDriver(RideShare ride, int userId)
        {
            if (ride.DriverUserId != userId)
                throw new RideOperationException(404, "Ride not found.");
        }

        private static void EnsureInProgress(RideShare ride)
        {
            if (ride.RideStatus != "InProgress")
                throw new RideOperationException(409, "Ride is not in progress.");
        }

        private static DateTimeOffset? AsUtc(DateTime? value)
        {
            if (!value.HasValue) return null;
            return new DateTimeOffset(DateTime.SpecifyKind(
                value.Value, DateTimeKind.Utc));
        }
    }
}
