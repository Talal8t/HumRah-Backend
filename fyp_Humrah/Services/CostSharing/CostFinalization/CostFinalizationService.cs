using System.Text.Json;

using fyp_Humrah.Data;
using fyp_Humrah.Models;
using fyp_Humrah.DTOs.CostSharing;

using fyp_Humrah.Services.RideManagement.DriverRide;

using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Services.CostSharing.CostFinalization
{
    public class CostFinalizationService
        : ICostFinalizationService
    {
        private readonly customDbContext _db;

        private static readonly JsonSerializerOptions
            JsonOptions =
                new JsonSerializerOptions(
                    JsonSerializerDefaults.Web
                );

        public CostFinalizationService(
            customDbContext db)
        {
            _db = db;
        }


        // ==========================================
        // 1. CREATE ESTIMATED COST RECORD
        // ==========================================

        public async Task<RideCostCalculation>
            CreateEstimateAsync(
                int requestId,
                FareQuoteDto quote,
                decimal? maximumAcceptedAmount)
        {
            // Request aur fare aik transaction mein save hon
            EnsureTransaction();

            ValidateQuote(quote);

            if (requestId <= 0 || (maximumAcceptedAmount.HasValue &&
                (maximumAcceptedAmount.Value < quote.EstimatedAmount ||
                 maximumAcceptedAmount.Value > quote.MaximumAmount ||
                 maximumAcceptedAmount.Value != Money(maximumAcceptedAmount.Value))))
            {
                throw new RideOperationException(
                    400,
                    "Invalid accepted maximum amount."
                );
            }

            // Original request database mein exist karni chahiye
            bool requestExists =
                await _db.Set<RideRequest>()
                    .AnyAsync(r =>
                        r.RequestId == requestId
                    );

            if (!requestExists)
            {
                throw new RideOperationException(
                    404,
                    "Ride request not found."
                );
            }

            // Duplicate cost calculation prevent karna
            var existing = await _db.Set<RideCostCalculation>()
                .SingleOrDefaultAsync(c => c.RequestId == requestId);
            var request = await _db.Set<RideRequest>().AsNoTracking()
                .SingleAsync(r => r.RequestId == requestId);
            bool driverInvitation = request.InitiatedByUserId != request.RiderUserId;

            // Driver sirf estimate bhejta hai; maximum ki razamandi rider acceptance par dega.
            if (!maximumAcceptedAmount.HasValue && !driverInvitation)
                throw new RideOperationException(400, "Rider fare consent is required.");
            if (existing != null &&
                (!driverInvitation || existing.CalculationStatus != "Estimated" ||
                 existing.MaximumAcceptedAmount.HasValue || !maximumAcceptedAmount.HasValue))
                throw new RideOperationException(409, "Cost calculation already exists.");
            if (existing != null && existing.JourneyCostSnapshot != quote.JourneyCostSnapshot)
                throw new RideOperationException(409, "Journey cost has changed.");

            // Acceptance mein provisional row ko update karo; doosri estimate row na banao.
            RideCostCalculation calculation = existing ?? new RideCostCalculation();
            calculation.RequestId = requestId;

            calculation.CalculationStatus =
                "Estimated";

            // Original journey cost freeze karna
            calculation.JourneyCostSnapshot =
                quote.JourneyCostSnapshot;

            calculation.EstimatedAmount =
                quote.EstimatedAmount;

            calculation.MaximumAcceptedAmount =
                maximumAcceptedAmount;

            calculation.CurrentAmount = maximumAcceptedAmount.HasValue
                ? quote.EstimatedAmount : null;

            calculation.SharedDistanceKm =
                quote.SharedDistanceKm;

            calculation.EligibleDetourAmount =
                quote.EligibleDetourAmount;

            calculation.PlatformFeeAmount = 0;

            calculation.CapAdjustmentAmount = 0;

            // Detailed fare information JSON mein save karna
            calculation.SegmentBreakdownJson =
                JsonSerializer.Serialize(
                    quote,
                    JsonOptions
                );

            calculation.LastCalculatedAt =
                DateTime.UtcNow;

            if (existing == null)
                _db.Set<RideCostCalculation>().Add(calculation);

            // SaveChanges parent service karegi
            return calculation;
        }


        // ==========================================
        // 2. LOCK ACCEPTED FARE
        // ==========================================

        public async Task<RideCostCalculation>
            LockAsync(
                int requestId,
                FareQuoteDto latestQuote)
        {
            EnsureTransaction();

            ValidateQuote(latestQuote);

            var calculation =
                await GetCalculationAsync(requestId);

            if (calculation.CalculationStatus !=
                "Estimated")
            {
                throw new RideOperationException(
                    409,
                    "Only estimated fares can be locked."
                );
            }

            // Original journey cost change nahi honi chahiye
            if (calculation.JourneyCostSnapshot !=
                latestQuote.JourneyCostSnapshot)
            {
                throw new RideOperationException(
                    409,
                    "Journey cost has changed."
                );
            }

            if (calculation.MaximumAcceptedAmount == null ||
                latestQuote.EstimatedAmount >
                    calculation.MaximumAcceptedAmount)
            {
                throw new RideOperationException(
                    409,
                    "Updated fare exceeds the accepted maximum."
                );
            }

            // Booking ke waqt payable estimate lock karna
            calculation.LockedAmount =
                latestQuote.EstimatedAmount;

            calculation.CurrentAmount =
                latestQuote.EstimatedAmount;

            calculation.CalculationStatus =
                "Locked";

            calculation.SharedDistanceKm =
                latestQuote.SharedDistanceKm;

            calculation.EligibleDetourAmount =
                latestQuote.EligibleDetourAmount;

            calculation.PlatformFeeAmount = 0;

            calculation.CapAdjustmentAmount = 0;

            calculation.SegmentBreakdownJson =
                JsonSerializer.Serialize(
                    latestQuote,
                    JsonOptions
                );

            calculation.LastCalculatedAt =
                DateTime.UtcNow;

            return calculation;
        }


        // ==========================================
        // 3. RECALCULATE CURRENT CONTRIBUTION
        // ==========================================

        public async Task<RideCostCalculation>
            RecalculateCurrentAsync(
                int requestId,
                PassengerCostDto amount)
        {
            EnsureTransaction();

            var calculation =
                await GetCalculationAsync(requestId);

            // Sirf locked fare recalculate karna
            ValidateLockedCalculation(calculation);

            await ValidatePassengerAsync(
                requestId,
                amount
            );

            ApplyAmount(calculation, amount);

            return calculation;
        }


        // ==========================================
        // 4. FINALIZE PAYABLE AMOUNT
        // ==========================================

        public async Task<RideCostCalculation>
            FinalizeAsync(
                int requestId,
                PassengerCostDto amount)
        {
            EnsureTransaction();

            var calculation =
                await GetCalculationAsync(requestId);

            // Agar already finalized hai toh existing
            // amount ko change nahi karna
            if (calculation.CalculationStatus ==
                "Finalized")
            {
                return calculation;
            }

            ValidateLockedCalculation(calculation);

            await ValidatePassengerAsync(
                requestId,
                amount
            );

            // Latest server-calculated contribution apply karna
            ApplyAmount(calculation, amount);

            calculation.FinalAmount =
                calculation.CurrentAmount;

            calculation.CalculationStatus =
                "Finalized";

            calculation.FinalizedAt =
                DateTime.UtcNow;

            return calculation;
        }


        // ==========================================
        // 5. APPLY CALCULATED AMOUNT
        // ==========================================

        private static void ApplyAmount(
            RideCostCalculation calculation,
            PassengerCostDto amount)
        {
            // Original calculated contribution
            decimal calculatedAmount =
                Money(
                    amount.SharedJourneyAmount +
                    amount.EligibleDetourAmount
                );

            // Rider ke liye protective price ceiling
            decimal maximumPayable =
                Math.Min(
                    Convert.ToDecimal(
                        calculation.LockedAmount
                    ),
                    Convert.ToDecimal(
                        calculation.MaximumAcceptedAmount
                    )
                );

            // Maximum se zyada charge nahi karna
            decimal payableAmount =
                Math.Min(
                    calculatedAmount,
                    maximumPayable
                );

            calculation.CapAdjustmentAmount =
                calculatedAmount - payableAmount;

            calculation.CurrentAmount =
                payableAmount;

            calculation.SharedDistanceKm =
                amount.SharedDistanceKm;

            calculation.EligibleDetourAmount =
                amount.EligibleDetourAmount;

            calculation.PlatformFeeAmount = 0;

            // Final breakdown mein price protection bhi save karna
            calculation.SegmentBreakdownJson =
                JsonSerializer.Serialize(
                    new
                    {
                        sharedDistanceKm =
                            amount.SharedDistanceKm,

                        sharedJourneyAmount =
                            amount.SharedJourneyAmount,

                        eligibleDetourAmount =
                            amount.EligibleDetourAmount,

                        calculatedAmount,

                        maximumPayable,

                        capAdjustmentAmount =
                            calculation.CapAdjustmentAmount,

                        payableAmount,

                        segments = amount.Segments
                    },
                    JsonOptions
                );

            calculation.LastCalculatedAt =
                DateTime.UtcNow;
        }


        // ==========================================
        // 6. RETRIEVE COST CALCULATION
        // ==========================================

        private async Task<RideCostCalculation>
            GetCalculationAsync(int requestId)
        {
            var calculation =
                await _db.Set<RideCostCalculation>()
                    .SingleOrDefaultAsync(c =>
                        c.RequestId == requestId
                    );

            if (calculation == null)
            {
                throw new RideOperationException(
                    404,
                    "Cost calculation not found."
                );
            }

            return calculation;
        }


        // ==========================================
        // 7. VALIDATE PASSENGER CALCULATION
        // ==========================================

        private async Task ValidatePassengerAsync(
            int requestId,
            PassengerCostDto amount)
        {
            if (amount == null ||
                amount.SharedDistanceKm < 0 ||
                amount.SharedJourneyAmount < 0 ||
                amount.EligibleDetourAmount < 0 ||
                amount.PlatformFeeAmount != 0)
            {
                throw new ArgumentException(
                    "Invalid passenger calculation."
                );
            }

            // Calculation correct rider plan ki honi chahiye
            bool correctPassenger =
                await _db.Set<RideRequest>()
                    .AnyAsync(r =>
                        r.RequestId == requestId &&
                        r.TripPlanId == amount.TripPlanId
                    );

            if (!correctPassenger)
            {
                throw new RideOperationException(
                    409,
                    "Passenger calculation does not match request."
                );
            }
        }


        // ==========================================
        // 8. VALIDATE FARE QUOTE
        // ==========================================

        private static void ValidateQuote(
            FareQuoteDto quote)
        {
            if (quote == null ||
                quote.JourneyCostSnapshot < 0 ||
                quote.EstimatedAmount < 0 ||
                quote.MaximumAmount <
                    quote.EstimatedAmount ||
                quote.SharedDistanceKm <= 0 ||
                quote.SharedJourneyAmount < 0 ||
                quote.EligibleDetourAmount < 0 ||
                quote.PlatformFeeAmount != 0 ||
                quote.EstimatedAmount !=
                    Money(
                        quote.SharedJourneyAmount +
                        quote.EligibleDetourAmount
                    ))
            {
                throw new ArgumentException(
                    "Invalid server fare quote."
                );
            }
        }


        // ==========================================
        // 9. VALIDATE LOCKED CALCULATION
        // ==========================================

        private static void ValidateLockedCalculation(
            RideCostCalculation calculation)
        {
            if (calculation.CalculationStatus !=
                    "Locked" ||
                calculation.LockedAmount == null ||
                calculation.MaximumAcceptedAmount == null ||
                calculation.LockedAmount < 0 ||
                calculation.MaximumAcceptedAmount <
                    calculation.LockedAmount)
            {
                throw new RideOperationException(
                    409,
                    "Fare is not valid or locked."
                );
            }
        }


        // ==========================================
        // 10. TRANSACTION REQUIRED
        // ==========================================

        private void EnsureTransaction()
        {
            // Fare changes independent save nahi honi chahiye
            if (_db.Database.CurrentTransaction == null)
            {
                throw new InvalidOperationException(
                    "An active database transaction is required."
                );
            }
        }


        private static decimal Money(decimal amount)
        {
            return Math.Round(
                amount,
                2,
                MidpointRounding.AwayFromZero
            );
        }
    }
}