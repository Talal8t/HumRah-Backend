using fyp_Humrah.Data;
using fyp_Humrah.DTOs.Rides;
using fyp_Humrah.Services.Matching.RouteMatching;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Services.Matching.RideMatching;

public sealed class RideMatchingService(customDbContext db, IRouteMatchingService routes) : IRideMatchingService
{
    public async Task<IReadOnlyList<RideMatchDto>?> SearchAsync(int riderId, RideDiscoveryRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Pickup is not { IsValid: true } pickup || request.Dropoff is not { IsValid: true } dropoff ||
            pickup == dropoff || request.Seats is < 1 or > 20 || request.LuggageBags is < 0 or > short.MaxValue ||
            request.DepartureTo <= request.DepartureFrom ||
            request.DepartureTo - request.DepartureFrom > TimeSpan.FromDays(7))
            return null;

        var now = DateTime.UtcNow;
        var from = request.DepartureFrom.UtcDateTime;
        var to = request.DepartureTo.UtcDateTime;
        // Seats ka snapshot search ke liye hai. Acceptance ke waqt dobara check hoga.
        var candidates = db.RideShares.AsNoTracking()
            .Where(ride => ride.RideStatus == "Published" && ride.Visibility == "Public" &&
                ride.DriverUserId != null && ride.DriverUserId != riderId &&
                ride.RouteGeometryJson != null && ride.DepartureTime >= now &&
                ride.DepartureTime >= from && ride.DepartureTime <= to &&
                (ride.LuggageCapacity ?? 0) >= request.LuggageBags)
            .Select(ride => new { ride.RideShareId, ride.Origin, ride.Destination, ride.DepartureTime,
                ride.RouteGeometryJson, FreeSeats = ride.RideSeats
                    .Where(seat => seat.BookingId == null && seat.SeatNumber > 0 &&
                        !ride.RideSeats.Any(assigned => assigned.SeatNumber == seat.SeatNumber && assigned.BookingId != null))
                    .Select(seat => seat.SeatNumber).Distinct().Count() })
            .Where(ride => ride.FreeSeats >= request.Seats);

        var matches = new List<RideMatchDto>();
        await foreach (var candidate in candidates.AsAsyncEnumerable().WithCancellation(cancellationToken))
        {
            var match = routes.Match(candidate.RouteGeometryJson!, pickup, dropoff);
            if (match is null)
                continue;

            matches.Add(new(candidate.RideShareId, candidate.Origin, candidate.Destination,
                new DateTimeOffset(DateTime.SpecifyKind(candidate.DepartureTime!.Value, DateTimeKind.Utc)),
                candidate.FreeSeats, Math.Round(match.PickupOffsetMeters, 1), Math.Round(match.DropoffOffsetMeters, 1)));
        }

        return matches.OrderBy(ride => ride.PickupOffsetMeters + ride.DropoffOffsetMeters)
            .ThenBy(ride => ride.DepartureAt).ThenBy(ride => ride.RideId).Take(50).ToArray();
    }
}
