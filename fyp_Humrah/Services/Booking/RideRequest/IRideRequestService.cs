using fyp_Humrah.DTOs.Rides;

namespace fyp_Humrah.Services.Booking.RideRequest;

public interface IRideRequestService
{
    Task<RideRequestResult> SubmitAsync(int rideId, int riderId, JoinRideRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<RideRequestDto>?> ListPendingAsync(int rideId, int driverId, CancellationToken cancellationToken);
    Task<RideRequestDto?> GetMineAsync(int rideId, int requestId, int riderId, CancellationToken cancellationToken);
    Task<RideRequestResult> CloseAsync(int rideId, int requestId, int userId, bool withdraw, CancellationToken cancellationToken);
}
