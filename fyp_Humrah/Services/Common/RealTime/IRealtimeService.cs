namespace fyp_Humrah.Services.Common.RealTime
{
    public interface IRealtimeService
    {
        // Request sender aur receiver ko list refresh ka signal.
        Task RequestChangedAsync(int requestId);

        // Booking se affected riders aur doosri requests ko refresh.
        Task BookingChangedAsync(int bookingId);

        // Ride lifecycle change; booking ID ho toh us passenger
        // aur driver ke saath affected fare owners ko signal dena.
        // Null poori ride ka change hai.
        Task LifecycleChangedAsync(int rideId, int? bookingId = null);

        // Driver GPS change: active riders; rider GPS: driver + owner.
        Task TrackingChangedAsync(int rideId, int? bookingId);

        // Updated ETA relevant waiting riders ko batana.
        Task PickupEtaChangedAsync(int rideId);

        // Navigation private hai; sirf driver ko signal dena.
        Task NavigationChangedAsync(int rideId);

        // Server-side only: future notifications/chat ki inbox hint.
        // Caller ko recipient ID DB ownership se derive karni hogi.
        Task UserChangedAsync(int userId, string resource);
    }
}
