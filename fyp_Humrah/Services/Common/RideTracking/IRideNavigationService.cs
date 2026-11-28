using fyp_Humrah.DTOs.RideTracking;

namespace fyp_Humrah.Services.Common.RideTracking
{
    public interface IRideNavigationService
    {
        // Har accepted driver GPS fix ke baad navigation process karna
        Task<NavigationDto> ProcessAsync(
            int userId, int rideId,
            CancellationToken cancellationToken = default);

        // Driver ki current private navigation state retrieve karna
        Task<NavigationDto> GetAsync(int userId, int rideId);
    }
}
