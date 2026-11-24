using fyp_Humrah.DTOs.Routing;

namespace fyp_Humrah.DTOs.Rides;

public sealed record RideDiscoveryRequest(RoutePointDto? Pickup, RoutePointDto? Dropoff,
    DateTimeOffset DepartureFrom, DateTimeOffset DepartureTo, int Seats = 1, int LuggageBags = 0);

public sealed record RideMatchDto(int RideId, string? Origin, string? Destination, DateTimeOffset DepartureAt,
    int AvailableSeats, double PickupOffsetMeters, double DropoffOffsetMeters);
