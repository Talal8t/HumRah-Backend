using fyp_Humrah.DTOs.CostSharing;

namespace fyp_Humrah.Services.CostSharing.CostAllocation
{
    public interface ICostAllocationService
    {
        CostAllocationResultDto Allocate(
            decimal routeDistanceKm,
            decimal journeyCost,
            decimal additionalDistanceKm,
            decimal eligibleDetourKm,
            List<PassengerCostInputDto> passengers
        );
    }
}