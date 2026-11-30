using HumRah.Routing;
using fyp_Humrah.Models;
using fyp_Humrah.DTOs.Matching;

namespace fyp_Humrah.Services.Matching.RouteMatching
{
    public interface IRouteMatchingService
    {
        Task<RideMatchDto?> EvaluateWithRoutesAsync(RideShare ride, RiderTripPlan plan,
            Func<RouteRequestDto, CancellationToken, Task<RouteResponseDto>> route,
            CancellationToken cancellationToken);

        Task<RideMatchDto?> EvaluateAsync(
            RideShare ride,
            RiderTripPlan plan,
            CancellationToken cancellationToken = default
        );
    }
}