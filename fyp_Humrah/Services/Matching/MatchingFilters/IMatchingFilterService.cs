using fyp_Humrah.Models;

namespace fyp_Humrah.Services.Matching.MatchingFilters
{
    public interface IMatchingFilterService
    {
        // Rider aur existing ride ki compatibility check karna
        Task<bool> IsCompatibleAsync(
            RideShare ride,
            RiderTripPlan plan
        );

        // Basic filters pass karne wali rides retrieve karna
        Task<List<RideShare>> GetCandidateRidesAsync(
            int userId,
            int tripPlanId
        );
        // Compatible group ki agreed Boolean preferences retrieve karna
        Task<Dictionary<int, bool>?> GetCompatibleAgreementAsync(
            RideShare ride,
            RiderTripPlan plan
        );
    }
}