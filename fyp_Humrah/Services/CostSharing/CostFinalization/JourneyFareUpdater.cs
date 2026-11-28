using fyp_Humrah.Data;
using fyp_Humrah.Models;
using fyp_Humrah.DTOs.CostSharing;

using fyp_Humrah.Services.CostSharing.CostAllocation;
using fyp_Humrah.Services.RideManagement.DriverRide;

using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Services.CostSharing.CostFinalization
{
    public class JourneyFareUpdater
    {
        private readonly customDbContext _db;
        private readonly ICostAllocationService _allocation;
        private readonly ICostFinalizationService _cost;

        public JourneyFareUpdater(
            customDbContext db,
            ICostAllocationService allocation,
            ICostFinalizationService cost)
        {
            _db = db;
            _allocation = allocation;
            _cost = cost;
        }

        public async Task UpdateAsync(
            RideShare ride,
            bool finalize)
        {
            // Parent transaction ke andar calculation karna
            if (_db.Database.CurrentTransaction == null)
            {
                throw new InvalidOperationException(
                    "Active transaction required."
                );
            }

            if (!ride.RouteDistanceKm.HasValue ||
                ride.RouteDistanceKm.Value <= 0 ||
                !ride.JourneyCost.HasValue)
            {
                throw new RideOperationException(
                    409,
                    "Journey cost information is missing."
                );
            }

            // Cancelled aur no-show passengers exclude karna
            var bookings = await _db.Set<RideBooking>()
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
                if (finalize &&
                    booking.BookingStatus != "Completed")
                {
                    throw new RideOperationException(
                        409,
                        "Some passengers have not completed their journey."
                    );
                }

                var request = await _db.Set<RideRequest>()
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
                        "Invalid passenger journey."
                    );
                }

                // Actual allocated seat count
                int seats = await _db.Set<RideSeat>()
                    .CountAsync(s =>
                        s.RideShareId == ride.RideShareId &&
                        s.BookingId == booking.BookingId
                    );

                if (seats <= 0 ||
                    seats != request.RequestedSeats)
                {
                    throw new RideOperationException(
                        409,
                        "Invalid passenger seat allocation."
                    );
                }

                passengers.Add(new PassengerCostInputDto
                {
                    TripPlanId = request.TripPlanId.Value,
                    PickupRouteKm = request.PickupRouteKm.Value,
                    DropoffRouteKm = request.DropoffRouteKm.Value,
                    Seats = seats
                });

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

            // Abhi verified actual detour data available nahi
            // Is liye extra detour charge nahi karna
            var result = _allocation.Allocate(
                ride.RouteDistanceKm.Value,
                ride.JourneyCost.Value,
                0,
                0,
                passengers
            );

            foreach (var passenger in result.Passengers)
            {
                int requestId =
                    requestIds[passenger.TripPlanId];

                if (finalize)
                {
                    // Ride completion par final amount
                    await _cost.FinalizeAsync(
                        requestId,
                        passenger
                    );
                }
                else
                {
                    // Occupancy change par current amount
                    await _cost.RecalculateCurrentAsync(
                        requestId,
                        passenger
                    );
                }
            }
        }
    }
}