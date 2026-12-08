using fyp_Humrah.DTOs.RideLifecycle;

namespace fyp_Humrah.Services.RideManagement.RideLifecycle
{
    public interface IRideLifecycleService
    {
        // Existing worker se server UTC ke mutabiq unstarted rides expire karna.
        Task ExpireUnstartedAsync(CancellationToken ct = default);

        // Ride start karna
        Task StartAsync(
            int userId,
            int rideId
        );

        // Passenger ke pickup point par pohanchna
        Task ArriveAsync(
            int userId,
            int rideId,
            int bookingId
        );

        // Passenger ko gaari mein board karwana
        Task PickupAsync(
            int userId,
            int rideId,
            int bookingId
        );

        // Passenger ko destination par drop karna
        Task DropoffAsync(
            int userId,
            int rideId,
            int bookingId
        );

        // Passenger ka no-show record karna
        Task NoShowAsync(
            int userId,
            int rideId,
            int bookingId
        );

        // Complete driver ride finish karna
        Task CompleteAsync(
            int userId,
            int rideId
        );

        // Puri scheduled ya instant ride cancel karna
        Task CancelAsync(
            int userId,
            int rideId,
            byte[] rowVersion
        );

        // Authorized user ko journey status dena
        Task<RideLifecycleDto> GetAsync(
            int userId,
            int rideId
        );


        // ==========================================
        // CENTRAL LIFECYCLE OPERATIONS
        // ==========================================

        // Journey ki current state retrieve karna
        Task<RideLifecycleDto> GetStateAsync(
            int userId,
            int rideId
        );

        // Ride ke start, complete aur cancel actions
        Task<RideLifecycleDto> ChangeRideAsync(
            int userId,
            int rideId,
            string action,
            byte[]? expectedVersion = null
        );

        // Individual passenger ke lifecycle actions
        Task<RideLifecycleDto> ChangePassengerAsync(
            int userId,
            int rideId,
            int bookingId,
            string action
        );
    }
}