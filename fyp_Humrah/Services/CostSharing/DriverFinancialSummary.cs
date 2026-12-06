using System.Data;

using fyp_Humrah.Data;
using fyp_Humrah.Models;
using fyp_Humrah.DTOs.CostSharing;

using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Services.CostSharing.DriverFinancialSummary
{
    public class DriverFinancialSummaryService
    {
        private readonly customDbContext _db;

        public DriverFinancialSummaryService(
            customDbContext db)
        {
            _db = db;
        }


        // ==========================================
        // GET DRIVER FINANCIAL SUMMARY
        // ==========================================

        public async Task<DriverFinancialSummaryDto?>
            GetAsync(int userId, int rideId)
        {
            // Ride aur fares ko consistent database state
            // se retrieve karna.
            using var transaction =
                await _db.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable
                );

            // Sirf logged-in driver ki apni ride retrieve karo.
            var ride = await _db.Set<RideShare>()
                .AsNoTracking()
                .FirstOrDefaultAsync(r =>
                    r.RideShareId == rideId &&
                    r.DriverUserId == userId
                );

            if (ride == null)
            {
                return null;
            }

            // Financial summary ka response banana.
            DriverFinancialSummaryDto result =
                new DriverFinancialSummaryDto();

            result.RideShareId = ride.RideShareId;

            result.RideStatus = ride.RideStatus ?? "";

            result.RowVersion = ride.RowVersion;

            // Valid original journey cost retrieve karo.
            if (ride.JourneyCost.HasValue &&
                ride.JourneyCost.Value >= 0)
            {
                result.BaseJourneyCost =
                    ride.JourneyCost.Value;
            }

            bool completed =
                ride.RideStatus == "Completed";

            bool cancelled =
                ride.RideStatus == "Cancelled";

            bool active =
                ride.RideStatus == "Scheduled" ||
                ride.RideStatus == "InProgress";

            // Tamam bookings retrieve karo.
            var bookings = await _db.Set<RideBooking>()
                .AsNoTracking()
                .Where(b =>
                    b.RideShareId == rideId
                )
                .OrderBy(b => b.BookingId)
                .ToListAsync();

            decimal contributionTotal = 0;

            bool contributionsComplete =
                active || completed || cancelled;

            // Duplicate request ki contribution
            // do martaba count nahi karni.
            HashSet<int> usedRequestIds =
                new HashSet<int>();

            foreach (var booking in bookings)
            {
                string status =
                    booking.BookingStatus ?? "";

                var passenger =
                    new DriverPassengerContributionDto();

                passenger.BookingId =
                    booking.BookingId;

                passenger.BookingStatus = status;

                // Rider ka sirf display name retrieve karo.
                passenger.RiderName =
                    await _db.Users
                        .AsNoTracking()
                        .Where(u =>
                            u.UserId == booking.RiderUserId
                        )
                        .Select(u => u.FullName)
                        .FirstOrDefaultAsync();

                // Cancelled aur no-show riders ka charge zero hai.
                if (status == "Cancelled" ||
                    status == "NoShow")
                {
                    passenger.IsIncluded = false;

                    passenger.PayableAmount = 0;

                    passenger.CalculationStatus =
                        "Cancelled";

                    result.Passengers.Add(passenger);

                    continue;
                }

                // Sirf valid journey bookings include karna.
                bool eligible =
                    status == "Confirmed" ||
                    status == "Arrived" ||
                    status == "PickedUp" ||
                    status == "Completed";

                // Invalid ya inconsistent status par
                // complete financial total assume nahi karna.
                if (!eligible ||
                    cancelled ||
                    (completed && status != "Completed"))
                {
                    contributionsComplete = false;

                    result.Passengers.Add(passenger);

                    continue;
                }

                passenger.IsIncluded = true;

                int requestId =
                    Convert.ToInt32(booking.RequestId);

                if (requestId <= 0 ||
                    !usedRequestIds.Add(requestId))
                {
                    contributionsComplete = false;

                    result.Passengers.Add(passenger);

                    continue;
                }

                // Passenger ki existing fare calculation.
                var fare =
                    await _db.Set<RideCostCalculation>()
                        .AsNoTracking()
                        .SingleOrDefaultAsync(c =>
                            c.RequestId == requestId
                        );

                if (fare == null)
                {
                    contributionsComplete = false;

                    result.Passengers.Add(passenger);

                    continue;
                }

                passenger.LockedAmount =
                    fare.LockedAmount;

                passenger.CurrentAmount =
                    fare.CurrentAmount;

                passenger.FinalAmount =
                    fare.FinalAmount;

                passenger.CalculationStatus =
                    fare.CalculationStatus;

                // Complete ride mein sirf finalized amount.
                // Active ride mein latest current amount.
                decimal? amount = completed
                    ? fare.FinalAmount
                    : fare.CurrentAmount;

                bool validCalculationStatus = completed
                    ? fare.CalculationStatus == "Finalized"
                    : fare.CalculationStatus == "Locked";

                // Missing amount ko zero assume nahi karna.
                if (!validCalculationStatus ||
                    !amount.HasValue ||
                    amount.Value < 0 ||
                    !fare.LockedAmount.HasValue ||
                    !fare.MaximumAcceptedAmount.HasValue)
                {
                    contributionsComplete = false;

                    result.Passengers.Add(passenger);

                    continue;
                }

                // Existing rider price protection verify karo.
                decimal maximumPayable = Math.Min(
                    fare.LockedAmount.Value,
                    fare.MaximumAcceptedAmount.Value
                );

                if (amount.Value > maximumPayable)
                {
                    contributionsComplete = false;

                    result.Passengers.Add(passenger);

                    continue;
                }

                // Valid passenger contribution add karna.
                passenger.PayableAmount =
                    amount.Value;

                contributionTotal += amount.Value;

                result.Passengers.Add(passenger);
            }

            // Complete contribution data available hai ya nahi.
            result.ContributionsComplete =
                contributionsComplete;

            // Driver ki ride complete hone ke baad
            // tamam eligible passenger fares finalized honi chahiye.
            result.IsFinalized =
                completed && contributionsComplete;

            // Incomplete total ko accurate total ke tor
            // par frontend ko return nahi karna.
            if (contributionsComplete)
            {
                result.PassengerContributionTotal =
                    contributionTotal;
            }

            // Cancelled ride ka financial benefit calculate nahi karna.
            if (!cancelled &&
                contributionsComplete &&
                result.BaseJourneyCost.HasValue)
            {
                decimal baseCost =
                    result.BaseJourneyCost.Value;

                // Yeh actual driver expense nahi hai.
                // Is mein additional travel expense shamil nahi.
                result.BaseCostBalance =
                    baseCost - contributionTotal;

                if (baseCost > 0)
                {
                    result.ContributionCoveragePercentage =
                        Math.Round(
                            contributionTotal /
                            baseCost * 100,
                            2
                        );
                }
            }

            // Actual additional journey expense available nahi hai.
            // Is liye incorrect savings calculate nahi karni.
            result.AdditionalJourneyCost = null;

            result.TotalJourneyCost = null;

            result.DriverContribution = null;

            result.NetSavings = null;

            result.SavingsPercentage = null;

            // Frontend ke liye readable calculation state.
            if (!contributionsComplete)
            {
                result.CalculationState = "Pending";
            }
            else if (cancelled)
            {
                result.CalculationState = "Cancelled";
            }
            else if (result.IsFinalized)
            {
                result.CalculationState = "Finalized";
            }
            else
            {
                result.CalculationState = "Estimated";
            }

            result.AsOfUtc = DateTimeOffset.UtcNow;

            // Read transaction complete karna.
            await transaction.CommitAsync();

            return result;
        }
    }
}