using fyp_Humrah.DTOs.Routing;

namespace fyp_Humrah.DTOs.Rides;

public sealed record RidePlaceDto(string? Name, RoutePointDto? Point);
public sealed record PublishRideRequest(int VehicleId, RidePlaceDto? Origin, RidePlaceDto? Destination,
    IReadOnlyList<RidePlaceDto?>? Stopovers, string? SelectedRouteId, DateTimeOffset DepartureAt,
    IReadOnlyList<int>? SeatNumbers, decimal? JourneyCost, short LuggageCapacity = 0, decimal DetourToleranceKm = 0);
public sealed record PublishedRideDto(int RideId, int VehicleId, string Status);
public sealed record PublishRideResult(PublishedRideDto? Ride, int ErrorStatus = 0, string? ErrorCode = null);
