namespace fyp_Humrah.Services.RideManagement.RideLifecycle;

public enum RideLifecycleAction { Start, Arrive, Board, Dropoff, Complete }

public sealed record RideLifecycleTransition(int RideId, int? BookingId, string RideStatus,
    string? BookingStatus, string EventType, DateTimeOffset OccurredAt);

public sealed record RideLifecycleResult(RideLifecycleTransition? Transition, int Status, string? Error = null);

public interface IRideLifecycleService
{
    Task<RideLifecycleResult> ApplyAsync(int rideId, int? bookingId, int driverId,
        RideLifecycleAction action, CancellationToken cancellationToken);
}
