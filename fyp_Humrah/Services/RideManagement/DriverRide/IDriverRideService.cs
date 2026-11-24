using fyp_Humrah.DTOs.Rides;

namespace fyp_Humrah.Services.RideManagement.DriverRide;

public interface IDriverRideService
{
    Task<PublishRideResult> PublishAsync(int driverId, PublishRideRequest request, CancellationToken cancellationToken);
    Task<PublishedRideDto?> GetAsync(int driverId, int rideId, CancellationToken cancellationToken);
}
