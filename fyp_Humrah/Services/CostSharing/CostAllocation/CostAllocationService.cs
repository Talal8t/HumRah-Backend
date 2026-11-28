using fyp_Humrah.DTOs.CostSharing;

namespace fyp_Humrah.Services.CostSharing.CostAllocation
{
    public class CostAllocationService
        : ICostAllocationService
    {
        public CostAllocationResultDto Allocate(
            decimal routeDistanceKm,
            decimal journeyCost,
            decimal additionalDistanceKm,
            decimal eligibleDetourKm,
            List<PassengerCostInputDto> passengers)
        {
            // Input validation
            if (routeDistanceKm <= 0 ||
                journeyCost < 0 ||
                additionalDistanceKm < 0 ||
                eligibleDetourKm < 0 ||
                eligibleDetourKm > additionalDistanceKm ||
                passengers == null)
            {
                throw new ArgumentException(
                    "Invalid cost allocation inputs."
                );
            }

            HashSet<int> usedPlans =
                new HashSet<int>();

            foreach (var passenger in passengers)
            {
                // Duplicate passenger booking prevent karna
                if (passenger == null ||
                    passenger.TripPlanId <= 0 ||
                    !usedPlans.Add(passenger.TripPlanId))
                {
                    throw new ArgumentException(
                        "Invalid or duplicate passenger."
                    );
                }

                // Rider ka pickup aur dropoff valid hona chahiye
                if (passenger.Seats <= 0 ||
                    passenger.PickupRouteKm < 0 ||
                    passenger.DropoffRouteKm > routeDistanceKm ||
                    passenger.DropoffRouteKm <=
                        passenger.PickupRouteKm ||
                    passenger.MaximumPayableAmount < 0)
                {
                    throw new ArgumentException(
                        "Invalid passenger distance or seats."
                    );
                }
            }

            // Original journey ki cost per kilometre
            decimal costPerKm =
                journeyCost / routeDistanceKm;

            decimal additionalCost =
                Money(
                    additionalDistanceKm * costPerKm
                );

            decimal eligibleDetourCost =
                Money(
                    eligibleDetourKm * costPerKm
                );

            CostAllocationResultDto result =
                new CostAllocationResultDto
                {
                    BaseJourneyCost =
                        Money(journeyCost),

                    AdditionalJourneyCost =
                        additionalCost,

                    EligibleDetourCost =
                        eligibleDetourCost,

                    TotalJourneyCost =
                        Money(journeyCost) +
                        additionalCost
                };

            // Har passenger ka separate result banana
            Dictionary<int, PassengerCostDto> amounts =
                new Dictionary<int, PassengerCostDto>();

            foreach (var passenger in passengers)
            {
                amounts.Add(
                    passenger.TripPlanId,
                    new PassengerCostDto
                    {
                        TripPlanId =
                            passenger.TripPlanId,

                        SharedDistanceKm =
                            passenger.DropoffRouteKm -
                            passenger.PickupRouteKm
                    }
                );
            }

            // Route start aur end se boundaries banana
            SortedSet<decimal> boundaries =
                new SortedSet<decimal>();

            boundaries.Add(0);

            boundaries.Add(routeDistanceKm);

            // Har passenger ka pickup aur dropoff bhi boundary hai
            foreach (var passenger in passengers)
            {
                boundaries.Add(
                    passenger.PickupRouteKm
                );

                boundaries.Add(
                    passenger.DropoffRouteKm
                );
            }

            var orderedBoundaries =
                boundaries.ToList();

            // Har segment ki cost calculate karna
            for (int i = 0;
                i < orderedBoundaries.Count - 1;
                i++)
            {
                decimal start =
                    orderedBoundaries[i];

                decimal end =
                    orderedBoundaries[i + 1];

                decimal segmentDistance =
                    end - start;

                decimal segmentCost =
                    segmentDistance * costPerKm;

                // Is segment mein kaun se riders gaari mein hain
                var activePassengers = passengers
                    .Where(p =>
                        p.PickupRouteKm <= start &&
                        p.DropoffRouteKm >= end
                    )
                    .ToList();

                // Driver hamesha aik occupant hai
                int occupants = 1;

                foreach (var passenger in activePassengers)
                {
                    occupants += passenger.Seats;
                }

                // Is segment ka per-person kharcha
                decimal costPerPerson =
                    segmentCost / occupants;

                foreach (var passenger in activePassengers)
                {
                    decimal contribution =
                        costPerPerson * passenger.Seats;

                    var amount = amounts[passenger.TripPlanId];
                    decimal previousRoundedAmount =
                        FloorMoney(amount.SharedJourneyAmount);

                    // Full precision mein amount accumulate karna
                    amount.SharedJourneyAmount += contribution;

                    // Is segment ka rounded contribution
                    decimal segmentContribution =
                        FloorMoney(amount.SharedJourneyAmount) -
                        previousRoundedAmount;

                    amount.Segments.Add(new CostSegmentDto
                        {
                            StartKm = start,

                            EndKm = end,

                            DistanceKm =
                                segmentDistance,

                            TotalOccupants =
                                occupants,

                            RiderSeats =
                                passenger.Seats,

                            SegmentCost =
                                Money(segmentCost),

                        Contribution = segmentContribution
                    }
                    );
                }
            }


            // ==========================================
            // ELIGIBLE DETOUR COST DISTRIBUTION
            // ==========================================

            decimal totalSeatKilometres = 0;

            foreach (var passenger in passengers)
            {
                decimal sharedDistance =
                    passenger.DropoffRouteKm -
                    passenger.PickupRouteKm;

                totalSeatKilometres +=
                    sharedDistance * passenger.Seats;
            }

            foreach (var passenger in passengers)
            {
                var amount =
                    amounts[passenger.TripPlanId];

                decimal seatKilometres =
                    amount.SharedDistanceKm *
                    passenger.Seats;

                // Detour cost ko passenger seat-KM
                // ke proportion mein divide karna
                if (totalSeatKilometres > 0)
                {
                    amount.EligibleDetourAmount =
                        FloorMoney(
                            eligibleDetourCost *
                            seatKilometres /
                            totalSeatKilometres
                        );
                }

                // Rider ka base contribution round down karna
                amount.SharedJourneyAmount =
                    FloorMoney(
                        amount.SharedJourneyAmount
                    );

                // Initial FYP mein platform fee zero
                amount.PlatformFeeAmount = 0;

                decimal calculatedAmount =
                    amount.SharedJourneyAmount +
                    amount.EligibleDetourAmount;

                // Rider ka agreed maximum respect karna
                if (passenger.MaximumPayableAmount.HasValue)
                {
                    decimal maximum =
                        FloorMoney(
                            passenger.MaximumPayableAmount.Value
                        );

                    if (calculatedAmount > maximum)
                    {
                        amount.CapAdjustmentAmount =
                            calculatedAmount - maximum;

                        calculatedAmount = maximum;
                    }
                }

                amount.PayableAmount =
                    calculatedAmount;

                result.Passengers.Add(amount);
            }

            // Driver baqi journey cost cover karega
            decimal passengerTotal =
                result.Passengers.Sum(
                    p => p.PayableAmount
                );

            result.DriverContribution =
                result.TotalJourneyCost -
                passengerTotal;

            return result;
        }


        // Amount ko two decimal places mein round karna
        private static decimal Money(decimal amount)
        {
            return Math.Round(
                amount,
                2,
                MidpointRounding.AwayFromZero
            );
        }


        // Rounding ki wajah se rider ko extra charge nahi karna
        private static decimal FloorMoney(decimal amount)
        {
            return Math.Floor(amount * 100) / 100;
        }
    }
}