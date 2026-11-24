using fyp_Humrah.Data;
using fyp_Humrah.DTOs.Rides;
using fyp_Humrah.Models;
using fyp_Humrah.Services.Matching.RouteMatching;
using Microsoft.EntityFrameworkCore;
using RequestEntity = fyp_Humrah.Models.RideRequest;

namespace fyp_Humrah.Services.Booking.RideRequest;

public sealed class RideRequestService(customDbContext db, IRouteMatchingService routes) : IRideRequestService
{
    internal const string Pending = "Pending";
    internal const string Withdrawn = "Withdrawn";
    internal const string Rejected = "Rejected";

    public async Task<RideRequestResult> SubmitAsync(int rideId, int riderId, JoinRideRequest request,
        CancellationToken cancellationToken)
    {
        if (!IsPlace(request.Pickup) || !IsPlace(request.Dropoff) || request.Pickup!.Point == request.Dropoff!.Point ||
            request.Seats is < 1 or > 20 || request.LuggageBags < 0)
            return new(null, 400, "invalid_request_input");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var ride = await ClaimRideAsync(rideId, ride => ride.Visibility == "Public", cancellationToken);
        if (ride is null || ride.Visibility != "Public" || ride.DriverUserId is null)
            return new(null, 404, "ride_not_found");
        if (ride.DriverUserId == riderId)
            return new(null, 422, "cannot_request_own_ride");
        if (ride.RideStatus != "Published" || ride.DepartureTime is null ||
            ride.DepartureTime <= DateTime.UtcNow || ride.RouteGeometryJson is null)
            return new(null, 409, "ride_unavailable");

        var existing = await db.RideRequests.AsNoTracking().FirstOrDefaultAsync(item =>
            item.RideShareId == rideId && item.RiderUserId == riderId &&
            (item.RequestStatus == Pending || item.RequestStatus == "Accepted"), cancellationToken);
        if (existing is not null)
            return new(null, 409, "active_request_exists");

        if ((ride.LuggageCapacity ?? 0) < request.LuggageBags ||
            await CountFreeSeatsAsync(rideId, cancellationToken) < request.Seats)
            return new(null, 409, "ride_capacity_unavailable");

        if (routes.Match(ride.RouteGeometryJson, request.Pickup.Point!, request.Dropoff.Point!) is null)
            return new(null, 422, "route_mismatch");

        // Pending request ki wajah se seat assign ya reserve nahi hoti.
        var entity = new RequestEntity
        {
            RideShareId = rideId, RiderUserId = riderId, InitiatedByUserId = riderId,
            PickupLocation = request.Pickup.Name!.Trim(), DropoffLocation = request.Dropoff.Name!.Trim(),
            PickupLatitude = (decimal)request.Pickup.Point!.Latitude!.Value,
            PickupLongitude = (decimal)request.Pickup.Point.Longitude!.Value,
            DropoffLatitude = (decimal)request.Dropoff.Point!.Latitude!.Value,
            DropoffLongitude = (decimal)request.Dropoff.Point.Longitude!.Value,
            RequestedSeats = request.Seats, LuggageBags = request.LuggageBags,
            RequestStatus = Pending, RequestedAt = DateTime.UtcNow
        };
        db.RideRequests.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(ToDto(entity), 201);
    }

    public async Task<IReadOnlyList<RideRequestDto>?> ListPendingAsync(int rideId, int driverId,
        CancellationToken cancellationToken)
    {
        if (!await db.RideShares.AnyAsync(ride => ride.RideShareId == rideId && ride.DriverUserId == driverId,
            cancellationToken))
            return null;

        var requests = await db.RideRequests.AsNoTracking()
            .Where(request => request.RideShareId == rideId && request.RideShare.DriverUserId == driverId &&
                request.RequestStatus == Pending)
            .OrderBy(request => request.RequestedAt).ThenBy(request => request.RequestId)
            .ToListAsync(cancellationToken);
        return requests.Select(ToDto).ToArray();
    }

    public async Task<RideRequestResult> CloseAsync(int rideId, int requestId, int userId,
        bool withdraw, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var ride = await ClaimRideAsync(rideId, ride => withdraw
            ? db.RideRequests.Any(item => item.RideShareId == ride.RideShareId &&
                item.RequestId == requestId && item.RiderUserId == userId)
            : ride.DriverUserId == userId, cancellationToken);
        if (ride is null || (!withdraw && ride.DriverUserId != userId))
            return new(null, 404, "request_not_found");

        var request = await db.RideRequests.SingleOrDefaultAsync(item =>
            item.RequestId == requestId && item.RideShareId == rideId &&
            (!withdraw || item.RiderUserId == userId), cancellationToken);
        if (request is null)
            return new(null, 404, "request_not_found");

        var target = withdraw ? Withdrawn : Rejected;
        if (request.RequestStatus == target)
            return new(ToDto(request), 200);
        if (request.RequestStatus != Pending)
            return new(null, 409, "request_not_pending");

        request.RequestStatus = target;
        db.RideEvents.Add(new RideEvent
        {
            RideShareId = rideId, UserId = userId, OccurredAt = DateTime.UtcNow,
            EventType = withdraw ? "RequestWithdrawn" : "RequestRejected",
            EventDataJson = System.Text.Json.JsonSerializer.Serialize(new { requestId })
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(ToDto(request), 200);
    }

    public async Task<RideRequestDto?> GetMineAsync(int rideId, int requestId, int riderId,
        CancellationToken cancellationToken)
    {
        var request = await db.RideRequests.AsNoTracking().SingleOrDefaultAsync(item =>
            item.RideShareId == rideId && item.RequestId == requestId && item.RiderUserId == riderId,
            cancellationToken);
        return request is null ? null : ToDto(request);
    }

    internal async Task<RideShare?> ClaimRideAsync(int rideId,
        System.Linq.Expressions.Expression<Func<RideShare, bool>> authorization, CancellationToken cancellationToken)
    {
        var ride = db.RideShares.Where(item => item.RideShareId == rideId).Where(authorization);
        // EF update parent row ka write lock transaction ke commit tak rakhta hai.
        // RowVersion har successful mutation par naya hoga.
        var affected = await ride.ExecuteUpdateAsync(
            setters => setters.SetProperty(item => item.RideStatus, item => item.RideStatus), cancellationToken);
        if (affected == 0)
            return null;

        return await ride.AsNoTracking().SingleOrDefaultAsync(cancellationToken);
    }

    private Task<int> CountFreeSeatsAsync(int rideId, CancellationToken cancellationToken) =>
        db.RideSeats.Where(seat => seat.RideShareId == rideId && seat.BookingId == null &&
            seat.SeatNumber > 0 && !db.RideSeats.Any(assigned => assigned.RideShareId == rideId &&
                assigned.SeatNumber == seat.SeatNumber && assigned.BookingId != null))
            .Select(seat => seat.SeatNumber).Distinct().CountAsync(cancellationToken);

    private static bool IsPlace(RidePlaceDto? place) =>
        place?.Name?.Trim() is { Length: > 0 and <= 200 } && place.Point is { IsValid: true };

    private static RideRequestDto ToDto(RequestEntity request) =>
        new(request.RequestId, request.RideShareId!.Value, request.RiderUserId!.Value,
            request.RequestStatus!, request.PickupLocation, request.DropoffLocation,
            request.RequestedSeats ?? 0, request.LuggageBags ?? 0);
}
