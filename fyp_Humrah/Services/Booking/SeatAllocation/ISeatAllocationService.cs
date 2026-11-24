namespace fyp_Humrah.Services.Booking.SeatAllocation;

public interface ISeatAllocationService
{
    IReadOnlyList<int> SelectSeats(IReadOnlyCollection<int> availableSeatNumbers, int requestedSeats,
        IReadOnlyList<int>? preferredSeatNumbers = null);
}
