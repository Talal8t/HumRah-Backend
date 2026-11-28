using fyp_Humrah.DTOs.Matching;

namespace fyp_Humrah.Services.Matching.RideMatching
{
    public interface IRideMatchingService
    {
        // Rider ke liye compatible drivers find karna
        Task<RideMatchingResponseDto>
            FindRidesForRiderAsync(
                int userId,
                int tripPlanId,
                CancellationToken cancellationToken = default
            );

        // Driver ke liye compatible riders find karna
        Task<RideMatchingResponseDto>
            FindRidersForDriverAsync(
                int userId,
                int rideId,
                CancellationToken cancellationToken = default
            );
    }
}