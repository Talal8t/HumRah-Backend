using fyp_Humrah.BusinessLogic.Matching;
using fyp_Humrah.DTOs.Matching;
using Microsoft.Extensions.Options;

namespace HumRah.Routing;

public class PlannedStopRouteService(IRoutingService routing, IOptions<MatchingOptions> options)
{
    public async Task<RouteResponseDto> GetRoutesAsync(RouteRequestDto request, CancellationToken ct = default)
    {
        if (request.BaselineRouteIndex < 0)
            throw new RoutingException("InvalidInput", "Baseline route index must be non-negative.");

        var stops = request.Stopovers;
        if (stops == null || stops.Count == 0)
            return await routing.GetRoutesAsync(request, ct);
        if (stops.Count > 5)
            throw new RoutingException("InvalidInput", "Maximum five stopovers are allowed.");

        // Har stop ko aik hi original route se compare karo. Pehle stop wali route baseline nahin banti.
        var direct = await routing.GetRoutesAsync(new RouteRequestDto
        {
            Pickup = request.Pickup,
            Destination = request.Destination,
            IncludeAlternatives = true
        }, ct);
        var baseline = direct.Routes.FirstOrDefault(route => route.RouteIndex == request.BaselineRouteIndex)
            ?? throw new RoutingException("InvalidInput", "Original route option is unavailable. Preview it again.");
        var path = RoutePath.Create(baseline.Geometry.Coordinates)
            ?? throw new RoutingException("InvalidResponse", "Original route geometry is unavailable.");

        var limits = options.Value;
        for (int i = 0; i < stops.Count; i++)
        {
            var stop = stops[i];
            if (stop == null || !double.IsFinite(stop.Latitude) || !double.IsFinite(stop.Longitude) ||
                Math.Abs(stop.Latitude) > 90 || Math.Abs(stop.Longitude) > 180)
                throw new RoutingException("InvalidInput", $"Stopover {i + 1} coordinates are invalid.");
            if (!path.IsPointNear(stop, limits.StopoverCorridorKm * 1000))
                throw new RoutingException("InvalidInput", $"Stopover {i + 1} is more than {limits.StopoverCorridorKm:g} km from the original route.");
        }

        var planned = await routing.GetRoutesAsync(request, ct);
        // Plan ke tamam stops ka extra road distance aik dafa check karo.
        double allowedKm = Math.Min(limits.MaximumPlannedExtraKm,
            baseline.DistanceMeters / 1000 * limits.MaximumPlannedExtraPercent / 100);
        if (planned.Routes.Any(route => (route.DistanceMeters - baseline.DistanceMeters) / 1000 > allowedKm))
            throw new RoutingException("InvalidInput", $"Planned stopovers add too much road distance. Maximum extra distance is {allowedKm:0.###} km.");
        return planned;
    }
}
