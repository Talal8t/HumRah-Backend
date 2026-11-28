using fyp_Humrah.DTOs.RideTracking;

namespace fyp_Humrah.Services.Common.RideTracking
{
    public interface IPickupEtaService
    {
        // Driver latest ETA calculate karwaye ga
        Task<PickupEtaDto> RefreshAsync(
            int userId, int rideId,
            CancellationToken cancellationToken = default);

        // Authorized participant latest prediction dekh sakta hai
        Task<PickupEtaDto> GetAsync(int userId, int rideId);

        // Driver intermediate stop complete karega
        Task<PickupEtaDto> CompleteDriverStopAsync(
            int userId, int rideId, int stopId);
    }
}
