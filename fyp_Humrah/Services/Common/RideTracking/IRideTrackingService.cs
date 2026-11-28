using fyp_Humrah.DTOs.RideTracking;

namespace fyp_Humrah.Services.Common.RideTracking
{
    public interface IRideTrackingService
    {
        // User ki location sharing enable ya disable karna
        Task<ParticipantLocationDto> SetSharingAsync(
            int userId,
            int rideId,
            LocationSharingDto request
        );

        // User ki latest GPS location receive karna
        Task<ParticipantLocationDto> UpdateLocationAsync(
            int userId,
            int rideId,
            LocationUpdateDto request
        );

        // Authorized live locations retrieve karna
        Task<RideTrackingDto> GetTrackingAsync(
            int userId,
            int rideId
        );
    }
}
