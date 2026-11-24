namespace fyp_Humrah.Services.Booking.BookingManagement;

public sealed record AcceptedBooking(int BookingId, int RequestId, int RideId, decimal LockedFare,
    IReadOnlyList<int> SeatNumbers);
public sealed record BookingAcceptanceResult(AcceptedBooking? Booking, int Status, string? Error = null);

public sealed record BookingCancellation(int BookingId, int RideId, string Status);
public sealed record BookingCancellationResult(BookingCancellation? Booking, int Status, string? Error = null);

public interface IBookingService
{
    Task<BookingCancellationResult> CancelAsync(int rideId, int bookingId, int userId, CancellationToken cancellationToken);
    Task<BookingAcceptanceResult> AcceptAsync(int rideId, int requestId, int driverId, CancellationToken cancellationToken);
}
