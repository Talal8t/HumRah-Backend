using fyp_Humrah.Data;
using fyp_Humrah.Models;
using fyp_Humrah.Services.Matching.RouteMatching;
using Microsoft.EntityFrameworkCore;
using static fyp_Humrah.Services.RideManagement.RideLifecycle.RideLifecyclePolicy;

namespace fyp_Humrah.Services.RideManagement.RideLifecycle;

public sealed class RideLifecycleService(customDbContext db) : IRideLifecycleService
{
    public async Task<RideLifecycleResult> ApplyAsync(int rideId, int? bookingId, int driverId,
        RideLifecycleAction action, CancellationToken cancellationToken)
    {
        if (rideId <= 0 || driverId <= 0 || RequiresBooking(action) != bookingId.HasValue || bookingId is <= 0)
            return new(null, 400, "invalid_lifecycle_target");

        var eventType = EventType(action);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        // Booking aur lifecycle changes wahi parent ride lock share karte hain.
        var claimed = await db.RideShares.Where(ride => ride.RideShareId == rideId && ride.DriverUserId == driverId)
            .ExecuteUpdateAsync(change => change.SetProperty(ride => ride.RideStatus, ride => ride.RideStatus),
                cancellationToken);
        if (claimed != 1)
            return new(null, 404, "ride_not_found");

        var ride = await db.RideShares.SingleAsync(item => item.RideShareId == rideId, cancellationToken);
        RideBooking? booking = null;
        if (bookingId.HasValue)
        {
            booking = await db.RideBookings.SingleOrDefaultAsync(item => item.BookingId == bookingId &&
                item.RideShareId == rideId, cancellationToken);
            if (booking is null)
                return new(null, 404, "booking_not_found");
        }

        var existing = await db.RideEvents.AsNoTracking().Where(item => item.RideShareId == rideId &&
            item.BookingId == bookingId && item.EventType == eventType)
            .OrderBy(item => item.EventId).Select(item => item.OccurredAt).FirstOrDefaultAsync(cancellationToken);
        if (existing is { } occurred)
            return Success(ride, booking, eventType, occurred);

        var now = DateTime.UtcNow;
        var conflict = booking is null
            ? await RideConflictAsync(ride, action, now, cancellationToken)
            : BookingConflict(ride, booking, action);
        if (conflict is not null)
            return new(null, 409, conflict);

        switch (action)
        {
            case RideLifecycleAction.Start:
                ride.RideStatus = InProgress;
                break;
            case RideLifecycleAction.Arrive:
                booking!.BookingStatus = PickupArrived;
                break;
            case RideLifecycleAction.Board:
                booking!.BookingStatus = Onboard;
                booking.PickupTime = now;
                break;
            case RideLifecycleAction.Dropoff:
                // Seat aur locked fare ko ride history ke liye preserve karo.
                booking!.BookingStatus = Completed;
                booking.DropoffTime = now;
                break;
            case RideLifecycleAction.Complete:
                ride.RideStatus = Completed;
                await db.RideLiveStatuses.Where(row => row.RideShareId == rideId && row.BookingId == null &&
                    row.UserId == driverId && row.ParticipantRole == "Driver" && row.TrackingEndedAt == null)
                    .ExecuteUpdateAsync(update => update.SetProperty(row => row.TrackingEndedAt, now)
                        .SetProperty(row => row.LocationSharingEnabled, false), cancellationToken);
                break;
        }

        // ERD mein start, arrival aur ride completion ke timestamps RideEvent mein rakho.
        db.RideEvents.Add(new RideEvent
        {
            RideShareId = rideId, BookingId = bookingId, UserId = driverId,
            EventType = eventType, OccurredAt = now
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Success(ride, booking, eventType, now);
    }

    private async Task<string?> RideConflictAsync(RideShare ride, RideLifecycleAction action, DateTime now,
        CancellationToken cancellationToken)
    {
        var bookings = db.RideBookings.AsNoTracking().Where(booking => booking.RideShareId == ride.RideShareId);
        if (action == RideLifecycleAction.Complete)
        {
            if (ride.RideStatus != InProgress)
                return "ride_not_active";

            var current = await bookings.ToListAsync(cancellationToken);
            return current.All(IsTerminal) ? null : "unfinished_bookings";
        }

        if (ride.RideStatus != Published || ride.DepartureTime is not { } departure || departure > now)
            return "ride_not_startable";

        if (ride.RouteDistanceKm is not > 0 || !RouteMatchingService.HasUsableGeometry(ride.RouteGeometryJson))
            return "ride_itinerary_invalid";

        var stops = await db.Stopovers.AsNoTracking().Where(stop => stop.RideShareId == ride.RideShareId)
            .ToListAsync(cancellationToken);
        if (stops.Any(stop => stop.StopOrder is not > 0) ||
            stops.Select(stop => stop.StopOrder).Distinct().Count() != stops.Count)
            return "ride_itinerary_invalid";

        var active = await bookings.Where(booking => booking.BookingStatus == null || booking.BookingStatus != Cancelled)
            .Include(booking => booking.RideSeats).ToListAsync(cancellationToken);
        foreach (var booking in active)
        {
            var pair = stops.Where(stop => stop.BookingId == booking.BookingId).OrderBy(stop => stop.StopOrder).ToArray();
            if (booking.BookingStatus != Confirmed || booking.PickupTime.HasValue ||
                !booking.RideSeats.Any(seat => seat.SeatNumber is > 0 && seat.RideShareId == ride.RideShareId) ||
                pair is not [{ StopType: "Pickup" }, { StopType: "Dropoff" }])
                return "ride_itinerary_invalid";
        }

        return null;
    }

    private static RideLifecycleResult Success(RideShare ride, RideBooking? booking, string eventType, DateTime occurred) =>
        new(new(ride.RideShareId, booking?.BookingId, ride.RideStatus!, booking?.BookingStatus, eventType,
            new DateTimeOffset(DateTime.SpecifyKind(occurred, DateTimeKind.Utc))), 200);
}
