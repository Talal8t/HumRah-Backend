using fyp_Humrah.Models;

namespace fyp_Humrah.Services.RideManagement.RideLifecycle;

internal static class RideLifecyclePolicy
{
    internal const string Published = "Published";
    internal const string InProgress = "InProgress";
    internal const string Confirmed = "Confirmed";
    internal const string PickupArrived = "PickupArrived";
    internal const string Onboard = "Onboard";
    internal const string Completed = "Completed";
    internal const string Cancelled = "Cancelled";

    internal static string EventType(RideLifecycleAction action) => action switch
    {
        RideLifecycleAction.Start => "RideStarted",
        RideLifecycleAction.Arrive => "PickupArrived",
        RideLifecycleAction.Board => "RiderBoarded",
        RideLifecycleAction.Dropoff => "RiderDroppedOff",
        RideLifecycleAction.Complete => "RideCompleted",
        _ => throw new ArgumentOutOfRangeException(nameof(action))
    };

    internal static bool RequiresBooking(RideLifecycleAction action) =>
        action is RideLifecycleAction.Arrive or RideLifecycleAction.Board or RideLifecycleAction.Dropoff;

    internal static string? BookingConflict(RideShare ride, RideBooking booking, RideLifecycleAction action)
    {
        if (ride.RideStatus != InProgress)
            return "ride_not_active";

        return action switch
        {
            RideLifecycleAction.Arrive when booking.BookingStatus == Confirmed && booking.PickupTime is null => null,
            RideLifecycleAction.Board when booking.BookingStatus == PickupArrived && booking.PickupTime is null => null,
            RideLifecycleAction.Dropoff when booking.BookingStatus == Onboard &&
                booking.PickupTime.HasValue && booking.DropoffTime is null => null,
            _ => "invalid_booking_transition"
        };
    }

    internal static bool IsTerminal(RideBooking booking) =>
        booking.BookingStatus == Cancelled || booking.BookingStatus == Completed &&
        booking.PickupTime.HasValue && booking.DropoffTime >= booking.PickupTime;
}
