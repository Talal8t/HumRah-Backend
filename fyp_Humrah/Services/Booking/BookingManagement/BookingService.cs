using System.Text.Json;
using fyp_Humrah.Data;
using fyp_Humrah.Models;
using fyp_Humrah.Services.Booking.SeatAllocation;
using fyp_Humrah.Services.Routing;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Services.Booking.BookingManagement;

public sealed class BookingService(customDbContext db, RequestItineraryPreviewService previews,
    ISeatAllocationService seats) : IBookingService
{
    public async Task<BookingAcceptanceResult> AcceptAsync(int rideId, int requestId, int driverId,
        CancellationToken cancellationToken)
    {
        var request = await db.RideRequests.AsNoTracking().SingleOrDefaultAsync(item =>
            item.RequestId == requestId && item.RideShareId == rideId && item.RideShare.DriverUserId == driverId,
            cancellationToken);
        if (request is null)
            return new(null, 404, "request_not_found");

        if (request.RequestStatus == "Accepted")
            return await ReadAcceptedAsync(rideId, requestId, cancellationToken);
        if (request.RequestStatus != "Pending")
            return new(null, 409, "request_not_pending");

        var hasApproval = await db.RideCostCalculations.AnyAsync(cost => cost.RequestId == requestId &&
            cost.CalculationStatus == "RiderApproved", cancellationToken);
        if (!hasApproval)
            return new(null, 409, "fare_approval_required");

        // OSRM ko transaction se pehle call karo. Version check transaction mein dobara hota hai.
        var result = await previews.PreviewCoreAsync(rideId, requestId, driverId, false, cancellationToken,
            calculateFare: true);
        if (result.Preview is not { } preview || result.Itinerary is not { } itinerary || result.Fare is not { } fare)
            return new(null, result.Status, result.Error);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var version = Convert.FromBase64String(preview.RideVersion);
        var claimed = await db.RideShares.Where(ride => ride.RideShareId == rideId && ride.DriverUserId == driverId &&
            ride.RowVersion == version && ride.RideStatus == "Published" && ride.DepartureTime > DateTime.UtcNow)
            .ExecuteUpdateAsync(update => update.SetProperty(ride => ride.RideStatus, ride => ride.RideStatus),
                cancellationToken);
        if (claimed != 1)
        {
            await transaction.RollbackAsync(cancellationToken);
            return await db.RideRequests.AnyAsync(item => item.RequestId == requestId && item.RideShareId == rideId &&
                item.RideShare.DriverUserId == driverId && item.RequestStatus == "Accepted", cancellationToken)
                ? await ReadAcceptedAsync(rideId, requestId, cancellationToken)
                : new(null, 409, "preview_again");
        }

        var ride = await db.RideShares.Include(item => item.Stopovers).Include(item => item.RideSeats)
            .AsSplitQuery().SingleAsync(item => item.RideShareId == rideId, cancellationToken);
        var pending = await db.RideRequests.SingleAsync(item => item.RequestId == requestId &&
            item.RideShareId == rideId, cancellationToken);
        if (pending.RequestStatus != "Pending" || pending.RiderUserId is not > 0 || pending.RequestedSeats is not > 0)
            return new(null, 409, "request_not_pending");

        var approvals = await db.RideCostCalculations.Where(cost => cost.RequestId == requestId &&
            cost.CalculationStatus == "RiderApproved").Take(2).ToListAsync(cancellationToken);
        if (approvals.Count != 1 || approvals[0].MaximumAcceptedAmount is not >= 0)
            return new(null, 409, "fare_approval_required");

        var approval = approvals[0];
        if (!MatchesApprovedRoute(approval.SegmentBreakdownJson, preview.RouteId))
            return new(null, 409, "approved_route_changed");

        var inventory = ride.RideSeats.Where(seat => seat.SeatNumber is > 0)
            .GroupBy(seat => seat.SeatNumber!.Value).Where(group => group.Count() == 1 &&
                group.Single().BookingId is null).ToDictionary(group => group.Key, group => group.Single());
        // Sirf locked ride ki current free seat inventory allocate karo.
        var selected = seats.SelectSeats(inventory.Keys, pending.RequestedSeats.Value);
        if (selected.Count == 0)
            return new(null, 409, "seats_unavailable");

        var luggageByBooking = await db.RideBookings.Where(booking => booking.RideShareId == rideId &&
            booking.RideSeats.Any()).Select(booking => booking.RideRequest!.LuggageBags).ToListAsync(cancellationToken);
        if (luggageByBooking.Sum(bags => bags ?? 0) + (pending.LuggageBags ?? 0) > (ride.LuggageCapacity ?? 0))
            return new(null, 409, "luggage_capacity_unavailable");

        var now = DateTime.UtcNow;
        var booking = new RideBooking
        {
            RideRequest = pending, RequestId = requestId, RideShareId = rideId, RiderUserId = pending.RiderUserId,
            BookingStatus = "Confirmed", ConfirmedAt = now, ScheduledPickupAt = preview.PickupAt.UtcDateTime
        };
        db.RideBookings.Add(booking);
        foreach (var number in selected)
            inventory[number].RideBooking = booking;

        var savedStops = ride.Stopovers.OrderBy(stop => stop.StopOrder).ToArray();
        var previousDistance = ride.RouteDistanceKm!.Value;
        var newDistance = Math.Round((decimal)itinerary.Route.DistanceMeters / 1000m, 3);
        var extraDistance = Math.Max(0, newDistance - previousDistance);
        var remaining = Math.Max(0, (ride.DetourToleranceKm ?? 0) - extraDistance);
        ride.DetourToleranceKm = Math.Round(remaining, 2, MidpointRounding.ToNegativeInfinity);
        ride.RouteDistanceKm = newDistance;
        ride.RouteGeometryJson = JsonSerializer.Serialize(new
        {
            type = "LineString", coordinates = itinerary.Route.Geometry.Select(point => new[] { point.Longitude, point.Latitude })
        });

        var originalIndex = 0;
        var routeMeters = 0d;
        for (var index = 0; index < itinerary.Stops.Count; index++)
        {
            routeMeters += itinerary.Route.Legs[index].DistanceMeters;
            var routeKm = Math.Round((decimal)routeMeters / 1000m, 3);
            if (index == itinerary.PickupIndex || index == itinerary.DropoffIndex)
            {
                var isPickup = index == itinerary.PickupIndex;
                var point = itinerary.Stops[index].Point;
                db.Stopovers.Add(new Stopover
                {
                    RideShareId = rideId, RideBooking = booking, StopOrder = index + 1, RouteKm = routeKm,
                    LocationName = isPickup ? pending.PickupLocation : pending.DropoffLocation,
                    Latitude = (decimal)point.Latitude!.Value, Longitude = (decimal)point.Longitude!.Value,
                    StopType = isPickup ? "Pickup" : "Dropoff",
                    EstimatedArrivalTime = itinerary.Arrivals[index].UtcDateTime
                });
                if (isPickup)
                    pending.PickupRouteKm = routeKm;
                else
                    pending.DropoffRouteKm = routeKm;
                continue;
            }

            var existing = savedStops[originalIndex++];
            existing.StopOrder = index + 1;
            existing.RouteKm = routeKm;
            // Existing booking ki arrival commitment ko preserve karo.
            if (existing.BookingId is null)
                existing.EstimatedArrivalTime = itinerary.Arrivals[index].UtcDateTime;
        }

        var locked = Math.Min(fare.Amount, approval.MaximumAcceptedAmount!.Value);
        approval.LockedAmount = locked;
        approval.CurrentAmount = locked;
        approval.CapAdjustmentAmount = fare.Amount - locked;
        approval.CalculationStatus = "Locked";
        approval.LastCalculatedAt = now;

        pending.RequestStatus = "Accepted";
        db.RideEvents.Add(new RideEvent
        {
            RideShareId = rideId, RideBooking = booking, UserId = driverId, EventType = "RequestAccepted",
            EventDataJson = JsonSerializer.Serialize(new { requestId, routeId = preview.RouteId, lockedFare = locked }),
            OccurredAt = now
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(new(booking.BookingId, requestId, rideId, locked, selected), 201);
    }

    public async Task<BookingCancellationResult> CancelAsync(int rideId, int bookingId, int userId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        // Acceptance aur cancellation dono pehle ride row lock karte hain.
        var claimed = await db.RideShares.Where(ride => ride.RideShareId == rideId &&
            db.RideBookings.Any(booking => booking.BookingId == bookingId && booking.RideShareId == rideId &&
                (ride.DriverUserId == userId || booking.RiderUserId == userId)))
            .ExecuteUpdateAsync(update => update.SetProperty(ride => ride.RideStatus, ride => ride.RideStatus),
                cancellationToken);
        if (claimed != 1)
            return new(null, 404, "booking_not_found");

        var ride = await db.RideShares.AsNoTracking().SingleAsync(item => item.RideShareId == rideId, cancellationToken);
        var booking = await db.RideBookings.Include(item => item.RideRequest)
            .SingleAsync(item => item.RideShareId == rideId && item.BookingId == bookingId, cancellationToken);
        if (booking.BookingStatus == "Cancelled")
            return new(new(bookingId, rideId, "Cancelled"), 200);

        if (booking.BookingStatus != "Confirmed" || booking.PickupTime.HasValue ||
            ride.RideStatus != "Published" || ride.DepartureTime is not { } departure || departure <= DateTime.UtcNow)
            return new(null, 409, "booking_not_cancellable");

        if (booking.RideRequest is not { RequestStatus: "Accepted" } request)
            return new(null, 409, "booking_state_incomplete");

        var fares = await db.RideCostCalculations.Where(cost => cost.RequestId == request.RequestId &&
            cost.CalculationStatus == "Locked").Take(2).ToListAsync(cancellationToken);
        if (fares.Count != 1)
            return new(null, 409, "booking_state_incomplete");

        // Sirf booking FK clear karo; RideShareId aur seat inventory isi ride pe rehte hain.
        var released = await db.RideSeats.Where(seat => seat.RideShareId == rideId && seat.BookingId == bookingId)
            .ExecuteUpdateAsync(update => update.SetProperty(seat => seat.BookingId, (int?)null), cancellationToken);
        if (released == 0)
            return new(null, 409, "booking_state_incomplete");

        await db.Stopovers.Where(stop => stop.RideShareId == rideId && stop.BookingId == bookingId)
            .ExecuteDeleteAsync(cancellationToken);
        var remainingStops = await db.Stopovers.Where(stop => stop.RideShareId == rideId)
            .OrderBy(stop => stop.StopOrder).ThenBy(stop => stop.StopoverId).ToListAsync(cancellationToken);
        for (var index = 0; index < remainingStops.Count; index++)
            remainingStops[index].StopOrder = index + 1;

        var now = DateTime.UtcNow;
        booking.BookingStatus = "Cancelled";
        request.RequestStatus = "Cancelled";
        fares[0].CalculationStatus = "Cancelled";
        fares[0].CurrentAmount = 0;
        fares[0].LastCalculatedAt = now;
        db.RideEvents.Add(new RideEvent
        {
            RideShareId = rideId, BookingId = bookingId, UserId = userId, EventType = "BookingCancelled",
            EventDataJson = JsonSerializer.Serialize(new { releasedSeats = released }),
            OccurredAt = now
        });

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(new(bookingId, rideId, "Cancelled"), 200);
    }

    private async Task<BookingAcceptanceResult> ReadAcceptedAsync(int rideId, int requestId,
        CancellationToken cancellationToken)
    {
        var booking = await db.RideBookings.AsNoTracking().Include(item => item.RideSeats)
            .SingleOrDefaultAsync(item => item.RequestId == requestId && item.RideShareId == rideId, cancellationToken);
        var locked = await db.RideCostCalculations.AsNoTracking().Where(cost => cost.RequestId == requestId &&
            (cost.CalculationStatus == "Locked" || cost.CalculationStatus == "Finalized"))
            .Select(cost => cost.LockedAmount).SingleOrDefaultAsync(cancellationToken);
        if (booking is null || locked is null)
            return new(null, 409, "booking_state_incomplete");

        return new(new(booking.BookingId, requestId, rideId, locked.Value, booking.RideSeats
            .Where(seat => seat.SeatNumber.HasValue).Select(seat => seat.SeatNumber!.Value).Order().ToArray()), 200);
    }

    internal static bool MatchesApprovedRoute(string? breakdown, string routeId)
    {
        if (breakdown is null)
            return false;
        try
        {
            using var document = JsonDocument.Parse(breakdown);
            return document.RootElement.ValueKind == JsonValueKind.Object &&
                document.RootElement.TryGetProperty("quote", out var quote) && quote.ValueKind == JsonValueKind.Object &&
                quote.TryGetProperty("RouteId", out var id) && id.ValueKind == JsonValueKind.String && id.GetString() == routeId;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
