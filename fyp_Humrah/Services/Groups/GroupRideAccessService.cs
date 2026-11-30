using System.Text.Json;
using HumRah.Routing;
using fyp_Humrah.Data;
using fyp_Humrah.DTOs.Matching;
using fyp_Humrah.Models;
using fyp_Humrah.Services.RideManagement.DriverRide;
using fyp_Humrah.Services.Matching.MatchingFilters;
using fyp_Humrah.Services.Matching.RouteMatching;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Services.Groups;

public class GroupRideAccessService
{
    private readonly customDbContext _db;
    public GroupRideAccessService(customDbContext db) { _db = db; }

    public sealed record MatchSnapshot(
        byte[] RideVersion, RiderTripPlan Plan, RideMatchDto Match);

    // OSRM group lock se pehle call karna; unauthorized pair route calculate nahi karega.
    public async Task<MatchSnapshot?> PrepareMatchAsync(
        int rideId, int tripPlanId, int actorId, int? requiredRiderId,
        IRouteMatchingService matching, CancellationToken ct)
    {
        var ride = await _db.Set<RideShare>().AsNoTracking()
            .SingleOrDefaultAsync(r => r.RideShareId == rideId, ct);
        var plan = await _db.Set<RiderTripPlan>().AsNoTracking()
            .SingleOrDefaultAsync(p => p.TripPlanId == tripPlanId, ct);
        if (ride == null || plan?.UserId is not int riderId ||
            (actorId != riderId && actorId != ride.DriverUserId) ||
            (requiredRiderId.HasValue && requiredRiderId.Value != riderId) ||
            ride.RowVersion == null)
            return null;

        var match = await matching.EvaluateAsync(ride, plan, ct);
        return match == null ? null : new MatchSnapshot(ride.RowVersion.ToArray(), plan, match);
    }

    public async Task<RideMatchDto?> RecheckMatchAsync(MatchSnapshot? snapshot,
        RideShare ride, RiderTripPlan plan, IMatchingFilterService filters)
    {
        // Ride rowversion aur plan ke persisted fields routing inputs ko protect karte hain.
        if (snapshot == null || !ride.RowVersion.SequenceEqual(snapshot.RideVersion) ||
            _db.Entry(plan).Properties.Any(p => p.Metadata.PropertyInfo != null &&
                !Equals(p.CurrentValue, p.Metadata.PropertyInfo.GetValue(snapshot.Plan))))
            return null;
        var agreement = await filters.GetCompatibleAgreementAsync(ride, plan);
        return agreement != null && agreement.Count == snapshot.Match.PreferenceAgreement.Count &&
            agreement.All(pair => snapshot.Match.PreferenceAgreement.TryGetValue(
                pair.Key, out bool value) && value == pair.Value)
            ? snapshot.Match : null;
    }

    // Public match ke route answers pehle le lo. Transaction mein database checks fresh chalti hain.
    public async Task<Dictionary<string, Task<RouteResponseDto>>> PreparePublicRoutesAsync(
        int rideId, int planId, int actorId, IRouteMatchingService matching,
        IRoutingService routing, CancellationToken ct)
    {
        var answers = new Dictionary<string, Task<RouteResponseDto>>();
        var ride = await _db.Set<RideShare>().AsNoTracking().SingleOrDefaultAsync(r => r.RideShareId == rideId, ct);
        var plan = await _db.Set<RiderTripPlan>().AsNoTracking().SingleOrDefaultAsync(p => p.TripPlanId == planId, ct);
        if (ride == null || plan?.UserId == null || (actorId != plan.UserId && actorId != ride.DriverUserId))
            return answers;

        try
        {
            await matching.EvaluateWithRoutesAsync(ride, plan, (request, token) =>
            {
                var answer = routing.GetRoutesAsync(request, token);
                answers[JsonSerializer.Serialize(request)] = answer;
                return answer;
            }, ct);
        }
        catch (RoutingException)
        {
            // Fresh authorization aur seat checks ke baad hi routing error caller ko mile ga.
        }
        return answers;
    }

    public Task<RideMatchDto?> RecheckPublicMatchAsync(Dictionary<string, Task<RouteResponseDto>> answers,
        RideShare ride, RiderTripPlan plan, IRouteMatchingService matching, CancellationToken ct) =>
        matching.EvaluateWithRoutesAsync(ride, plan, (request, _) =>
        {
            // Stops ya coordinates badlein toh purana route use nahin karna.
            if (!answers.TryGetValue(JsonSerializer.Serialize(request), out var answer))
                throw new RideOperationException(409, "Route inputs changed or no route is available. Refresh and try again.");
            return answer;
        }, ct);

    // GroupFirst: 30 minute priority, publish time se calculate hogi.
    // SQL query mein filter Take() se PEHLE apply karna zaroori hai.
    public IQueryable<RideShare> VisibleRides(
        IQueryable<RideShare> rides, int riderId, DateTime now)
    {
        DateTime releaseCutoff = now.AddMinutes(-30);
        return rides.Where(r => r.RideStatus == "Scheduled" &&
            r.DepartureTime > now &&
            (r.Visibility == "Public" ||
             ((r.Visibility == "GroupOnly" || r.Visibility == "GroupFirst") &&
              r.GroupId.HasValue && r.DriverUserId.HasValue &&
              _db.Set<RideGroup>().Any(g => g.GroupId == r.GroupId &&
                  g.IsActive == true) &&
              _db.Set<GroupMember>().Any(m => m.GroupId == r.GroupId &&
                  m.UserId == r.DriverUserId && m.MembershipStatus == "Active") &&
              (_db.Set<GroupMember>().Any(m => m.GroupId == r.GroupId &&
                  m.UserId == riderId && m.MembershipStatus == "Active") ||
               (r.Visibility == "GroupFirst" && r.CreatedAt.HasValue &&
                r.CreatedAt <= releaseCutoff)))));
    }

