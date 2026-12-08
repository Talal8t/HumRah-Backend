using fyp_Humrah.Models;
using fyp_Humrah.DTOs.CostSharing;

namespace fyp_Humrah.Services.CostSharing.CostFinalization
{
    public interface ICostFinalizationService
    {
        // Request create hone par fare snapshot banana
        Task<RideCostCalculation> CreateEstimateAsync(
            int requestId,
            FareQuoteDto quote,
            decimal? maximumAcceptedAmount
        );

        // Booking accept hone par amount lock karna
        Task<RideCostCalculation> LockAsync(
            int requestId,
            FareQuoteDto latestQuote
        );

        // Occupancy change hone par current amount update karna
        Task<RideCostCalculation> RecalculateCurrentAsync(
            int requestId,
            PassengerCostDto amount
        );

        // Ride complete hone par final amount set karna
        Task<RideCostCalculation> FinalizeAsync(
            int requestId,
            PassengerCostDto amount
        );
    }
}