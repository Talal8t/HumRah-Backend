using System.Data;
using System.Text.Json;
using fyp_Humrah.Data;
using fyp_Humrah.Models;
using fyp_Humrah.DTOs.RideTracking;
using fyp_Humrah.BusinessLogic.Matching;
using fyp_Humrah.Services.RideManagement.DriverRide;
using fyp_Humrah.Services.Common.RealTime;
using HumRah.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace fyp_Humrah.Services.Common.RideTracking
{
    public class RideNavigationService : IRideNavigationService
    {
        private readonly customDbContext _db;
        private readonly IRoutingService _routing;
        private readonly NavigationOptions _options;
        private readonly TrackingOptions _tracking;
        // IRealtimeService: transaction ke baad refresh event bhejne wali service.
        private readonly IRealtimeService _realtime;
        private static readonly JsonSerializerOptions JsonOptions =
            new JsonSerializerOptions(JsonSerializerDefaults.Web);

        public RideNavigationService(
            customDbContext db,
            IRoutingService routing,
            IOptions<NavigationOptions> options,
            IOptions<TrackingOptions> tracking,
            IRealtimeService realtime)
        {
            _db = db;
            _routing = routing;
            _options = options.Value;
            _tracking = tracking.Value;
            _realtime = realtime;
        }

        // OSRM call ke liye immutable inputs ka snapshot
        private class RouteSnapshot
        {
            public byte[] RideVersion { get; set; } = Array.Empty<byte>();
            public byte[] StateVersion { get; set; } = Array.Empty<byte>();
            public DateTime CapturedAt { get; set; }
            public DateTime ReceivedAt { get; set; }
            public CoordinateDto Origin { get; set; } = new();
            public CoordinateDto Destination { get; set; } = new();
            public List<CoordinateDto?> Stops { get; set; } = new();
        }

        // ==========================================
        // 1. PROCESS GPS AND AUTOMATICALLY REROUTE
        // ==========================================
        public async Task<NavigationDto> ProcessAsync(
            int userId, int rideId,
            CancellationToken cancellationToken = default)
        {
            // Pehle latest GPS aur route ki state check karna
            var snapshot = await CaptureAsync(userId, rideId);
            if (snapshot == null)
                return await GetAsync(userId, rideId);

            RouteOptionDto selected;
            NavigationProjection projection;

            try
            {
                // SQL transaction ke bahar offline OSRM call karna
                var response = await _routing.GetRoutesAsync(
                    new RouteRequestDto
                    {
                        Pickup = snapshot.Origin,
                        Destination = snapshot.Destination,
                        Stopovers = snapshot.Stops,
                        IncludeAlternatives = false,
                        IncludeSteps = true
                    }, cancellationToken);

                selected = ValidateRoute(response, snapshot);

                // Nayi route ki shuruat par GPS projection calculate karna
                projection = NavigationProgressCalculator.Project(
                    snapshot.Origin, selected.Geometry.Coordinates,
                    0, _options.MinimumLookAheadMeters)
                    ?? throw InvalidRoute();

                if (projection.DistanceMeters > _options.OffRouteMeters)
                    throw InvalidRoute();
            }
            catch (RoutingException)
            {
                await MarkFailureAsync(userId, rideId, snapshot);
                throw;
            }
            catch (HttpRequestException)
            {
                await MarkFailureAsync(userId, rideId, snapshot);
                throw;
            }
            catch (OperationCanceledException)
                when (!cancellationToken.IsCancellationRequested)
            {
                await MarkFailureAsync(userId, rideId, snapshot);
                throw;
            }
            catch (RideOperationException)
            {
                await MarkFailureAsync(userId, rideId, snapshot);
                throw;
            }

            // OSRM result tabhi save hoga agar inputs ab bhi current hain
            await InstallRouteAsync(
                userId, rideId, snapshot, selected, projection);

            return await GetAsync(userId, rideId);
        }

        // ==========================================
        // 2. CHECK CURRENT ROUTE AND RESERVE OSRM CALL
        // ==========================================
        private async Task<RouteSnapshot?> CaptureAsync(
            int userId, int rideId)
        {
            using var transaction = await _db.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireRideAsync(_db, rideId);

            var ride = await LockRideAsync(rideId, userId);
            var driver = await ReadDriverAsync(ride, track: true);
            var state = await _db.Set<RideNavigationState>()
                .SingleOrDefaultAsync(s => s.RideShareId == rideId);
            DateTime now = DateTime.UtcNow;

            // Inaccurate ya stale GPS par route progress update nahi karni
            if (!HasFreshGps(driver, now))
            {
                if (state != null)
                {
                    state.Status = "WaitingForGps";
                    state.ConsecutiveOffRoute = 0;
                    state.LastOffRouteCapturedAt = null;
                    state.DistanceFromRouteMeters = null;
                    // Inaccurate fix ko baad mein duplicate count nahi karna
                    if (driver?.LocationCapturedAt is DateTime invalidAt &&
                        (!state.LastProcessedCapturedAt.HasValue ||
                         invalidAt > state.LastProcessedCapturedAt.Value))
                        state.LastProcessedCapturedAt = invalidAt;
                }
                if (driver != null)
                    driver.RouteProgressKm = null;

                int gpsChanges = await _db.SaveChangesAsync();
                await transaction.CommitAsync();
                // Navigation instructions sirf driver ke devices refresh karenge.
                if (gpsChanges > 0)
                    await _realtime.NavigationChangedAsync(rideId);
                DetachInputs(state, driver);
                return null;
            }

            var gps = ReadCoordinate(driver!.Latitude, driver.Longitude);
            DateTime capturedAt = driver.LocationCapturedAt!.Value;
            DateTime receivedAt = driver.LocationReceivedAt!.Value;

            if (state == null)
            {
                state = new RideNavigationState { RideShareId = rideId };
                _db.Set<RideNavigationState>().Add(state);
            }

            bool sameRideVersion = SameRideVersion(state, ride);
            RouteOptionDto? activeRoute = sameRideVersion
                ? ReadRoute(state.RouteJson) : null;
            bool routeMissing = activeRoute == null || !state.RouteId.HasValue;
            bool newFix = !state.LastProcessedCapturedAt.HasValue ||
                capturedAt > state.LastProcessedCapturedAt.Value;

            // Same GPS timestamp ko teen readings nahi samajhna
            if (!newFix && (!routeMissing ||
                (state.LastAttemptAt.HasValue &&
                 now < state.LastAttemptAt.Value.AddSeconds(
                     _options.RerouteCooldownSeconds))))
            {
                await transaction.CommitAsync();
                DetachInputs(state, driver);
                return null;
            }

            // Ride state ya remaining stops badle toh old route invalid hai
            bool wasOnRoute = state.Status == "OnRoute" && state.RouteId.HasValue;
            bool needsRoute = routeMissing;
            bool waypointsRetired = false;
            if (routeMissing)
            {
                state.Status = "WaitingForRoute";
                state.ConsecutiveOffRoute = 0;
                state.LastOffRouteCapturedAt = null;
                state.DistanceFromRouteMeters = null;
                driver.RouteProgressKm = null;
            }
            else if (newFix)
            {
                // Sirf naye GPS fix par route deviation check karna
                var previousVersion = ride.RowVersion.ToArray();
                needsRoute = await ProcessFixAsync(
                    state, activeRoute!, driver, gps, capturedAt, ride);
                waypointsRetired = !previousVersion.SequenceEqual(ride.RowVersion);
            }

            if (newFix)
                state.LastProcessedCapturedAt = capturedAt;

            RouteSnapshot? snapshot = null;

            // Har OSRM attempt ke darmiyan cooldown lazmi hai
            bool cooldownPassed = !state.LastAttemptAt.HasValue ||
                now >= state.LastAttemptAt.Value.AddSeconds(
                    _options.RerouteCooldownSeconds);

            if (needsRoute && cooldownPassed)
            {
                // Confirmed pickups, dropoffs aur driver stops preserve karna
                var stops = await RemainingRideStops.LoadAsync(_db, rideId);
                if (stops.Count > 60)
                    throw new RideOperationException(
                        409, "Too many remaining journey stops.");

                snapshot = new RouteSnapshot
                {
                    RideVersion = ride.RowVersion.ToArray(),
                    CapturedAt = capturedAt,
                    ReceivedAt = receivedAt,
                    Origin = gps,
                    Destination = ReadCoordinate(
                        ride.DestinationLatitude, ride.DestinationLongitude),
                    Stops = stops.Select(s => (CoordinateDto?)ReadCoordinate(
                        s.Latitude, s.Longitude)).ToList()
                };

                // Attempt start ka waqt save karna, failure par bhi throttle
                state.LastAttemptAt = now;
                state.Status = "Rerouting";
                driver.RouteProgressKm = null;

                // Purani pickup predictions ko valid na samajhna
                await RemainingRideStops.InvalidateEstimatesAsync(_db, rideId);
            }

            bool estimatesRemoved = waypointsRetired || _db.ChangeTracker.Entries<BookingPickupEstimate>()
                .Any(entry => entry.State == EntityState.Deleted);
            int changes = await _db.SaveChangesAsync();

            if (snapshot != null)
                snapshot.StateVersion = state.StateVersion.ToArray();

            await transaction.CommitAsync();

            // Navigation instructions sirf driver ke devices refresh karenge.
            if (changes > 0 && (snapshot == null || wasOnRoute))
                await _realtime.NavigationChangedAsync(rideId);

            if (waypointsRetired)
                await _realtime.LifecycleChangedAsync(rideId);

            // Rerouting se purane ETA invalidate hue; riders ko refresh hint.
            if (estimatesRemoved)
                await _realtime.PickupEtaChangedAsync(rideId);

            // Agli transaction fresh database state read karegi
            DetachInputs(state, driver);
            return snapshot;
        }

        // ==========================================
        // 3. PROJECT GPS AND CONFIRM OFF-ROUTE MOVEMENT
        // ==========================================
        private async Task<bool> ProcessFixAsync(
            RideNavigationState state, RouteOptionDto route,
            RideLiveStatus driver, CoordinateDto gps, DateTime capturedAt, RideShare ride)
        {
            double elapsed = state.LastOnRouteCapturedAt.HasValue
                ? (capturedAt - state.LastOnRouteCapturedAt.Value).TotalSeconds
                : 0;
            elapsed = Math.Clamp(elapsed, 0, 30);

            // Crossings par future route leg mein jump na karna
            double minimum = Math.Max(0,
                state.GeometryProgressMeters - _options.BacktrackMeters);
            double maximum = state.GeometryProgressMeters + Math.Max(
                _options.MinimumLookAheadMeters,
                elapsed * _options.MaximumProgressSpeedMps);

            var projection = NavigationProgressCalculator.Project(
                gps, route.Geometry.Coordinates, minimum, maximum);

            // GPS accuracy se bara deviation threshold use karna
            double threshold = Math.Max(_options.OffRouteMeters,
                2 * (double)driver.LocationAccuracyMeters!.Value);
            state.DistanceFromRouteMeters = projection?.DistanceMeters;

            // Sirf reliable bounded projection par pehle optional waypoints retire karna.
            // Passenger pickup/dropoff GPS se khud complete nahin honge.
            if (projection != null && projection.DistanceMeters <= threshold)
            {
                var stops = await RemainingRideStops.LoadAsync(_db, ride.RideShareId);
                int optionalPrefix = stops.TakeWhile(s =>
                    !s.BookingId.HasValue && s.StopType == "DriverStop").Count();
                int passed = route.Legs.Count == stops.Count + 1
                    ? VisualGuidanceCalculator.CountPassedDriverWaypoints(
                        route, projection.AlongMeters, threshold, optionalPrefix)
                    : 0;
                if (passed > 0)
                {
                    _db.Set<RideEvent>().Add(new RideEvent
                    {
                        RideShareId = ride.RideShareId,
                        UserId = ride.DriverUserId,
                        EventType = "DriverWaypointRetired",
                        OccurredAt = DateTime.UtcNow,
                        EventDataJson = JsonSerializer.Serialize(new
                        {
                            retiredDriverStopIds = stops.Take(passed).Select(s => s.StopoverId).ToList(),
                            reason = "RouteProgress",
                            capturedAt
                        }, JsonOptions)
                    });
                    await RemainingRideStops.InvalidateEstimatesAsync(_db, ride.RideShareId);
                    // Purani route dobara use na ho, cooldown ke dauran bhi nahin.
                    state.RouteId = null;
                    state.Status = "WaitingForRoute";
                    state.ConsecutiveOffRoute = 0;
                    state.LastOffRouteCapturedAt = null;
                    driver.RouteProgressKm = null;
                    // Sirf rowversion badalna; asal route aur fares barqarar hain.
                    await _db.Database.ExecuteSqlInterpolatedAsync($@"
                        UPDATE dbo.RideShare SET DepartureTime = DepartureTime
                        WHERE RideShareId = {ride.RideShareId}");
                    ride.RowVersion = (await ReadLockedRideAsync(ride.RideShareId))!.RowVersion;
                    // Isi transaction mein remaining stops aur snapshot ko latest history milni chahiye.
                    await _db.SaveChangesAsync();
                    return true;
                }
            }

            // Mandatory passenger stop cross karna ab bhi deviation hai
            if (projection != null && projection.DistanceMeters <= threshold &&
                !VisualGuidanceCalculator.HasPassedPendingStop(
                    route, projection.AlongMeters, threshold))
            {
                // Driver route par hai, deviation counter reset karna
                state.ConsecutiveOffRoute = 0;
                state.LastOffRouteCapturedAt = null;
                state.Status = "OnRoute";
                state.GeometryProgressMeters = projection.AlongMeters;
                state.GeometryLengthMeters = projection.GeometryLengthMeters;
                state.LastOnRouteCapturedAt = capturedAt;
                SetProgress(driver, route, projection);
                return false;
            }

            // Sirf lagatar accurate aur distinct readings count karna
            if (!state.LastOffRouteCapturedAt.HasValue ||
                (capturedAt - state.LastOffRouteCapturedAt.Value)
                    .TotalSeconds > _options.MaximumFixGapSeconds)
                state.ConsecutiveOffRoute = 0;

            state.ConsecutiveOffRoute = Math.Min(
                state.ConsecutiveOffRoute + 1, _options.RequiredOffRouteFixes);
            state.LastOffRouteCapturedAt = capturedAt;
            driver.RouteProgressKm = null;

            bool confirmed = state.ConsecutiveOffRoute >=
                _options.RequiredOffRouteFixes;
            state.Status = confirmed ? "OffRoute" : "CheckingDeviation";
            return confirmed;
        }

        // ==========================================
        // 4. INSTALL FRESH REMAINING ROUTE ATOMICALLY
        // ==========================================
        private async Task InstallRouteAsync(
            int userId, int rideId, RouteSnapshot snapshot,
            RouteOptionDto route, NavigationProjection projection)
        {
            using var transaction = await _db.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireRideAsync(_db, rideId);

            var ride = await LockRideAsync(rideId, userId);
            var driver = await ReadDriverAsync(ride, track: true);
            var state = await _db.Set<RideNavigationState>()
                .SingleOrDefaultAsync(s => s.RideShareId == rideId);

            DateTime now = DateTime.UtcNow;
            // Slow OSRM response latest booking/GPS state overwrite na kare
            if (!MatchesSnapshot(ride, driver, state, snapshot, now))
                throw new RideOperationException(
                    409, "Journey changed during routing. Process latest GPS.");

            state!.RouteId = Guid.NewGuid();
            state.RideVersion = snapshot.RideVersion.ToArray();
            state.RouteJson = JsonSerializer.Serialize(route, JsonOptions);
            state.CalculatedAt = now;
            state.Status = "OnRoute";
            state.GeometryProgressMeters = projection.AlongMeters;
            state.GeometryLengthMeters = projection.GeometryLengthMeters;
            state.DistanceFromRouteMeters = projection.DistanceMeters;
            state.ConsecutiveOffRoute = 0;
            state.LastOffRouteCapturedAt = null;
            state.LastOnRouteCapturedAt = snapshot.CapturedAt;
            state.LastProcessedCapturedAt = snapshot.CapturedAt;
            SetProgress(driver!, route, projection);

            // RideShare ki original geometry aur fare bilkul change nahi karni
            await RemainingRideStops.InvalidateEstimatesAsync(_db, rideId);
            bool estimatesRemoved = _db.ChangeTracker.Entries<BookingPickupEstimate>()
                .Any(entry => entry.State == EntityState.Deleted);
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
            // Navigation instructions sirf driver ke devices refresh karenge.
            await _realtime.NavigationChangedAsync(rideId);

            // Rerouting se purane ETA invalidate hue; riders ko refresh hint.
            if (estimatesRemoved)
                await _realtime.PickupEtaChangedAsync(rideId);

            DetachInputs(state, driver);
        }

        // ==========================================
        // 5. ROUTING FAILURE KO SAFELY RECORD KARNA
        // ==========================================
        private async Task MarkFailureAsync(
            int userId, int rideId, RouteSnapshot snapshot)
        {
            using var transaction = await _db.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireRideAsync(_db, rideId);

            // Ride complete/cancel ho chuki ho toh stale failure save nahi karna
            var ride = await ReadLockedRideAsync(rideId);
            if (ride == null || ride.DriverUserId != userId ||
                ride.RideStatus != "InProgress")
                return;

            var driver = await ReadDriverAsync(ride, track: false);
            var state = await _db.Set<RideNavigationState>()
                .SingleOrDefaultAsync(s => s.RideShareId == rideId);

            bool failed = MatchesSnapshot(ride, driver, state, snapshot, DateTime.UtcNow);
            if (failed)
            {
                state!.Status = "RouteUnavailable";
                await _db.SaveChangesAsync();
            }

            await transaction.CommitAsync();
            // Navigation instructions sirf driver ke devices refresh karenge.
            if (failed)
                await _realtime.NavigationChangedAsync(rideId);
            DetachInputs(state, null);
        }

        // ==========================================
        // 6. READ PRIVATE DRIVER NAVIGATION STATE
        // ==========================================
        public async Task<NavigationDto> GetAsync(int userId, int rideId)
        {
            using var transaction = await _db.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireRideAsync(_db, rideId);

            var ride = await LockRideAsync(rideId, userId);
            var driver = await ReadDriverAsync(ride, track: false);
            var state = await _db.Set<RideNavigationState>()
                .AsNoTracking().SingleOrDefaultAsync(s => s.RideShareId == rideId);
            DateTime now = DateTime.UtcNow;
            bool fresh = HasFreshGps(driver, now);
            bool versionMatches = state != null && SameRideVersion(state, ride);
            bool processed = state != null &&
                state.LastProcessedCapturedAt.HasValue &&
                state.LastProcessedCapturedAt == driver?.LocationCapturedAt;
            var result = new NavigationDto
            {
                RideShareId = rideId,
                RideMode = ride.RideMode,
                ServerTime = new DateTimeOffset(now),
                HasFreshDriverLocation = fresh,
                Status = !fresh ? "WaitingForGps" :
                    state == null ? "WaitingForRoute" :
                    !versionMatches ?
                        (state.Status == "Rerouting" || state.Status == "RouteUnavailable"
                            ? state.Status : "WaitingForRoute") :
                    !processed ? "WaitingForProcessing" : state.Status,
                IsReroutingRequired = fresh &&
                    (!versionMatches || state?.RouteId == null ||
                     state.Status == "OffRoute" || state.Status == "Rerouting" ||
                     state.Status == "RouteUnavailable")
            };

            // Inaccurate, stale ya off-route state mein navigation hide karna
            if (fresh && versionMatches && processed && state != null)
            {
                result.ConsecutiveOffRoute = state.ConsecutiveOffRoute;
                result.DistanceFromRouteMeters = state.DistanceFromRouteMeters;
                result.ProcessedGpsAt = AsUtc(state.LastProcessedCapturedAt);

                if (state.Status == "OnRoute" && state.RouteId.HasValue)
                {
                    var route = ReadRoute(state.RouteJson);
                    if (route != null)
                    {
                        result.IsRouteUsable = true;
                        result.RouteId = state.RouteId;
                        result.Route = route;
                        result.CalculatedAt = AsUtc(state.CalculatedAt);
                        result.ProgressMeters = GetRouteProgress(
                            route, state.GeometryProgressMeters,
                            state.GeometryLengthMeters);
                        result.RemainingDistanceMeters = Math.Max(0,
                            route.DistanceMeters - result.ProgressMeters.Value);

                        // Pehla pending stop same lifecycle helper se lena
                        var remainingStops = await RemainingRideStops.LoadAsync(_db, rideId);
                        if (route.Legs.Count == remainingStops.Count + 1)
                        {
                            var nextStop = remainingStops.FirstOrDefault();
                            // Next turn aur remaining driving time calculate karna
                            result.Guidance = VisualGuidanceCalculator.Calculate(
                                route, state.GeometryProgressMeters,
                                nextStop?.StopoverId, nextStop?.BookingId,
                                nextStop?.StopType ?? "Destination");
                        }
                    }
                    else
                    {
                        result.Status = "WaitingForRoute";
                        result.IsReroutingRequired = true;
                    }
                }
            }

            await transaction.CommitAsync();
            return result;
        }

        // ==========================================
        // 7. VALIDATE OSRM ROUTE AND GEOMETRY
        // ==========================================
        private RouteOptionDto ValidateRoute(
            RouteResponseDto response, RouteSnapshot snapshot)
        {
            if (response.Routes.Count == 0 ||
                response.Waypoints.Count != snapshot.Stops.Count + 2 ||
                response.Waypoints.Any(w =>
                    !double.IsFinite(w.SnapDistanceMeters) ||
                    w.SnapDistanceMeters < 0 ||
                    w.SnapDistanceMeters > _options.MaximumSnapDistanceMeters) ||
                response.Waypoints[0].SnapDistanceMeters > _options.OffRouteMeters)
                throw InvalidRoute();

            var route = response.Routes[0];
            if (route.Geometry == null ||
                route.Legs.Count != snapshot.Stops.Count + 1 ||
                !double.IsFinite(route.DistanceMeters) || route.DistanceMeters < 0 ||
                route.DistanceMeters >= 100000000 ||
                !double.IsFinite(route.DurationSeconds) || route.DurationSeconds < 0 ||
                route.Legs.Any(l => !double.IsFinite(l.DistanceMeters) ||
                    !double.IsFinite(l.DurationSeconds) ||
                    l.DistanceMeters < 0 || l.DurationSeconds < 0))
                throw InvalidRoute();

            try
            {
                double length = NavigationProgressCalculator.GetLength(
                    route.Geometry.Coordinates);
                if (length <= 0 && route.DistanceMeters > 0)
                    throw InvalidRoute();
            }
            catch (ArgumentException)
            {
                throw InvalidRoute();
            }
            // Missing ya invalid maneuver steps wali route install nahi karni
            if (!VisualGuidanceCalculator.IsValid(route))
                throw InvalidRoute();
            return route;
        }

        private static RouteOptionDto? ReadRoute(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                var route = JsonSerializer.Deserialize<RouteOptionDto>(
                    json, JsonOptions);
                if (route == null || route.Geometry == null ||
                    !double.IsFinite(route.DistanceMeters) || route.DistanceMeters < 0 ||
                    route.DistanceMeters >= 100000000)
                    return null;
                double length = NavigationProgressCalculator.GetLength(
                    route.Geometry.Coordinates);
                if (length <= 0 && route.DistanceMeters > 0) return null;
                // Lecture 49 ki step-free cached route ab regenerate hogi
                if (!VisualGuidanceCalculator.IsValid(route))
                    return null;
                return route;
            }
            catch (JsonException) { return null; }
            catch (ArgumentException) { return null; }
        }

        // Geometry length ko OSRM road-distance units mein scale karna
        private static double GetRouteProgress(
            RouteOptionDto route, double along, double length)
        {
            if (length <= 0) return 0;
            return route.DistanceMeters * Math.Clamp(along / length, 0, 1);
        }

        private static void SetProgress(
            RideLiveStatus driver, RouteOptionDto route,
            NavigationProjection projection)
        {
            double meters = GetRouteProgress(route,
                projection.AlongMeters, projection.GeometryLengthMeters);
            driver.RouteProgressKm = Math.Round((decimal)(meters / 1000), 3);
        }

        // ==========================================
        // 8. SNAPSHOT, AUTHORIZATION AND GPS HELPERS
        // ==========================================
        private bool MatchesSnapshot(
            RideShare ride, RideLiveStatus? driver,
            RideNavigationState? state, RouteSnapshot snapshot, DateTime now)
        {
            return state != null &&
                state.StateVersion.SequenceEqual(snapshot.StateVersion) &&
                ride.RowVersion.SequenceEqual(snapshot.RideVersion) &&
                HasFreshGps(driver, now) &&
                driver!.LocationCapturedAt == snapshot.CapturedAt &&
                driver.LocationReceivedAt == snapshot.ReceivedAt;
        }

        private static bool SameRideVersion(
            RideNavigationState state, RideShare ride)
        {
            return state.RideVersion != null &&
                state.RideVersion.SequenceEqual(ride.RowVersion);
        }

        private Task<RideLiveStatus?> ReadDriverAsync(RideShare ride, bool track)
        {
            var query = _db.Set<RideLiveStatus>().Where(s =>
                s.RideShareId == ride.RideShareId &&
                s.UserId == ride.DriverUserId &&
                s.BookingId == null && s.ParticipantRole == "Driver");
            return track ? query.SingleOrDefaultAsync()
                : query.AsNoTracking().SingleOrDefaultAsync();
        }

        private bool HasFreshGps(RideLiveStatus? driver, DateTime now)
        {
            return driver != null && driver.LocationSharingEnabled == true &&
                !driver.TrackingEndedAt.HasValue &&
                driver.Latitude.HasValue && driver.Longitude.HasValue &&
                driver.Latitude.Value >= -90 && driver.Latitude.Value <= 90 &&
                driver.Longitude.Value >= -180 && driver.Longitude.Value <= 180 &&
                driver.LocationAccuracyMeters.HasValue &&
                driver.LocationAccuracyMeters.Value > 0 &&
                driver.LocationAccuracyMeters.Value <= _tracking.NavigationAccuracyMeters &&
                driver.LocationCapturedAt.HasValue && driver.LocationReceivedAt.HasValue &&
                driver.LocationCapturedAt.Value >= now.AddSeconds(-_tracking.StaleLocationSeconds) &&
                driver.LocationReceivedAt.Value >= now.AddSeconds(-_tracking.StaleLocationSeconds) &&
                driver.LocationCapturedAt.Value <= now.AddSeconds(_tracking.MaximumFutureSeconds) &&
                driver.LocationReceivedAt.Value <= now;
        }

        private static CoordinateDto ReadCoordinate(decimal? lat, decimal? lon)
        {
            if (!lat.HasValue || !lon.HasValue || lat.Value < -90 ||
                lat.Value > 90 || lon.Value < -180 || lon.Value > 180)
                throw new RideOperationException(409, "Invalid journey coordinates.");
            return new CoordinateDto
            {
                Latitude = (double)lat.Value, Longitude = (double)lon.Value
            };
        }

        private Task<RideShare?> ReadLockedRideAsync(int rideId)
        {
            // Booking, lifecycle aur GPS ki same locking policy
            return _db.Set<RideShare>().FromSqlInterpolated($@"
                SELECT * FROM dbo.RideShare WITH (UPDLOCK, HOLDLOCK)
                WHERE RideShareId = {rideId}")
                .AsNoTracking().SingleOrDefaultAsync();
        }

        private async Task<RideShare> LockRideAsync(int rideId, int userId)
        {
            var ride = await ReadLockedRideAsync(rideId);
            // Navigation mein doosre riders ke private stops hain
            if (ride == null || ride.DriverUserId != userId)
                throw new RideOperationException(404, "Ride not found.");
            if (ride.RideStatus != "InProgress")
                throw new RideOperationException(409, "Ride is not in progress.");
            return ride;
        }

        private void DetachInputs(RideNavigationState? state, RideLiveStatus? driver)
        {
            // Transaction ke baad stale tracked values reuse nahi karni
            if (state != null) _db.Entry(state).State = EntityState.Detached;
            if (driver != null) _db.Entry(driver).State = EntityState.Detached;
        }

        private static RideOperationException InvalidRoute()
        {
            return new RideOperationException(502, "Invalid remaining route from OSRM.");
        }

        private static DateTimeOffset? AsUtc(DateTime? time)
        {
            return time.HasValue ? new DateTimeOffset(
                DateTime.SpecifyKind(time.Value, DateTimeKind.Utc)) : null;
        }
    }
}
