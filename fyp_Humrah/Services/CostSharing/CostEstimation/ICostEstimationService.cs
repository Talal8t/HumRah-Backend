using fyp_Humrah.Models;
using fyp_Humrah.DTOs.Matching;
using fyp_Humrah.DTOs.CostSharing;

namespace fyp_Humrah.Services.CostSharing.CostEstimation
{
    public interface ICostEstimationService
    {
        // Driver ki original journey ka fuel cost
        decimal EstimateJourneyCost(
            decimal distanceKm
        );

        // Driver ko fuel cost ki complete breakdown dena.
        JourneyCostEstimateDto EstimateJourneyCostDetails(
            decimal distanceKm
        );

        // Matching result ke liye fare estimate
        Task<FareQuoteDto?> QuoteAsync(
            RideShare ride,
            RiderTripPlan plan,
            RideMatchDto match,
            CancellationToken cancellationToken = default
        );
    }
}