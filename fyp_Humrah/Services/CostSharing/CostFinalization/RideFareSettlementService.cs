using fyp_Humrah.Data;
using fyp_Humrah.Models;
using fyp_Humrah.DTOs.CostSharing;

using fyp_Humrah.Services.CostSharing.CostAllocation;
using fyp_Humrah.Services.RideManagement.DriverRide;

using Microsoft.EntityFrameworkCore;

using RequestEntity = fyp_Humrah.Models.RideRequest;

namespace fyp_Humrah.Services.CostSharing.CostFinalization
{
    public class RideFareSettlementService
    {
        private readonly customDbContext _db;

        private readonly ICostAllocationService _allocation;

        private readonly ICostFinalizationService _cost;

        public RideFareSettlementService(
            customDbContext db,
            ICostAllocationService allocation,
            ICostFinalizationService cost)
        {
            _db = db;

            _allocation = allocation;

            _cost = cost;
        }


        // ==========================================
        // 1. RECALCULATE OR FINALIZE JOURNEY FARES
        // ==========================================

        public async Task SettleAsync(
            RideShare ride,
            bool finalize)
        {
            // Fare operation transaction ke andar honi chahiye
            if (_db.Database.CurrentTransaction == null)
            {
                throw new InvalidOperationException(
                    "Fare settlement requires a transaction."
                );
            }

            // Original journey cost validate karna
            if (!ride.RouteDistanceKm.HasValue ||
                ride.RouteDistanceKm.Value <= 0 ||
                !ride.JourneyCost.HasValue ||
                ride.JourneyCost.Value < 0)
            {
                throw new RideOperationException(
                    409,
                    "Journey cost information is invalid."
                );
            }

            // Ride ki relevant bookings retrieve karna
            var bookings = await _db.Set<RideBooking>()
                .AsNoTracking()
                .Where(b =>
                    b.RideShareId == ride.RideShareId &&

                    (
                        b.BookingStatus == "Confirmed" ||
                        b.BookingStatus == "Arrived" ||
                        b.BookingStatus == "PickedUp" ||
                        b.BookingStatus == "Completed"
                    )
                )
                .ToListAsync();

            List<PassengerCostInputDto> passengers =
                new List<PassengerCostInputDto>();

            Dictionary<int, int> requestIds =
                new Dictionary<int, int>();

            foreach (var booking in bookings)
            {
                // Final settlement mein sirf completed riders
                if (finalize &&
                    booking.BookingStatus != "Completed")
                {
                    throw new RideOperationException(
                        409,
                        "All active passengers must finish their journey."
                    );
                }

                // Completed booking ke actual times available hon
                if (booking.BookingStatus == "Completed" &&
                    (!booking.PickupTime.HasValue ||
                     !booking.DropoffTime.HasValue ||
                     booking.DropoffTime.Value <
                        booking.PickupTime.Value))
                {
                    throw new RideOperationException(
                        409,
                        "Completed booking has invalid travel times."
                    );
                }

                var request =
                    await _db.Set<RequestEntity>()
                        .AsNoTracking()
                        .FirstOrDefaultAsync(r =>
                            r.RequestId == booking.RequestId &&
                            r.RideShareId == ride.RideShareId &&
                            r.RiderUserId == booking.RiderUserId &&
                            r.RequestStatus == "Accepted"
                        );

                if (request == null ||
                    !request.TripPlanId.HasValue ||
                    !request.PickupRouteKm.HasValue ||
                    !request.DropoffRouteKm.HasValue)
                {
                    throw new RideOperationException(
                        409,
                        "Passenger route information is invalid."
                    );
                }

                // Booking ki original allocated seats count karna
                int allocatedSeats =
                    await _db.Set<RideSeat>()
                        .CountAsync(s =>
                            s.RideShareId == ride.RideShareId &&
                            s.BookingId == booking.BookingId
                        );

                if (allocatedSeats <= 0 ||
                    allocatedSeats != request.RequestedSeats)
                {
                    throw new RideOperationException(
                        409,
                        "Passenger seat allocation is invalid."
                    );
                }

                var calculation =
                    await _db.Set<RideCostCalculation>()
                        .AsNoTracking()
                        .SingleOrDefaultAsync(c =>
                            c.RequestId == request.RequestId
                        );

                if (calculation == null ||
                    calculation.CalculationStatus != "Locked" ||
                    !calculation.LockedAmount.HasValue ||
                    !calculation.MaximumAcceptedAmount.HasValue)
                {
                    throw new RideOperationException(
                        409,
                        "Passenger fare is not locked."
                    );
                }

                // Locked fare aur accepted maximum dono protect karna
                decimal maximum = Math.Min(
                    calculation.LockedAmount.Value,
                    calculation.MaximumAcceptedAmount.Value
                );

                passengers.Add(
                    new PassengerCostInputDto
                    {
                        TripPlanId =
                            request.TripPlanId.Value,

                        PickupRouteKm =
                            request.PickupRouteKm.Value,

                        DropoffRouteKm =
                            request.DropoffRouteKm.Value,

                        Seats = allocatedSeats,

                        MaximumPayableAmount = maximum
                    }
                );

                // Trip plan duplicate nahi hona chahiye
                if (!requestIds.TryAdd(
                    request.TripPlanId.Value,
                    request.RequestId))
                {
                    throw new RideOperationException(
                        409,
                        "Duplicate passenger trip plan."
                    );
                }
            }

            // Agar koi passenger nahi hai toh fare settle nahi karna
            if (passengers.Count == 0)
            {
                return;
            }

            // Verified actual detour abhi available nahi hai
            // Is liye extra detour rider ko charge nahi karna
            decimal additionalKm = 0;

            decimal eligibleDetourKm = 0;

            var allocation = _allocation.Allocate(
                ride.RouteDistanceKm.Value,
                ride.JourneyCost.Value,
                additionalKm,
                eligibleDetourKm,
                passengers
            );

            foreach (var passenger in allocation.Passengers)
            {
                int requestId =
                    requestIds[passenger.TripPlanId];

                if (finalize)
                {
                    // Ride complete hone par final fare save karna
                    await _cost.FinalizeAsync(
                        requestId,
                        passenger
                    );
                }
                else
                {
                    // Passenger change hone par current fare update
                    await _cost.RecalculateCurrentAsync(
                        requestId,
                        passenger
                    );
                }
            }

            // SaveChanges parent lifecycle service karegi
        }
    }
}