using fyp_Humrah.BusinessLogic.Matching;
using fyp_Humrah.Data;
using fyp_Humrah.DTOs.Matching;
using fyp_Humrah.Models;
using fyp_Humrah.Services.CostSharing.CostEstimation;
using fyp_Humrah.Services.Matching.MatchingFilters;
using fyp_Humrah.Services.Groups;
using HumRah.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace fyp_Humrah.Services.Matching.RouteMatching
{
    public class RouteMatchingService : IRouteMatchingService
    {
        private readonly ICostEstimationService _costEstimation;
        private readonly customDbContext _db;
        private readonly ILogger<RouteMatchingService>? _diagnostics;

        private readonly IRoutingService _routing;

        private readonly IMatchingFilterService _filters;
        private readonly GroupRideAccessService _groupAccess;

        private readonly MatchingOptions _options;

        public RouteMatchingService(
            customDbContext db,
            IRoutingService routing,
            IMatchingFilterService filters,
            IOptions<MatchingOptions> options,
            ICostEstimationService costEstimation,
            GroupRideAccessService groupAccess,
            IHostEnvironment? environment = null,
            ILogger<RouteMatchingService>? logger = null)
        {
            _db = db;
            _diagnostics = environment?.IsDevelopment() == true ? logger : null;

            _routing = routing;

            _filters = filters;

            _options = options.Value;

            _costEstimation = costEstimation;
            _groupAccess = groupAccess;
        }


        // Internal stop ki information
        private class PlannedPoint
        {
            public CoordinateDto Location { get; set; }
                = new CoordinateDto();

            // Original driver route par position
            public double PositionMeters { get; set; }

            public string Type { get; set; } = "";

            public DateTime? WindowStart { get; set; }

            public DateTime? WindowEnd { get; set; }
        }


        // ==========================================
        // 1. EVALUATE COMPLETE RIDE MATCH
        // ==========================================

        public Task<RideMatchDto?> EvaluateAsync(RideShare ride, RiderTripPlan plan,
            CancellationToken cancellationToken = default) =>
            EvaluateWithRoutesAsync(ride, plan, _routing.GetRoutesAsync, cancellationToken);

        public async Task<RideMatchDto?> EvaluateWithRoutesAsync(RideShare ride, RiderTripPlan plan,
            Func<RouteRequestDto, CancellationToken, Task<RouteResponseDto>> route,
            CancellationToken cancellationToken)
        {
            // Driver, rider aur existing passengers
            // ki preference compatibility check karna
            var agreement =
                await _filters.GetCompatibleAgreementAsync(
                    ride,
                    plan
                );

            if (agreement == null)
            {
                LogRejection(ride, plan, "incompatible ride, plan or preferences");
                return null;
            }

            // Required timing information validate karna
            if (!ride.DepartureTime.HasValue ||
                !plan.DepartureWindowStart.HasValue ||
                !plan.DepartureWindowEnd.HasValue ||
                plan.DepartureWindowEnd.Value <=
                    plan.DepartureWindowStart.Value ||
                !ride.RouteDistanceKm.HasValue ||
                ride.RouteDistanceKm.Value <= 0 ||
                !ride.DetourToleranceKm.HasValue ||
                ride.DetourToleranceKm.Value < 0 ||
                ride.DepartureTime.Value >
                    plan.DepartureWindowEnd.Value)
            {
                LogRejection(ride, plan, "invalid timing or route inputs");
                return null;
            }

            // Driver ki original locations
            var driverOrigin = ReadCoordinate(
                ride.OriginLatitude,
                ride.OriginLongitude
            );

            var driverDestination = ReadCoordinate(
                ride.DestinationLatitude,
                ride.DestinationLongitude
            );

            // Rider ki requested locations
            var riderPickup = ReadCoordinate(
                plan.OriginLatitude,
                plan.OriginLongitude
            );

            var riderDropOff = ReadCoordinate(
                plan.DestinationLatitude,
                plan.DestinationLongitude
            );

            if (driverOrigin == null ||
                driverDestination == null ||
                riderPickup == null ||
                riderDropOff == null)
            {
                LogRejection(ride, plan, "invalid endpoints");
                return null;
            }

            // Saved driver route geometry read karna
            RouteGeometryDto? geometry;

            try
            {
                geometry =
                    JsonSerializer.Deserialize<
                        RouteGeometryDto>(
                            ride.RouteGeometryJson ?? "",
                            new JsonSerializerOptions(
                                JsonSerializerDefaults.Web
                            )
                        );
            }
            catch (JsonException)
            {
                LogRejection(ride, plan, "invalid stored geometry JSON");
                return null;
            }

            if (geometry == null ||
                geometry.Type != "LineString")
            {
                LogRejection(ride, plan, "stored geometry is not a LineString");
                return null;
            }

            RoutePath? driverPath =
                RoutePath.Create(
                    geometry.Coordinates
                );

            if (driverPath == null)
            {
                LogRejection(ride, plan, "invalid driver path");
                return null;
            }

            // Pickup aur dropoff driver route par project karna
            var projection =
                PointToRouteCalculator.FindOrderedMatch(
                    riderPickup,
                    riderDropOff,
                    geometry.Coordinates,
                    _options.GetEffectiveRiderFlexibilityMeters(plan.RiderLocationFlexibilityMeters)
                );

            if (projection == null)
            {
                _diagnostics?.LogDebug("Ordered projection failed at a {FlexibilityMeters} m limit",
                    _options.GetEffectiveRiderFlexibilityMeters(plan.RiderLocationFlexibilityMeters));
                LogRejection(ride, plan, "ordered endpoint projection failed");
                return null;
            }

            // Driver route ka shared portion extract karna
            RoutePath? sharedPath =
                driverPath.Slice(
                    projection.Pickup
                        .DistanceAlongRouteMeters,

                    Math.Min(
                        projection.DropOff
                            .DistanceAlongRouteMeters,
                        driverPath.LengthMeters
                    )
                );

            if (sharedPath == null)
            {
                LogRejection(ride, plan, "empty shared path");
                return null;
            }

            try
            {
                // Rider ki independent reference route
                var referenceResponse =
                    await route(
                        new RouteRequestDto
                        {
                            Pickup = riderPickup,

                            Destination = riderDropOff,

                            IncludeAlternatives = false
                        },
                        cancellationToken
                    );

                var referenceRoute =
                    referenceResponse.Routes[0];

                if (referenceResponse.Waypoints.Any(w =>
                    w.SnapDistanceMeters >
                        _options.MaximumSnapDistanceMeters))
                {
                    LogRejection(ride, plan, "rider reference snapping exceeded");
                    return null;
                }

                RoutePath? riderPath =
                    RoutePath.Create(
                        referenceRoute.Geometry.Coordinates
                    );

                if (riderPath == null)
                {
                    LogRejection(ride, plan, "invalid rider path");
                    return null;
                }

                // Route overlap percentage calculate karna
                double overlap =
                    riderPath.CoveragePercent(
                        sharedPath,
                        _options.OverlapCorridorMeters
                    );

                if (overlap <
                    _options.MinimumOverlapPercent)
                {
                    _diagnostics?.LogDebug("Route overlap {Overlap}% is below {MinimumOverlap}%",
                        overlap, _options.MinimumOverlapPercent);
                    LogRejection(ride, plan, "minimum route overlap not met");
                    return null;
                }

                // Original route aur proposed route ka
                // distance calculate karne ke liye
                double originalKm =
                    (double)ride.RouteDistanceKm.Value;

                // Original stops aur existing booked
                // passengers ki locations load karna
                var points =
                    await BuildExistingPointsAsync(
                        ride,
                        driverPath,
                        originalKm,
                        cancellationToken
                    );

                if (points == null)
                {
                    LogRejection(ride, plan, "existing waypoints invalid");
                    return null;
                }

                // New rider ka pickup insert karna
                points.Add(new PlannedPoint
                {
                    Location = riderPickup,

                    PositionMeters =
                        projection.Pickup
                            .DistanceAlongRouteMeters,

                    Type = "NewPickup",

                    WindowStart =
                        plan.DepartureWindowStart,

                    WindowEnd =
                        plan.DepartureWindowEnd
                });

                // New rider ka dropoff insert karna
                points.Add(new PlannedPoint
                {
                    Location = riderDropOff,

                    PositionMeters =
                        projection.DropOff
                            .DistanceAlongRouteMeters,

                    Type = "NewDropoff"
                });

                // Driver ki route preserve karne ke liye
                // intermediate route anchors
                AddRouteAnchors(
                    points,
                    driverPath
                );

                // Tamam stops ko route order mein arrange karna
                points = points
                    .OrderBy(p => p.PositionMeters)
                    .ToList();

                if (points.Count > RouteRequestDto.MaximumMatchingWaypoints)
                {
                    LogRejection(ride, plan, "too many waypoints");
                    return null;
                }

                // Proposed complete route request banana
                RouteRequestDto proposedRequest =
                    new RouteRequestDto
                    {
                        IsMatchingRoute = true,

                        Pickup = driverOrigin,

                        Destination = driverDestination,

                        IncludeAlternatives = false,

                        Stopovers = points
                            .Select(p =>
                                (CoordinateDto?)p.Location)
                            .ToList()
                    };

                // Actual road network par proposed route
                var proposedResponse =
                    await route(
                        proposedRequest,
                        cancellationToken
                    );

                var proposedRoute =
                    proposedResponse.Routes[0];

                // Road se bohat door snapping reject karna
                if (proposedResponse.Waypoints.Any(w =>
                    w.SnapDistanceMeters >
                        _options.MaximumSnapDistanceMeters))
                {
                    LogRejection(ride, plan, "proposed route snapping exceeded");
                    return null;
                }

                RoutePath? proposedPath =
                    RoutePath.Create(
                        proposedRoute.Geometry.Coordinates
                    );

                if (proposedPath == null)
                {
                    LogRejection(ride, plan, "invalid proposed path");
                    return null;
                }

                // Original driver route kitni preserve hui
                double retention =
                    driverPath.CoveragePercent(
                        proposedPath,
                        _options.OverlapCorridorMeters
                    );

                if (retention <
                    _options.MinimumDriverRetentionPercent)
                {
                    _diagnostics?.LogDebug("Driver route retention {Retention}% is below {MinimumRetention}%",
                        retention, _options.MinimumDriverRetentionPercent);
                    LogRejection(ride, plan, "minimum driver retention not met");
                    return null;
                }

                double proposedKm =
                    proposedRoute.DistanceMeters / 1000;

                // Agar rerouting ne original route ka
                // significant shortcut bana diya ho
                double shorteningTolerance =
                    Math.Max(
                        0.1,
                        originalKm * 0.05
                    );

                if (proposedKm <
                    originalKm - shorteningTolerance)
                {
                    LogRejection(ride, plan, "proposed route shortened original");
                    return null;
                }

                // Total extra driving distance
                double totalDetourKm =
                    Math.Max(
                        0,
                        proposedKm - originalKm
                    );

                // Purani rides ki saved tolerance barqarar hai, lekin naye match par configured cap bhi lagti hai.
                double tolerance = (double)Math.Min(ride.DetourToleranceKm.Value, _options.MaximumDriverDetourKm);
                if (totalDetourKm > tolerance)
                {
                    _diagnostics?.LogDebug("Driver detour {DetourKm} km exceeds {LimitKm} km", totalDetourKm, tolerance);
                    LogRejection(ride, plan, "driver detour limit exceeded");
                    return null;
                }
                // Complete geographical match banana
                var match = BuildMatchResult(
                    ride,
                    plan,
                    projection,
                    driverPath,
                    points,
                    referenceRoute,
                    proposedRoute,
                    agreement,
                    overlap,
                    retention,
                    totalDetourKm
                );

                if (match == null)
                {
                    LogRejection(ride, plan, "pickup window or ride segment invalid");
                    return null;
                }

                // Compatible match ka fare calculate karna
                match.Fare = await _costEstimation.QuoteAsync(
                    ride,
                    plan,
                    match,
                    cancellationToken
                );

                // Valid fare ke baghair ride recommend nahi karni
                if (match.Fare == null)
                {
                    LogRejection(ride, plan, "fare could not be quoted");
                    return null;
                }

                // OSRM ke baad current group audience dobara check karna.
                if (ride.GroupId.HasValue &&
                    (!plan.UserId.HasValue || !await _groupAccess.IsVisibleAsync(
                        ride.RideShareId, plan.UserId.Value, DateTime.UtcNow,
                        cancellationToken)))
                {
                    LogRejection(ride, plan, "visibility changed");
                    return null;
                }

                return match;
            }
            catch (RoutingException ex)
                when (ex.Code == "NoRoute")
            {
                // Road network par route nahi mila
                LogRejection(ride, plan, "OSRM reported no route");
                return null;
            }
        }


        // ==========================================
        // 2. LOAD EXISTING DRIVER AND PASSENGER STOPS
        // ==========================================

        private async Task<List<PlannedPoint>?> BuildExistingPointsAsync(RideShare ride, RoutePath driverPath, double originalKm, CancellationToken cancellationToken)
        {
            List<PlannedPoint> points = new List<PlannedPoint>();

            // Original driver stops retrieve karna
            var driverStops = await _db.Set<Stopover>()
                .AsNoTracking()
                .Where(s =>
                    s.RideShareId == ride.RideShareId &&
                    s.StopType == "DriverStop" &&
                    s.BookingId == null
                )
                .OrderBy(s => s.StopOrder)
                .ToListAsync(cancellationToken);

            double previousPosition = -1;

            foreach (var stop in driverStops)
            {
                var location = ReadCoordinate(
                    stop.Latitude,
                    stop.Longitude
                );

                if (location == null ||
                    !stop.RouteKm.HasValue)
                {
                    LogRejection(ride, null, "invalid saved stop");
                    return null;
                }

                double position =
                    ToGeometryPosition(
                        (double)stop.RouteKm.Value,
                        originalKm,
                        driverPath.LengthMeters
                    );

                if (position < 0 ||
                    position < previousPosition)
                {
                    LogRejection(ride, null, "invalid saved stop order");
                    return null;
                }

                previousPosition = position;

                points.Add(new PlannedPoint
                {
                    Location = location,

                    PositionMeters = position,

                    Type = "DriverStop"
                });
            }

            // Already reserved bookings retrieve karna
            var bookingIds = await _db.Set<RideSeat>()
                .AsNoTracking()
                .Where(s =>
                    s.RideShareId == ride.RideShareId &&
                    s.BookingId.HasValue
                )
                .Select(s => s.BookingId!.Value)
                .Distinct()
                .ToListAsync(cancellationToken);

            foreach (int bookingId in bookingIds)
            {
                var booking =
                    await _db.Set<RideBooking>()
                        .AsNoTracking()
                        .FirstOrDefaultAsync(b =>
                            b.BookingId == bookingId &&
                            b.RideShareId == ride.RideShareId,
                            cancellationToken
                        );

                if (booking == null)
                {
                    LogRejection(ride, null, "missing active booking");
                    return null;
                }

                var request =
                    await _db.Set<RideRequest>()
                        .AsNoTracking()
                        .FirstOrDefaultAsync(r =>
                            r.RequestId == booking.RequestId &&
                            r.RideShareId == ride.RideShareId &&
                            r.RiderUserId == booking.RiderUserId,
                            cancellationToken
                        );

                if (request == null ||
                    request.PickupRouteKm == null ||
                    request.DropoffRouteKm == null)
                {
                    LogRejection(ride, null, "missing confirmed request coordinates");
                    return null;
                }

                // Original rider trip plan
                var passengerPlan =
                    await _db.Set<RiderTripPlan>()
                        .AsNoTracking()
                        .FirstOrDefaultAsync(p =>
                            p.TripPlanId == request.TripPlanId &&
                            p.UserId == booking.RiderUserId,
                            cancellationToken
                        );

                if (passengerPlan == null ||
                    !passengerPlan.DepartureWindowStart.HasValue ||
                    !passengerPlan.DepartureWindowEnd.HasValue)
                {
                    LogRejection(ride, null, "invalid booked pickup window");
                    return null;
                }

                var pickup = ReadCoordinate(
                    request.PickupLatitude,
                    request.PickupLongitude
                );

                var dropOff = ReadCoordinate(
                    request.DropoffLatitude,
                    request.DropoffLongitude
                );

                if (pickup == null ||
                    dropOff == null)
                {
                    LogRejection(ride, null, "invalid booked endpoints");
                    return null;
                }

                // Original driver route par passenger positions
                double pickupPosition =
                    ToGeometryPosition(
                        Convert.ToDouble(
                            request.PickupRouteKm
                        ),
                        originalKm,
                        driverPath.LengthMeters
                    );

                double dropOffPosition =
                    ToGeometryPosition(
                        Convert.ToDouble(
                            request.DropoffRouteKm
                        ),
                        originalKm,
                        driverPath.LengthMeters
                    );

                if (pickupPosition < 0 ||
                    dropOffPosition <= pickupPosition)
                {
                    LogRejection(ride, null, "invalid booked pickup/drop-off order");
                    return null;
                }
                // Confirmed pickup time ko protect karna
                if (!booking.ScheduledPickupAt.HasValue)
                {
                    LogRejection(ride, null, "scheduled pickup missing");
                    return null;
                }

                // Existing passenger ko maximum 5 minutes ka
                // estimated pickup difference allow karna
                DateTime protectedStart =
                    booking.ScheduledPickupAt.Value.AddMinutes(-5);

                DateTime protectedEnd =
                    booking.ScheduledPickupAt.Value.AddMinutes(5);

                // Original departure window bhi respect karna
                if (passengerPlan.DepartureWindowStart.Value >
                    protectedStart)
                {
                    protectedStart =
                        passengerPlan.DepartureWindowStart.Value;
                }

                if (passengerPlan.DepartureWindowEnd.Value <
                    protectedEnd)
                {
                    protectedEnd =
                        passengerPlan.DepartureWindowEnd.Value;
                }

                if (protectedEnd < protectedStart)
                {
                    LogRejection(ride, null, "invalid protected pickup window");
                    return null;
                }
                // Existing passenger ka pickup preserve karna
                points.Add(new PlannedPoint
                {
                    Location = pickup,

                    PositionMeters = pickupPosition,

                    Type = "ExistingPickup",

                    WindowStart = protectedStart,

                    WindowEnd = protectedEnd
                });

                // Existing passenger ka dropoff preserve karna
                points.Add(new PlannedPoint
                {
                    Location = dropOff,

                    PositionMeters = dropOffPosition,

                    Type = "ExistingDropoff"
                });
            }

            return points;
        }


        // ==========================================
        // 3. ADD ORIGINAL ROUTE ANCHORS
        // ==========================================

        private static void AddRouteAnchors(
            List<PlannedPoint> points,
            RoutePath path)
        {
            // Approximately har 1.5 KM par anchor
            // Maximum 20 anchors
            int anchorCount = (int)Math.Clamp(
                Math.Ceiling(
                    path.LengthMeters / 1500
                ) - 1,
                0,
                20
            );

            double interval =
                path.LengthMeters /
                (anchorCount + 1);

            for (int i = 1;
                i <= anchorCount;
                i++)
            {
                double position = interval * i;

                points.Add(new PlannedPoint
                {
                    Location = path.PointAt(position),

                    PositionMeters = position,

                    Type = "Anchor"
                });
            }
        }


        // ==========================================
        // 4. BUILD FINAL MATCH RESPONSE
        // ==========================================

        private RideMatchDto? BuildMatchResult(
            RideShare ride,
            RiderTripPlan plan,
            OrderedRouteMatchDto projection,
            RoutePath driverPath,
            List<PlannedPoint> points,
            RouteOptionDto referenceRoute,
            RouteOptionDto proposedRoute,
            Dictionary<int, bool> agreement,
            double overlap,
            double retention,
            double totalDetourKm)
        {
            if (proposedRoute.Legs.Count !=
                points.Count + 1)
            {
                LogRejection(ride, plan, "proposed leg count mismatch");
                return null;
            }

            DateTimeOffset departure =
                AsUtc(
                    ride.DepartureTime!.Value
                );

            double cumulativeSeconds = 0;

            double cumulativeMeters = 0;

            DateTimeOffset? pickupTime = null;

            DateTimeOffset? dropOffTime = null;

            double pickupDistance = 0;

            double dropOffDistance = 0;

            // Har waypoint tak route legs ka distance
            // aur duration add karna
            for (int i = 0;
                i < points.Count;
                i++)
            {
                cumulativeSeconds +=
                    proposedRoute.Legs[i]
                        .DurationSeconds;

                cumulativeMeters +=
                    proposedRoute.Legs[i]
                        .DistanceMeters;

                DateTimeOffset arrival =
                    departure.AddSeconds(
                        cumulativeSeconds
                    );

                var point = points[i];

                // New aur existing passenger ka time
                // window respect karna
                if (point.WindowStart.HasValue &&
                    arrival < AsUtc(
                        point.WindowStart.Value))
                {
                    _diagnostics?.LogDebug("Pickup {ArrivalUtc} precedes earliest pickup {WindowStartUtc}",
                        arrival, point.WindowStart);
                    LogRejection(ride, plan, "pickup before requested window");
                    return null;
                }

                if (point.WindowEnd.HasValue &&
                    arrival > AsUtc(
                        point.WindowEnd.Value))
                {
                    _diagnostics?.LogDebug("Pickup {ArrivalUtc} exceeds latest pickup {WindowEndUtc}",
                        arrival, point.WindowEnd);
                    LogRejection(ride, plan, "pickup after requested window");
                    return null;
                }

                if (point.Type == "NewPickup")
                {
                    pickupTime = arrival;

                    pickupDistance =
                        cumulativeMeters;
                }

                if (point.Type == "NewDropoff")
                {
                    dropOffTime = arrival;

                    dropOffDistance =
                        cumulativeMeters;
                }
            }

            if (!pickupTime.HasValue ||
                !dropOffTime.HasValue ||
                dropOffTime.Value <= pickupTime.Value ||
                dropOffDistance <= pickupDistance)
            {
                LogRejection(ride, plan, "pickup and drop-off lack positive travel");
                return null;
            }

            // Rider ka actual proposed shared road distance
            double sharedKm =
                (dropOffDistance - pickupDistance)
                    / 1000;

            double originalKm =
                (double)ride.RouteDistanceKm!.Value;

            // Projected geometry distance ko original
            // road-distance position mein convert karna
            double pickupRouteKm =
                projection.Pickup
                    .DistanceAlongRouteMeters /
                driverPath.LengthMeters *
                originalKm;

            double dropOffRouteKm =
                projection.DropOff
                    .DistanceAlongRouteMeters /
                driverPath.LengthMeters *
                originalKm;

            // Final matching score calculate karna
            double score =
                MatchScoreCalculator.Calculate(
                    overlap,

                    projection.Pickup
                        .DistanceFromRouteMeters,

                    projection.DropOff
                        .DistanceFromRouteMeters,

                    _options.MaximumEndpointDistanceMeters,

                    pickupTime.Value,

                    AsUtc(
                        plan.DepartureWindowStart!.Value
                    ),

                    AsUtc(
                        plan.DepartureWindowEnd!.Value
                    ),

                    totalDetourKm,

                    (double)ride.DetourToleranceKm!.Value
                );

            return new RideMatchDto
            {
                RideShareId = ride.RideShareId,

                TripPlanId = plan.TripPlanId,

                DriverUserId = ride.DriverUserId!.Value,

                RiderUserId = plan.UserId!.Value,

                DriverOrigin = ride.Origin ?? "",

                DriverDestination = ride.Destination ?? "",

                RiderOrigin = plan.Origin ?? "",

                RiderDestination = plan.Destination ?? "",
                RideMode = ride.RideMode,
                Visibility = ride.Visibility ?? "",

                TripMode = plan.TripMode,

                DriverRouteDistanceKm =
                    originalKm,

                RiderReferenceDistanceKm =
                    Math.Round(
                        referenceRoute.DistanceMeters / 1000,
                        3
                    ),

                SharedDistanceKm =
                    Math.Round(sharedKm, 3),

                RouteOverlapPercent =
                    Math.Round(overlap, 2),

                DriverRouteRetentionPercent =
                    Math.Round(retention, 2),

                PickupDistanceFromRouteMeters =
                    Math.Round(
                        projection.Pickup
                            .DistanceFromRouteMeters,
                        2
                    ),

                DropOffDistanceFromRouteMeters =
                    Math.Round(
                        projection.DropOff
                            .DistanceFromRouteMeters,
                        2
                    ),

                PickupRouteKm =
                    Math.Round(pickupRouteKm, 3),

                DropOffRouteKm =
                    Math.Round(dropOffRouteKm, 3),

                ProposedRouteDistanceKm =
                    Math.Round(
                        proposedRoute.DistanceMeters / 1000,
                        3
                    ),

                TotalDetourKm =
                    Math.Round(totalDetourKm, 3),

                DriverDepartureTime = departure,

                EstimatedPickupAt =
                    pickupTime.Value,

                EstimatedDropOffAt =
                    dropOffTime.Value,

                MatchScore = score,

                PreferenceAgreement = agreement,

                RideRowVersion =
                    ride.RowVersion
            };
        }


        // ==========================================
        // 5. HELPER METHODS
        // ==========================================

        private static CoordinateDto? ReadCoordinate(
            decimal? latitude,
            decimal? longitude)
        {
            if (!latitude.HasValue ||
                !longitude.HasValue)
            {
                return null;
            }

            CoordinateDto point =
                new CoordinateDto
                {
                    Latitude = (double)latitude.Value,

                    Longitude = (double)longitude.Value
                };

            if (!DistanceCalculator
                .IsValidCoordinate(point))
            {
                return null;
            }

            return point;
        }


        // Stored road KM ko geometry position mein badalna
        private static double ToGeometryPosition(
            double routeKm,
            double originalKm,
            double geometryLengthMeters)
        {
            if (!double.IsFinite(routeKm) ||
                routeKm < 0 ||
                routeKm > originalKm + 0.001 ||
                originalKm <= 0)
            {
                return -1;
            }

            return Math.Clamp(
                routeKm / originalKm,
                0,
                1
            ) * geometryLengthMeters;
        }


        // SQL Server datetime2 ko UTC samajh kar read karna
        private static DateTimeOffset AsUtc(
            DateTime value)
        {
            return new DateTimeOffset(
                DateTime.SpecifyKind(
                    value,
                    DateTimeKind.Utc
                )
            );
        }
        // Sirf IDs aur rejection ki wajah log karo.
        private void LogRejection(RideShare ride, RiderTripPlan? plan, string reason)
        {
            _diagnostics?.LogDebug("Matching rejected ride {RideId}, trip plan {TripPlanId}: {Reason}",
                ride.RideShareId, plan?.TripPlanId, reason);
        }
    }
}
