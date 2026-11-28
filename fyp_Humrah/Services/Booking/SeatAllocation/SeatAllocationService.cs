using fyp_Humrah.Data;
using fyp_Humrah.Models;
using fyp_Humrah.Services.RideManagement.DriverRide;

using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Services.Booking.SeatAllocation
{
    public class SeatAllocationService: ISeatAllocationService
    {
        private readonly customDbContext _db;

        public SeatAllocationService(customDbContext db)
        {
            _db = db;
        }


        // 1. AVAILABLE SEATS COUNT

        public async Task<int> GetAvailableSeatsAsync(
            int rideId)
        {
            return await _db.Set<RideSeat>()
                .CountAsync(s =>
                    s.RideShareId == rideId &&
                    s.BookingId == null
                );
        }


        // 2. ALLOCATE SEATS

        public async Task<List<int>> AllocateAsync(
            int rideId,
            int bookingId,
            int requiredSeats)
        {
            // Booking transaction ke baghair
            // seat allocate nahi karni
            EnsureTransaction();

            if (requiredSeats <= 0)
            {
                throw new RideOperationException(
                    400,
                    "Required seats must be positive."
                );
            }

            // Check karna ke booking isi ride ki hai
            bool validBooking =
                await _db.Set<RideBooking>()
                    .AnyAsync(b =>
                        b.BookingId == bookingId &&
                        b.RideShareId == rideId &&
                        b.BookingStatus == "Confirmed"
                    );

            if (!validBooking)
            {
                throw new RideOperationException(
                    409,
                    "Invalid booking."
                );
            }

            // Same booking ko dobara allocate nahi karna
            bool alreadyAllocated =
                await _db.Set<RideSeat>()
                    .AnyAsync(s =>
                        s.BookingId == bookingId
                    );

            if (alreadyAllocated)
            {
                throw new RideOperationException(
                    409,
                    "Seats already allocated."
                );
            }

            // Available seats sequence mein retrieve karna
            var seats = await _db.Set<RideSeat>()
                .Where(s =>
                    s.RideShareId == rideId &&
                    s.BookingId == null &&
                    s.SeatNumber > 0
                )
                .OrderBy(s => s.SeatNumber)
                .ThenBy(s => s.RideSeatId)
                .Take(requiredSeats)
                .ToListAsync();

            // Required quantity available honi chahiye
            if (seats.Count < requiredSeats)
            {
                throw new RideOperationException(
                    409,
                    "Not enough available seats."
                );
            }

            List<int> seatNumbers = new List<int>();

            foreach (var seat in seats)
            {
                // Booking ID assign karna
                seat.BookingId = bookingId;

                seatNumbers.Add(
                    seat.SeatNumber!.Value
                );
            }

            // SaveChanges booking service karegi
            return seatNumbers;
        }


        // 3. RELEASE SEATS

        public async Task ReleaseAsync(
            int rideId,
            int bookingId)
        {
            EnsureTransaction();

            var seats = await _db.Set<RideSeat>()
                .Where(s =>
                    s.RideShareId == rideId &&
                    s.BookingId == bookingId
                )
                .ToListAsync();

            foreach (var seat in seats)
            {
                // Booking remove karne se seat available ho jayegi
                seat.BookingId = null;
            }
        }


        // 4. TRANSACTION CHECK

        private void EnsureTransaction()
        {
            if (_db.Database.CurrentTransaction == null)
            {
                throw new InvalidOperationException(
                    "Seat allocation requires an active transaction."
                );
            }
        }
    }
}