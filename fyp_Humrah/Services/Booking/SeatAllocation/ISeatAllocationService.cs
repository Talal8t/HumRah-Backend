namespace fyp_Humrah.Services.Booking.SeatAllocation
{
    public interface ISeatAllocationService
    {
        // Ride mein available seats count karna
        Task<int> GetAvailableSeatsAsync(int rideId);

        // Booking ko seats allocate karna
        Task<List<int>> AllocateAsync(
            int rideId,
            int bookingId,
            int requiredSeats
        );

        // Cancelled booking ki seats release karna
        Task ReleaseAsync(
            int rideId,
            int bookingId
        );
    }
}