using fyp_Humrah.Data;
using fyp_Humrah.Models;

using fyp_Humrah.DTOs.Matching;
using fyp_Humrah.DTOs.CostSharing;

using fyp_Humrah.Services.CostSharing.CostAllocation;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace fyp_Humrah.Services.CostSharing.CostEstimation
{
    public class CostEstimationService
        : ICostEstimationService
    {
        private readonly customDbContext _db;

        private readonly CostSharingOptions _options;

        private readonly ICostAllocationService
            _allocation;

        public CostEstimationService(
            customDbContext db,
            IOptions<CostSharingOptions> options,
            ICostAllocationService allocation)
        {
            _db = db;

            _options = options.Value;

            _allocation = allocation;
        }


        // ==========================================
        // 1. ESTIMATE DRIVER JOURNEY COST
        // ==========================================

        public decimal EstimateJourneyCost(
            decimal distanceKm)
        {
            if (distanceKm <= 0)
            {
                throw new ArgumentException(
                    "Route distance must be positive."
                );
            }

            // Gaari kitna fuel consume karegi
            decimal fuelConsumed =
                distanceKm /
                _options.DefaultFuelEfficiencyKmPerLiter;

            // Fuel ka total estimated kharcha
            decimal totalCost =
                fuelConsumed *
                _options.FuelPricePerLiter;

            return Math.Round(
                totalCost,
                2,
                MidpointRounding.AwayFromZero
            );
        }


        // ==========================================
        // DRIVER JOURNEY COST BREAKDOWN
        // ==========================================

        public JourneyCostEstimateDto EstimateJourneyCostDetails(
            decimal distanceKm)
        {
            // Existing method hi total cost calculate karega.
            decimal journeyCost = EstimateJourneyCost(distanceKm);

            // Fuel price aur average actual backend configuration se lo.
            return new JourneyCostEstimateDto
            {
                DistanceKm = distanceKm,
                JourneyCost = journeyCost,
                Currency = "PKR",
                FuelPricePerLiter = _options.FuelPricePerLiter,
                FuelEfficiencyKmPerLiter =
                    _options.DefaultFuelEfficiencyKmPerLiter,
                // Fuel quantity ko display ke waqt round karna.
                EstimatedFuelLiters = distanceKm /
                    _options.DefaultFuelEfficiencyKmPerLiter
            };
        }

        // ==========================================
        // 2. ESTIMATE RIDER FARE
        // ==========================================

        public async Task<FareQuoteDto?> QuoteAsync(
            RideShare ride,
            RiderTripPlan plan,
            RideMatchDto match,
            CancellationToken cancellationToken = default)
        {
            // Match isi ride aur trip plan ka hona chahiye
            if (match.RideShareId != ride.RideShareId ||
                match.TripPlanId != plan.TripPlanId)
            {
                return null;
            }

            // Original journey cost snapshot available ho
            if (!ride.JourneyCost.HasValue ||
                ride.JourneyCost.Value < 0 ||
                !ride.RouteDistanceKm.HasValue ||
                ride.RouteDistanceKm.Value <= 0 ||
                !ride.DetourToleranceKm.HasValue ||
                ride.DetourToleranceKm.Value < 0 ||
                !plan.RequiredSeats.HasValue ||
                plan.RequiredSeats.Value <= 0)
            {
                return null;
            }

            if (!double.IsFinite(match.TotalDetourKm) ||
                match.TotalDetourKm < 0 ||
                !double.IsFinite(match.PickupRouteKm) ||
                !double.IsFinite(match.DropOffRouteKm))
            {
                return null;
            }

            decimal routeKm =
                ride.RouteDistanceKm.Value;

            decimal baseCost =
                ride.JourneyCost.Value;

            decimal extraKm =
                (decimal)match.TotalDetourKm;

            // Driver ki total detour limit
            if (extraKm >
                ride.DetourToleranceKm.Value + 0.001m)
            {
                return null;
            }

            List<PassengerCostInputDto> passengers =
                new List<PassengerCostInputDto>();

            // Existing occupied seats retrieve karna
            var allocatedSeats = await _db.Set<RideSeat>()
                .AsNoTracking()
                .Where(s =>
                    s.RideShareId == ride.RideShareId &&
                    s.BookingId.HasValue
                )
                .ToListAsync(cancellationToken);

            // Aik booking mein multiple seats ho sakti hain
            var bookingGroups = allocatedSeats
                .GroupBy(s => s.BookingId!.Value)
                .ToList();

            foreach (var group in bookingGroups)
            {
                // Booking ki information lena
                var booking =
                    await _db.Set<RideBooking>()
                        .AsNoTracking()
                        .FirstOrDefaultAsync(b =>
                            b.BookingId == group.Key &&
                            b.RideShareId == ride.RideShareId,
                            cancellationToken
                        );

                if (booking == null)
                {
                    return null;
                }

                // Original request ki information lena
                var request =
                    await _db.Set<RideRequest>()
                        .AsNoTracking()
                        .FirstOrDefaultAsync(r =>
                            r.RequestId == booking.RequestId &&
                            r.RideShareId == ride.RideShareId &&
                            r.RiderUserId == booking.RiderUserId,
                            cancellationToken
                        );

                if (request == null ||
                    request.TripPlanId == null ||
                    request.PickupRouteKm == null ||
                    request.DropoffRouteKm == null)
                {
                    return null;
                }

                // Same rider ko dobara include nahi karna
                if (request.TripPlanId == plan.TripPlanId ||
                    request.RiderUserId == plan.UserId)
                {
                    return null;
                }

                passengers.Add(
                    new PassengerCostInputDto
                    {
                        TripPlanId =
                            Convert.ToInt32(
                                request.TripPlanId
                            ),

                        PickupRouteKm =
                            Convert.ToDecimal(
                                request.PickupRouteKm
                            ),

                        DropoffRouteKm =
                            Convert.ToDecimal(
                                request.DropoffRouteKm
                            ),

                        // Actual allocated seats count karna
                        Seats = group.Count()
                    }
                );
            }

            // New rider ko proposed passenger list mein add karna
            PassengerCostInputDto newPassenger =
                new PassengerCostInputDto
                {
                    TripPlanId = plan.TripPlanId,

                    PickupRouteKm =
                        (decimal)match.PickupRouteKm,

                    DropoffRouteKm =
                        (decimal)match.DropOffRouteKm,

                    Seats =
                        plan.RequiredSeats.Value
                };

            passengers.Add(newPassenger);

            // Sirf permitted detour cost eligible hogi
            decimal eligibleKm = Math.Min(
                extraKm,
                ride.DetourToleranceKm.Value
            );

            CostAllocationResultDto allocation;

            try
            {
                // Tamam participants ki cost calculate karna
                allocation = _allocation.Allocate(
                    routeKm,
                    baseCost,
                    extraKm,
                    eligibleKm,
                    passengers
                );
            }
            catch (ArgumentException)
            {
                // Invalid historical route positions
                // ki wajah se fare return nahi karna
                return null;
            }

            var riderAmount =
                allocation.Passengers.First(p =>
                    p.TripPlanId == plan.TripPlanId
                );

            // ==========================================
            // PROTECTIVE MAXIMUM CALCULATE KARNA
            // ==========================================

            decimal costPerKm =
                baseCost / routeKm;

            // Worst case: driver aur sirf yeh booking party
            decimal maximumBaseAmount =
                riderAmount.SharedDistanceKm *
                costPerKm *
                newPassenger.Seats /
                (newPassenger.Seats + 1m);

            // Worst case: tamam allowed detour cost
            decimal maximumDetourAmount =
                ride.DetourToleranceKm.Value *
                costPerKm;

            decimal maximumAmount =
                Math.Ceiling(
                    (
                        maximumBaseAmount +
                        maximumDetourAmount
                    ) * 100
                ) / 100;

            // Rounding ki wajah se maximum estimate
            // se kam nahi hona chahiye
            maximumAmount = Math.Max(
                maximumAmount,
                riderAmount.PayableAmount
            );

            return new FareQuoteDto
            {
                JourneyCostSnapshot = baseCost,

                EstimatedAmount =
                    riderAmount.PayableAmount,

                MaximumAmount =
                    maximumAmount,

                SharedDistanceKm =
                    riderAmount.SharedDistanceKm,

                SharedJourneyAmount =
                    riderAmount.SharedJourneyAmount,

                EligibleDetourAmount =
                    riderAmount.EligibleDetourAmount,

                PlatformFeeAmount = 0,

                Currency = "PKR",

                Segments = riderAmount.Segments
            };
        }
    }
}
