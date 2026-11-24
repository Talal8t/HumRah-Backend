namespace fyp_Humrah.Services.Booking.SeatAllocation;

public sealed class SeatAllocationService : ISeatAllocationService
{
    public IReadOnlyList<int> SelectSeats(IReadOnlyCollection<int> availableSeatNumbers, int requestedSeats,
        IReadOnlyList<int>? preferredSeatNumbers = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(requestedSeats);

        var available = availableSeatNumbers.ToHashSet();
        if (available.Count != availableSeatNumbers.Count || available.Any(number => number <= 0))
            throw new ArgumentException("Seat inventory must contain distinct positive numbers.", nameof(availableSeatNumbers));

        if (available.Count < requestedSeats)
            return [];

        var preferred = preferredSeatNumbers ?? [];
        if (preferred.Count > requestedSeats || preferred.Distinct().Count() != preferred.Count ||
            preferred.Any(number => number <= 0))
        {
            throw new ArgumentException("Seat preferences must be distinct positive numbers.", nameof(preferredSeatNumbers));
        }

        // Yeh list transaction ke andar dobara parhi hui khaali seats se banao.
        // Pending request seat reserve nahi karti aur accepted seat puri ride ke liye band hai.
        return preferred.Where(available.Contains)
            .Concat(available.Except(preferred).Order())
            .Take(requestedSeats)
            .ToArray();
    }
}
