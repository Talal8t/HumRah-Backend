using fyp_Humrah.Services.CostSharing.CostEstimation;
using fyp_Humrah.Data;
using fyp_Humrah.DTOs.Routing;
using fyp_Humrah.Services.Matching.RouteMatching;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Services.Routing;

public sealed record RequestItineraryPreview(string RideVersion, string RouteId, double DistanceMeters,
    double DurationSeconds, DateTimeOffset PickupAt, DateTimeOffset DropoffAt,
    int PickupStopOrder, int DropoffStopOrder, IReadOnlyList<RoutePointDto> Geometry);

public sealed record RequestItineraryPreviewResult(RequestItineraryPreview? Preview, int Status, string? Error = null)
{
    internal ItineraryFare? Fare { get; init; }
    internal BookingItinerary? Itinerary { get; init; }
}

public sealed class RequestItineraryPreviewService(
    customDbContext db, IRouteMatchingService matching, BookingItineraryService itineraries)
{
    public Task<RequestItineraryPreviewResult> PreviewAsync(
        int rideId, int requestId, int driverId, CancellationToken cancellationToken) =>
        PreviewCoreAsync(rideId, requestId, driverId, false, cancellationToken);

    internal async Task<RequestItineraryPreviewResult> PreviewCoreAsync(
        int rideId, int requestId, int userId, bool forRider, CancellationToken cancellationToken, bool calculateFare = false)
    {
        var request = await db.RideRequests.AsNoTracking().AsSingleQuery()
            .Include(item => item.RideShare).ThenInclude(ride => ride.Stopovers)
            .Include(item => item.RideShare).ThenInclude(ride => ride.RideSeats)
            .SingleOrDefaultAsync(item => item.RequestId == requestId && item.RideShareId == rideId &&
                (forRider ? item.RiderUserId == userId : item.RideShare.DriverUserId == userId), cancellationToken);
        if (request is null)
            return new(null, 404, "request_not_found");

        var ride = request.RideShare;
        if (request.RequestStatus != "Pending" || ride.RideStatus != "Published" ||
            ride.DepartureTime is not { } departure || departure <= DateTime.UtcNow)
            return new(null, 409, "request_or_ride_unavailable");

        var pickup = Point(request.PickupLatitude, request.PickupLongitude);
        var dropoff = Point(request.DropoffLatitude, request.DropoffLongitude);
        var origin = Point(ride.OriginLatitude, ride.OriginLongitude);
        var destination = Point(ride.DestinationLatitude, ride.DestinationLongitude);
        if (!origin.IsValid || !destination.IsValid || ride.RouteGeometryJson is null ||
            ride.RouteDistanceKm is not > 0)
            return new(null, 409, "ride_route_incomplete");

        var savedStops = ride.Stopovers.OrderBy(stop => stop.StopOrder).ToArray();
        if (savedStops.Any(stop => stop.StopOrder is not > 0 || stop.BookingId != null && stop.EstimatedArrivalTime is null) ||
            savedStops.Select(stop => stop.StopOrder).Distinct().Count() != savedStops.Length)
            return new(null, 409, "ride_stops_incomplete");

        var stops = savedStops.Select(stop => new ItineraryStop(Point(stop.Latitude, stop.Longitude),
            stop.BookingId != null && stop.EstimatedArrivalTime is { } deadline ? AsUtc(deadline) : null)).ToArray();
        var slots = matching.FindSlots(ride.RouteGeometryJson, pickup, dropoff, stops.Select(stop => stop.Point).ToArray());
        if (slots is null)
            return new(null, 422, "route_mismatch");

        // OSRM preview transaction se bahar rakho; version se stale result identify hoga.
        var result = await itineraries.EvaluateAsync(new(origin, destination, stops, pickup, dropoff,
            slots.Pickup, slots.Dropoff, AsUtc(departure), (double)ride.RouteDistanceKm.Value * 1000,
            (double)(ride.DetourToleranceKm ?? 0) * 1000), cancellationToken);
        if (result.Itinerary is not { } itinerary)
        {
            var status = result.Error switch
            {
                BookingItineraryError.ProviderTimeout => 504,
                BookingItineraryError.ProviderUnavailable => 503,
                _ => 422
            };
            return new(null, status, result.Error?.ToString());
        }

        var stillCurrent = await db.RideRequests.AnyAsync(item => item.RequestId == requestId &&
            item.RideShareId == rideId && item.RequestStatus == "Pending" && (forRider ? item.RiderUserId == userId : item.RideShare.DriverUserId == userId) &&
            item.RideShare.RowVersion == ride.RowVersion, cancellationToken);
        if (!stillCurrent)
            return new(null, 409, "preview_again");

        ItineraryFare? fare = null;
        if (forRider || calculateFare)
        {
            if (ride.JourneyCost is not { } cost || request.RequestedSeats is not > 0)
                return new(null, 409, "fare_inputs_incomplete");

            var parties = new List<FareParty>();
            var assignedSeats = ride.RideSeats.Where(seat => seat.BookingId.HasValue).ToLookup(seat => seat.BookingId!.Value);
            var groups = savedStops.Select((stop, index) => (Stop: stop, Index: index))
                .Where(item => item.Stop.BookingId.HasValue).ToLookup(item => item.Stop.BookingId!.Value);
            if (assignedSeats.Count != groups.Count)
                return new(null, 409, "fare_inputs_incomplete");

            foreach (var group in groups)
            {
                var pair = group.ToArray();
                var seats = assignedSeats[group.Key].Select(seat => seat.SeatNumber).Distinct().Count();
                if (pair.Length != 2 || seats == 0)
                    return new(null, 409, "fare_inputs_incomplete");

                int Adjust(int index) => index + (index >= slots.Pickup ? 1 : 0) + (index >= slots.Dropoff ? 1 : 0);
                parties.Add(new(Adjust(pair[0].Index), Adjust(pair[1].Index), seats));
            }

            try
            {
                fare = new ItineraryFareCalculator().Calculate(cost, itinerary, request.RequestedSeats.Value, parties);
            }
            catch (ArgumentException)
            {
                return new(null, 422, "fare_unavailable");
            }
        }

        return new(new(Convert.ToBase64String(ride.RowVersion), itinerary.Route.Id,
            itinerary.Route.DistanceMeters, itinerary.Route.DurationSeconds, itinerary.Arrivals[itinerary.PickupIndex],
            itinerary.Arrivals[itinerary.DropoffIndex], itinerary.PickupIndex + 1, itinerary.DropoffIndex + 1,
            itinerary.Route.Geometry), 200) { Fare = fare, Itinerary = itinerary };
    }

    private static RoutePointDto Point(decimal? latitude, decimal? longitude) =>
        new((double?)latitude, (double?)longitude);

    private static DateTimeOffset AsUtc(DateTime value) => new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
