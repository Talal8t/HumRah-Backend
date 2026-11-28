using fyp_Humrah.DTOs.RideRequest;
using fyp_Humrah.DTOs.Matching;

namespace fyp_Humrah.Services.Booking.RideRequest
{
    public interface IRideRequestService
    {
        // New request ya invitation create karna
        Task<RideRequestResponseDto> CreateAsync(
            int userId,
            CreateRideRequestDto request,
            CancellationToken cancellationToken = default
        );

        // Incoming aur outgoing requests retrieve karna
        Task<List<RideRequestResponseDto>> GetMyRequestsAsync(
            int userId
        );

        // Specific request retrieve karna
        Task<RideRequestResponseDto> GetByIdAsync(
            int userId,
            int requestId
        );

        // Acceptance se pehle fresh matching aur fare preview
        Task<RideMatchDto> PreviewAsync(
            int userId,
            int requestId,
            CancellationToken cancellationToken = default
        );

        // Receiver request reject kar sakta hai
        Task RejectAsync(
            int userId,
            int requestId
        );

        // Sender apni pending request withdraw kar sakta hai
        Task CancelAsync(
            int userId,
            int requestId
        );
    }
}