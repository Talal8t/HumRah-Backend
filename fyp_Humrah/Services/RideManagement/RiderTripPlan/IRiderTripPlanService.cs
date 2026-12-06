using fyp_Humrah.DTOs.RiderTripPlan;

namespace fyp_Humrah.Services.RideManagement.RiderTripPlan
{
    public interface IRiderTripPlanService
    {
        // New trip plan create karna
        Task<TripPlanResponseDto> CreateTripPlanAsync(
            int userId,
            CreateTripPlanDto request
        );

        // Rider ke tamam trip plans retrieve karna
        Task<List<TripPlanResponseDto>> GetMyTripPlansAsync(
            int userId
        );

        // Specific trip plan retrieve karna
        Task<TripPlanResponseDto?> GetTripPlanByIdAsync(
            int userId,
            int tripPlanId
        );
        Task<int> GetSmokingPreferenceIdAsync();
        // Existing trip plan update karna
        Task<TripPlanResponseDto?> UpdateTripPlanAsync(
            int userId,
            int tripPlanId,
            CreateTripPlanDto request
        );

        // Trip plan cancel karna
        Task<bool> CancelTripPlanAsync(
            int userId,
            int tripPlanId
        );
    }
}