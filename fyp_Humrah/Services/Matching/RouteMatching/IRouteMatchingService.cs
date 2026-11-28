using fyp_Humrah.Models;
using fyp_Humrah.DTOs.Matching;

namespace fyp_Humrah.Services.Matching.RouteMatching
{
    public interface IRouteMatchingService
    {
        Task<RideMatchDto?> EvaluateAsync(
            RideShare ride,
            RiderTripPlan plan,
            CancellationToken cancellationToken = default
        );
    }
}