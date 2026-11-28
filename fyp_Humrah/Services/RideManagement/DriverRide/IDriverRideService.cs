using fyp_Humrah.DTOs.DriverRide;

namespace fyp_Humrah.Services.RideManagement.DriverRide
{
    public interface IDriverRideService
    {
        // Driver ki new ride publish karna
        Task<DriverRideResponseDto> PublishRideAsync(
            int userId,
            PublishRideRequestDto request
        );

        // Driver ki tamam rides hasil karna
        Task<List<DriverRideResponseDto>> GetMyRidesAsync(
            int userId
        );

        // Kisi specific ride ki details hasil karna
        Task<DriverRideResponseDto?> GetRideByIdAsync(
            int userId,
            int rideId
        );

        // Existing ride ko update karna
        Task<DriverRideResponseDto?> UpdateRideAsync(
            int userId,
            int rideId,
            PublishRideRequestDto request,
            byte[] rowVersion
        );

        // Existing ride cancel karna
        Task<bool> CancelRideAsync(
            int userId,
            int rideId,
            byte[] rowVersion
        );
    }
}