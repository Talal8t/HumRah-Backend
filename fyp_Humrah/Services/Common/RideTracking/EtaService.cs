using fyp_Humrah.DTOs.Routing;
using fyp_Humrah.Services.Routing;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace fyp_Humrah.Services.Common.RideTracking;

public sealed record TrackingEtaDto(TrackingDto Tracking, string Confidence, string? UnavailableReason = null,
    double? NextStopDistanceMeters = null, double? NextStopSeconds = null, DateTimeOffset? PickupEta = null,
    DateTimeOffset? DropoffEta = null, double? RemainingJourneySeconds = null, DateTimeOffset? EstimatedAt = null);

public sealed class EtaService(RideTrackingService tracking, IRoutingService routing, IMemoryCache cache,
    IOptions<TrackingOptions> options)
{
    public async Task<TrackingResult<TrackingEtaDto>> GetAsync(int bookingId, int userId, CancellationToken token)
    {
        var snapshot = await tracking.SnapshotAsync(bookingId, true, userId, token);
        if (snapshot is null)
            return new(null, 404, "tracking_not_found");

        var current = snapshot.Tracking;
        if (current.Location is null || current.Location.IsStale || current.ProgressFraction is null)
            return new(new(current, "Unavailable", current.Location is null ? "no_location" :
                current.Location.IsStale ? "stale_location" : "off_route_or_invalid_geometry"), 200);

        var stops = snapshot.Stops;
        if (stops.Count > 8)
            return new(new(current, "Unavailable", "waypoint_limit"), 200);

        var now = DateTimeOffset.UtcNow;
        var cacheKey = ("tracking-eta", current.RideId,
            string.Join(',', stops.Select(stop => stop.StopoverId)));
        Lazy<Task<EtaEstimate>> estimate;
        // Ek cache entry share karo taake Driver aur Rider polls provider ko repeat na karein.
        lock (cache)
        {
            estimate = cache.GetOrCreate(cacheKey, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(options.Value.EtaCacheSeconds);
                return new Lazy<Task<EtaEstimate>>(() => CalculateAsync(snapshot, now));
            })!;
        }

        var result = await estimate.Value.WaitAsync(token);
        if (await tracking.SnapshotAsync(bookingId, true, userId, token) is null)
            return new(null, 404, "tracking_not_found");

        if (result.Route is not { } route || route.Legs.Count != stops.Count + 1)
            return new(new(current, "Unavailable", result.Error ?? "routing_unavailable"), 200);

        var arrivals = ArrivalTimes(route, stops.Count, result.EstimatedAt);
        DateTimeOffset? pickup = null;
        DateTimeOffset? dropoff = null;
        for (var index = 0; index < stops.Count; index++)
        {
            if (stops[index].BookingId != bookingId)
                continue;
            if (stops[index].StopType == "Pickup")
                pickup = arrivals[index];
            if (stops[index].StopType == "Dropoff")
                dropoff = arrivals[index];
        }

        return new(new(current, "RoadEstimate", NextStopDistanceMeters: route.Legs[0].DistanceMeters,
            NextStopSeconds: route.Legs[0].DurationSeconds, PickupEta: pickup, DropoffEta: dropoff,
            RemainingJourneySeconds: route.DurationSeconds, EstimatedAt: result.EstimatedAt), 200);
    }

    internal static DateTimeOffset[] ArrivalTimes(RouteCandidateDto route, int stops, DateTimeOffset now)
    {
        var arrivals = new DateTimeOffset[stops];
        for (var index = 0; index < stops; index++)
        {
            now = now.AddSeconds(route.Legs[index].DurationSeconds);
            arrivals[index] = now;
        }
        return arrivals;
    }

    private async Task<EtaEstimate> CalculateAsync(TrackingSnapshot snapshot, DateTimeOffset now)
    {
        var fix = snapshot.Tracking.Location!;
        var request = new RoutePreviewRequest(new((double)fix.Latitude, (double)fix.Longitude),
            new((double?)snapshot.Ride.DestinationLatitude, (double?)snapshot.Ride.DestinationLongitude),
            snapshot.Stops.Select(stop => new RoutePointDto((double?)stop.Latitude, (double?)stop.Longitude)).ToArray());
        var result = await routing.PreviewAsync(request, CancellationToken.None);
        var route = result.Preview?.Routes.FirstOrDefault();
        return new(route, now, result.Error switch
        {
            RoutePreviewError.NoRoute => "no_road_route",
            RoutePreviewError.Timeout => "routing_timeout",
            RoutePreviewError.InvalidInput => "invalid_waypoints",
            RoutePreviewError.Unavailable => "routing_unavailable",
            _ => null
        });
    }

    private sealed record EtaEstimate(RouteCandidateDto? Route, DateTimeOffset EstimatedAt, string? Error);
}
