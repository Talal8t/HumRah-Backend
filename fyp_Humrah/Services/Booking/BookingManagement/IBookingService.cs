using fyp_Humrah.DTOs.Booking;

namespace fyp_Humrah.Services.Booking.BookingManagement
{
    public interface IBookingService
    {
        // Pending request accept karke booking create karna
        Task<BookingResponseDto> AcceptRequestAsync(
            int userId,
            int requestId,
            AcceptBookingDto input,
            CancellationToken cancellationToken = default
        );

        // User ki tamam bookings retrieve karna
        Task<List<BookingResponseDto>> GetMyBookingsAsync(
            int userId
        );

        // Specific authorized booking retrieve karna
        Task<BookingResponseDto> GetByIdAsync(
            int userId,
            int bookingId
        );

        // Confirmed booking cancel karna
        Task CancelAsync(
            int userId,
            int bookingId
        );
    }
}