    // Direct ride ID se access bypass na ho.
    public async Task RequireVisibleAsync(int rideId, int riderId,
        DateTime now, CancellationToken ct = default)
    {
        if (!await IsVisibleAsync(rideId, riderId, now, ct))
            throw new RideOperationException(404, "Ride not available.");
    }

    public Task<bool> IsVisibleAsync(int rideId, int riderId,
        DateTime now, CancellationToken ct = default) =>
        VisibleRides(_db.Set<RideShare>(), riderId, now)
            .AnyAsync(r => r.RideShareId == rideId, ct);

    public IQueryable<RiderTripPlan> VisibleRiderPlans(
        IQueryable<RiderTripPlan> plans, RideShare ride, DateTime now)
    {
        if (ride.Visibility == "Public") return plans;
        int? groupId = ride.GroupId;
        int? driverId = ride.DriverUserId;
        bool release = ride.Visibility == "GroupFirst" &&
            ride.CreatedAt.HasValue && ride.CreatedAt.Value <= now.AddMinutes(-30);
        // Driver ka ID sirf offer eligibility ke liye; audience plan ke UserId se.
        return plans.Where(p => groupId.HasValue && driverId.HasValue &&
            (ride.Visibility == "GroupOnly" || ride.Visibility == "GroupFirst") &&
            _db.Set<RideGroup>().Any(g => g.GroupId == groupId && g.IsActive == true) &&
            _db.Set<GroupMember>().Any(m => m.GroupId == groupId &&
                m.UserId == driverId && m.MembershipStatus == "Active") &&
            (release || _db.Set<GroupMember>().Any(m => m.GroupId == groupId &&
                m.UserId == p.UserId && m.MembershipStatus == "Active")));
    }

    // Group lock hamesha RideShare lock se pehle lena hai.
    // Existing transaction ke andar call karna; nayi transaction nahi.
    public async Task LockGroupForRideAsync(int groupId)
    {
        await LockGroupRowAsync(groupId, requireActive: true);
    }

    // Accepted retries ko inactive group ke bawajood existing booking milni chahiye.
    public async Task LockGroupRowAsync(int groupId, bool requireActive)
    {
        if (_db.Database.CurrentTransaction == null)
            throw new InvalidOperationException("Transaction required.");
        var group = await _db.Set<RideGroup>().FromSqlInterpolated($@"
            SELECT * FROM dbo.RideGroup WITH (UPDLOCK,HOLDLOCK)
            WHERE GroupId = {groupId}").SingleOrDefaultAsync();
        if (group == null || (requireActive && group.IsActive != true))
            throw new RideOperationException(404, "Group not available.");
    }

    // Driver ko group select karne ki permission validate karni hai.
    public async Task ValidatePublishAsync(int driverId, int? groupId,
        int? scheduleId, string visibility, string rideMode,
        DateTime departureUtc)
    {
        if (visibility != "Public" && visibility != "GroupOnly" &&
            visibility != "GroupFirst")
            throw new RideOperationException(400, "Invalid visibility.");
        if (!groupId.HasValue)
        {
            if (visibility != "Public" || scheduleId.HasValue)
                throw new RideOperationException(400, "Group required.");
            return;
        }
        await LockGroupForRideAsync(groupId.Value);
        if (!await _db.Set<GroupMember>().AnyAsync(m =>
            m.GroupId == groupId && m.UserId == driverId &&
            m.MembershipStatus == "Active"))
            throw new RideOperationException(404, "Group not available.");
        if (!scheduleId.HasValue) return;
        if (rideMode != "Scheduled")
            throw new RideOperationException(400, "Schedule requires scheduled ride.");
        var s = await _db.Set<GroupSchedule>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.GroupScheduleId == scheduleId &&
                x.GroupId == groupId && x.IsActive == true);
        if (s == null || !await _db.Set<GroupRoute>().AnyAsync(r =>
            r.GroupId == groupId && r.GroupRouteId == s.GroupRouteId &&
            r.IsActive == true))
            throw new RideOperationException(404, "Schedule not available.");

        // UTC departure ko Pakistan local date aur clock mein convert.
        DateTime local = departureUtc.AddHours(5);
        DateOnly day = DateOnly.FromDateTime(local);
        TimeOnly clock = TimeOnly.FromDateTime(local);
        int weekday = ((int)local.DayOfWeek + 6) % 7;
        int bit = 1 << weekday;
        if (!s.DaysOfWeekMask.HasValue || (s.DaysOfWeekMask.Value & bit) == 0 ||
            !s.EffectiveFrom.HasValue || day < s.EffectiveFrom.Value ||
            (s.EffectiveUntil.HasValue && day > s.EffectiveUntil.Value) ||
            !s.WindowStartTime.HasValue || !s.WindowEndTime.HasValue ||
            clock < s.WindowStartTime.Value || clock > s.WindowEndTime.Value)
            throw new RideOperationException(409, "Departure outside schedule.");
    }
}
