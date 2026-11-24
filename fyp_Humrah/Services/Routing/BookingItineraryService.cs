using fyp_Humrah.DTOs.Routing;

namespace fyp_Humrah.Services.Routing;

public sealed record ItineraryStop(RoutePointDto Point, DateTimeOffset? LatestArrival = null);
public sealed record BookingItineraryRequest(
    RoutePointDto Origin, RoutePointDto Destination, IReadOnlyList<ItineraryStop> ExistingStops,
    RoutePointDto Pickup, RoutePointDto Dropoff, int PickupSlot, int DropoffSlot,
    DateTimeOffset Departure, double CurrentDistanceMeters, double MaximumExtraDistanceMeters);
public sealed record BookingItinerary(RouteCandidateDto Route, IReadOnlyList<ItineraryStop> Stops,
    int PickupIndex, int DropoffIndex, IReadOnlyList<DateTimeOffset> Arrivals);
public enum BookingItineraryError { InvalidInput, NoRoute, ProviderUnavailable, ProviderTimeout, ExcessDetour, ExistingCommitmentMissed }
public sealed record BookingItineraryResult(BookingItinerary? Itinerary, BookingItineraryError? Error);

public sealed class BookingItineraryService(IRoutingService routing)
{
    public async Task<BookingItineraryResult> EvaluateAsync(BookingItineraryRequest request, CancellationToken cancellationToken)
    {
        var existingCount = request.ExistingStops.Count;
        if (existingCount > 6 || request.PickupSlot < 0 || request.DropoffSlot < request.PickupSlot ||
            request.DropoffSlot > existingCount ||
            !double.IsFinite(request.CurrentDistanceMeters) || request.CurrentDistanceMeters <= 0 ||
            !double.IsFinite(request.MaximumExtraDistanceMeters) || request.MaximumExtraDistanceMeters < 0)
            return new(null, BookingItineraryError.InvalidInput);

        // Purane stopovers ka order rakho. Same slot mein pickup hamesha dropoff se pehle hai.
        var stops = request.ExistingStops.ToList();
        var pickupIndex = request.PickupSlot;
        var dropoffIndex = request.DropoffSlot + 1;
        stops.Insert(pickupIndex, new(request.Pickup));
        stops.Insert(dropoffIndex, new(request.Dropoff));

        // Same jagah par pickup/dropoff ho to OSRM ko duplicate waypoint na bhejo.
        // Booking ke saare logical stops aur unke zero-distance legs preserve rakho.
        RoutePointDto[] points = [request.Origin, .. stops.Select(stop => stop.Point), request.Destination];
        var uniquePoints = new List<RoutePointDto> { points[0] };
        foreach (var point in points.Skip(1))
        {
            if (point != uniquePoints[^1]) uniquePoints.Add(point);
        }
        if (uniquePoints.Count < 2)
            return new(null, BookingItineraryError.InvalidInput);

        var result = await routing.PreviewAsync(new(uniquePoints[0], uniquePoints[^1],
            uniquePoints.Skip(1).Take(uniquePoints.Count - 2).ToArray()), cancellationToken);
        var route = result.Preview?.Routes.FirstOrDefault();
        if (route is null)
            return new(null, result.Error switch
            {
                RoutePreviewError.InvalidInput => BookingItineraryError.InvalidInput,
                RoutePreviewError.NoRoute => BookingItineraryError.NoRoute,
                RoutePreviewError.Timeout => BookingItineraryError.ProviderTimeout,
                _ => BookingItineraryError.ProviderUnavailable
            });

        if (route.Legs.Count != uniquePoints.Count - 1)
            return new(null, BookingItineraryError.ProviderUnavailable);

        var legs = new List<RouteLegDto>();
        var roadLeg = 0;
        for (var index = 1; index < points.Length; index++)
        {
            legs.Add(points[index] == points[index - 1]
                ? new RouteLegDto(0, 0)
                : route.Legs[roadLeg++]);
        }
        route = route with { Legs = legs };

        if (route.DistanceMeters - request.CurrentDistanceMeters > request.MaximumExtraDistanceMeters)
            return new(null, BookingItineraryError.ExcessDetour);

        if (route.Legs.Count != stops.Count + 1)
            return new(null, BookingItineraryError.ProviderUnavailable);

        var arrival = request.Departure;
        var arrivals = new List<DateTimeOffset>(stops.Count);
        for (var index = 0; index < stops.Count; index++)
        {
            var duration = route.Legs[index].DurationSeconds;
            if (!double.IsFinite(duration) || duration < 0 || duration >= (DateTimeOffset.MaxValue - arrival).TotalSeconds)
                return new(null, BookingItineraryError.ProviderUnavailable);

            arrival = arrival.AddSeconds(duration);
            if (stops[index].LatestArrival is { } limit && arrival > limit)
                return new(null, BookingItineraryError.ExistingCommitmentMissed);

            arrivals.Add(arrival);
        }

        return new(new(route, stops, pickupIndex, dropoffIndex, arrivals), null);
    }
}
