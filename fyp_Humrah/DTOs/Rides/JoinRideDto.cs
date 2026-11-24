namespace fyp_Humrah.DTOs.Rides;

public sealed record JoinRideRequest(RidePlaceDto? Pickup, RidePlaceDto? Dropoff, int Seats = 1,
    short LuggageBags = 0);

public sealed record RideRequestDto(int RequestId, int RideId, int RiderId, string Status,
    string? Pickup, string? Dropoff, int Seats, short LuggageBags);

public sealed record RideRequestResult(RideRequestDto? Request, int Status, string? Error = null);
