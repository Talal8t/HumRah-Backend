using fyp_Humrah.Data;
using fyp_Humrah.Models;
using fyp_Humrah.DTOs.Matching;

using fyp_Humrah.Services.Matching.RouteMatching;
using fyp_Humrah.Services.Groups;
using fyp_Humrah.Services.RideManagement.DriverRide;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace fyp_Humrah.Services.Matching.RideMatching
{
    public class RideMatchingService
        : IRideMatchingService
    {
        private readonly customDbContext _db;
        private readonly ILogger<RideMatchingService>? _diagnostics;

        private readonly IRouteMatchingService _routeMatching;

        private readonly MatchingOptions _options;
        private readonly GroupRideAccessService _groupAccess;

        public RideMatchingService(
            customDbContext db,
            IRouteMatchingService routeMatching,
            IOptions<MatchingOptions> options,
            GroupRideAccessService groupAccess,
            IHostEnvironment? environment = null,
            ILogger<RideMatchingService>? logger = null)
        {
            _db = db;
            _diagnostics = environment?.IsDevelopment() == true ? logger : null;

            _routeMatching = routeMatching;

            _options = options.Value;
            _groupAccess = groupAccess;
        }


        // ==========================================
        // 1. RIDER SEARCHING FOR DRIVERS
        // ==========================================

        public async Task<RideMatchingResponseDto>
            FindRidesForRiderAsync(
                int userId,
                int tripPlanId,
                CancellationToken cancellationToken = default)
        {
            DateTime now = DateTime.UtcNow;

            // Logged-in rider ka plan retrieve karna
            var plan = await _db.Set<RiderTripPlan>()
                .AsNoTracking()
                .FirstOrDefaultAsync(p =>
                    p.TripPlanId == tripPlanId &&
                    p.UserId == userId,
                    cancellationToken
                );

            if (plan == null)
            {
                throw new RideOperationException(
                    404,
                    "Trip plan not found."
                );
            }

            // Active aur valid trip plan hona chahiye
            if (plan.PlanStatus != "Active" ||
                !plan.ExpiresAt.HasValue ||
                plan.ExpiresAt.Value <= now ||
                !plan.DepartureWindowStart.HasValue ||
                !plan.DepartureWindowEnd.HasValue ||
                plan.DepartureWindowEnd.Value <= now ||
                !plan.RequiredSeats.HasValue ||
                plan.RequiredSeats.Value <= 0)
            {
                throw new RideOperationException(
                    409,
                    "Trip plan is inactive or invalid."
                );
            }

            // Development mein recent rides ke SQL filters alag alag dikhana.
            if (_diagnostics?.IsEnabled(LogLevel.Debug) == true)
            {
                var rides = _db.Set<RideShare>().AsNoTracking();
                var visible = _groupAccess.VisibleRides(rides, userId, now);
                var checks = await rides.OrderByDescending(r => r.RideShareId).Take(30)
                    .Select(r => new
                    {
                        r.RideShareId,
                        r.RideStatus,
                        r.DepartureTime,
                        Visible = visible.Any(v => v.RideShareId == r.RideShareId),
                        OtherDriver = r.DriverUserId != null && r.DriverUserId != userId,
                        FutureDeparture = r.DepartureTime > now,
                        DepartureBeforePickupEnds = r.DepartureTime <= plan.DepartureWindowEnd,
                        RouteValid = r.RouteGeometryJson != null && r.RouteDistanceKm > 0,
                        FreeSeats = r.RideSeats.Count(s => s.BookingId == null),
                        LuggageFits = (r.LuggageCapacity ?? 0) >= (plan.LuggageBags ?? 0)
                    }).ToListAsync(cancellationToken);

                foreach (var check in checks)
                {
                    _diagnostics.LogDebug("SQL ride candidate for trip plan {TripPlanId} at {UtcNow}: {@Checks}, seats required {RequiredSeats}",
                        tripPlanId, now, check, plan.RequiredSeats);
                }
            }

            // SQL Server se basic candidates retrieve karna
            var candidates = await _groupAccess.VisibleRides(
                _db.Set<RideShare>().AsNoTracking(), userId, now)
                .Where(r =>
                    r.RideStatus == "Scheduled" &&

                    r.DriverUserId != null &&

                    r.DriverUserId != userId &&

                    r.DepartureTime > now &&

                    r.DepartureTime <=
                        plan.DepartureWindowEnd &&

                    r.RouteGeometryJson != null &&

                    r.RouteDistanceKm > 0 &&

                    r.RideSeats.Count(s =>
                        s.BookingId == null
                    ) >= plan.RequiredSeats.Value &&

                    (r.LuggageCapacity ?? 0) >=
                        (plan.LuggageBags ?? 0)
                )
                .OrderBy(r => r.DepartureTime)
                .ThenBy(r => r.RideShareId)
                .Take(_options.MaximumCandidates + 1)
                .ToListAsync(cancellationToken);

            RideMatchingResponseDto response =
                new RideMatchingResponseDto();

            response.CandidateLimitReached =
                candidates.Count >
                _options.MaximumCandidates;

            // Har candidate ki complete matching
            foreach (var ride in candidates.Take(
                _options.MaximumCandidates))
            {
                cancellationToken
                    .ThrowIfCancellationRequested();

                response.CandidatesConsidered++;

                var match =
                    await _routeMatching.EvaluateAsync(
                        ride,
                        plan,
                        cancellationToken
                    );

                if (match != null)
                {
                    response.Matches.Add(match);
                }
            }

            SortMatches(response);

            return response;
        }


        // ==========================================
        // 2. DRIVER SEARCHING FOR RIDERS
        // ==========================================

        public async Task<RideMatchingResponseDto>
            FindRidersForDriverAsync(
                int userId,
                int rideId,
                CancellationToken cancellationToken = default)
        {
            DateTime now = DateTime.UtcNow;

            // Driver ki apni published ride retrieve karna
            var ride = await _db.Set<RideShare>()
                .AsNoTracking()
                .FirstOrDefaultAsync(r =>
                    r.RideShareId == rideId &&
                    r.DriverUserId == userId,
                    cancellationToken
                );

            if (ride == null)
            {
                throw new RideOperationException(
                    404,
                    "Ride not found."
                );
            }

            if (ride.RideStatus != "Scheduled" ||
                !ride.DepartureTime.HasValue ||
                ride.DepartureTime.Value <= now)
            {
                throw new RideOperationException(
                    409,
                    "Ride is not available for matching."
                );
            }

            // Available seats calculate karna
            int availableSeats = await _db.Set<RideSeat>()
                .CountAsync(s =>
                    s.RideShareId == rideId &&
                    s.BookingId == null,
                    cancellationToken
                );

            if (availableSeats == 0)
            {
                return new RideMatchingResponseDto();
            }

            // Driver search ke SQL filters ka snapshot bhi sirf Development mein.
            if (_diagnostics?.IsEnabled(LogLevel.Debug) == true)
            {
                var plans = _db.Set<RiderTripPlan>().AsNoTracking();
                var visible = _groupAccess.VisibleRiderPlans(plans, ride, now);
                var checks = await plans.OrderByDescending(p => p.TripPlanId).Take(30)
                    .Select(p => new
                    {
                        p.TripPlanId,
                        p.PlanStatus,
                        p.ExpiresAt,
                        p.DepartureWindowEnd,
                        Visible = visible.Any(v => v.TripPlanId == p.TripPlanId),
                        OtherRider = p.UserId != null && p.UserId != userId,
                        FutureExpiry = p.ExpiresAt > now,
                        FuturePickup = p.DepartureWindowEnd > now,
                        DepartureBeforePickupEnds = p.DepartureWindowEnd >= ride.DepartureTime,
                        SeatsFit = p.RequiredSeats > 0 && p.RequiredSeats <= availableSeats,
                        LuggageFits = (p.LuggageBags ?? 0) <= (ride.LuggageCapacity ?? 0)
                    }).ToListAsync(cancellationToken);

                foreach (var check in checks)
                {
                    _diagnostics.LogDebug("SQL trip plan candidate for ride {RideId} at {UtcNow}: {@Checks}",
                        rideId, now, check);
                }
            }

            // Suitable rider plans retrieve karna
            var candidates = await _groupAccess.VisibleRiderPlans(
                _db.Set<RiderTripPlan>().AsNoTracking(), ride, now)
                .Where(p =>
                    p.UserId != null &&

                    p.UserId != userId &&

                    p.PlanStatus == "Active" &&

                    p.ExpiresAt > now &&

                    p.DepartureWindowEnd > now &&

                    p.DepartureWindowEnd >=
                        ride.DepartureTime &&

                    p.RequiredSeats > 0 &&

                    p.RequiredSeats <= availableSeats &&

                    (p.LuggageBags ?? 0) <=
                        (ride.LuggageCapacity ?? 0)
                )
                .OrderBy(p => p.DepartureWindowEnd)
                .ThenBy(p => p.TripPlanId)
                .Take(_options.MaximumCandidates + 1)
                .ToListAsync(cancellationToken);

            RideMatchingResponseDto response =
                new RideMatchingResponseDto();

            response.CandidateLimitReached =
                candidates.Count >
                _options.MaximumCandidates;

            foreach (var plan in candidates.Take(
                _options.MaximumCandidates))
            {
                cancellationToken
                    .ThrowIfCancellationRequested();

                response.CandidatesConsidered++;

                // Wohi matching logic jo rider search
                // ke liye use ki thi
                var match =
                    await _routeMatching.EvaluateAsync(
                        ride,
                        plan,
                        cancellationToken
                    );

                if (match != null)
                {
                    response.Matches.Add(match);
                }
            }

            SortMatches(response);

            return response;
        }


        // ==========================================
        // 3. SORT AND RANK MATCHES
        // ==========================================

        private void SortMatches(
            RideMatchingResponseDto response)
        {
            response.Matches = response.Matches

                // Highest score sab se pehle
                .OrderByDescending(m =>
                    m.MatchScore)

                // Same score par kam detour
                .ThenBy(m =>
                    m.TotalDetourKm)

                // Phir earlier pickup
                .ThenBy(m =>
                    m.EstimatedPickupAt)

                // Stable result ordering
                .ThenBy(m =>
                    m.RideShareId)

                .ThenBy(m =>
                    m.TripPlanId)

                .Take(
                    _options.MaximumResults
                )

                .ToList();
        }
    }
}
