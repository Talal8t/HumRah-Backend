using fyp_Humrah.DTOs.Routing;

namespace fyp_Humrah.Services.Matching.RouteMatching;

public sealed record RouteMatch(double PickupOffsetMeters, double DropoffOffsetMeters);

public sealed record InsertionSlots(int Pickup, int Dropoff);

public interface IRouteMatchingService
{
    InsertionSlots? FindSlots(string geometryJson, RoutePointDto pickup, RoutePointDto dropoff,
        IReadOnlyList<RoutePointDto> existingStops);
    RouteMatch? Match(string geometryJson, RoutePointDto pickup, RoutePointDto dropoff);
}
