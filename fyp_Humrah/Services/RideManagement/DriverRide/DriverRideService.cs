using System.Text.Json;
using fyp_Humrah.Data;
using fyp_Humrah.DTOs.Rides;
using fyp_Humrah.DTOs.Routing;
using fyp_Humrah.Models;
using fyp_Humrah.Services.Routing;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Services.RideManagement.DriverRide;

public sealed class DriverRideService(customDbContext db, IRoutingService routing) : IDriverRideService
{
    public async Task<PublishRideResult> PublishAsync(
        int driverId, PublishRideRequest request, CancellationToken cancellationToken)
    {
        if (!IsValid(request, DateTimeOffset.UtcNow))
            return new(null, 400, "invalid_ride_input");

        var vehicle = await db.Vehicles.AsNoTracking().SingleOrDefaultAsync(
            item => item.VehicleId == request.VehicleId && item.UserId == driverId, cancellationToken);
        if (vehicle is null)
            return new(null, 404, "vehicle_not_found");

        if (vehicle.IsVerified != true ||
            !await db.Users.AnyAsync(user => user.UserId == driverId && user.DriverVerified == true, cancellationToken))
            return new(null, 403, "driver_or_vehicle_unverified");

        if (vehicle.PassengerCapacity is not > 0 ||
            request.SeatNumbers!.Any(number => number > vehicle.PassengerCapacity.Value))
            return new(null, 422, "invalid_seat_inventory");

        // Client ki distance aur geometry trust nahi karni. OSRM se route dobara verify karo.
        var stops = request.Stopovers ?? [];
        var response = await routing.PreviewAsync(new(request.Origin!.Point, request.Destination!.Point,
            stops.Select(stop => stop!.Point).ToArray(), IncludeAlternatives: true), cancellationToken);
        if (response.Preview is null)
            return response.Error switch
            {
                RoutePreviewError.InvalidInput => new(null, 400, "invalid_route_input"),
                RoutePreviewError.NoRoute => new(null, 422, "no_route"),
                RoutePreviewError.Timeout => new(null, 504, "routing_timeout"),
                _ => new(null, 503, "routing_unavailable")
            };

        var route = response.Preview.Routes.SingleOrDefault(candidate => candidate.Id == request.SelectedRouteId);
        if (route is null)
            return new(null, 409, "preview_again");

        var now = DateTimeOffset.UtcNow;
        if (request.DepartureAt <= now)
            return new(null, 400, "departure_in_past");

        var ride = BuildRide(driverId, request, route, now);
        db.RideShares.Add(ride);
        // EF ek SaveChanges transaction mein ride, seats, stops aur event likhta hai.
        await db.SaveChangesAsync(cancellationToken);
        return new(new(ride.RideShareId, request.VehicleId, ride.RideStatus!));
    }

    public Task<PublishedRideDto?> GetAsync(int driverId, int rideId, CancellationToken cancellationToken) =>
        db.RideShares.AsNoTracking().Where(ride => ride.DriverUserId == driverId && ride.RideShareId == rideId)
            .Select(ride => new PublishedRideDto(ride.RideShareId, ride.VehicleId ?? 0, ride.RideStatus ?? ""))
            .SingleOrDefaultAsync(cancellationToken);

    internal static bool IsValid(PublishRideRequest request, DateTimeOffset now) =>
        request.VehicleId > 0 && IsPlace(request.Origin) && IsPlace(request.Destination) &&
        (request.Stopovers is null || request.Stopovers.Count <= 8 && request.Stopovers.All(IsPlace)) &&
        request.SelectedRouteId is { Length: 64 } && request.SelectedRouteId.All(Uri.IsHexDigit) &&
        request.DepartureAt > now && request.SeatNumbers is { Count: > 0 and <= 20 } seats &&
        seats.All(number => number > 0) && seats.Distinct().Count() == seats.Count &&
        request.DetourToleranceKm is >= 0 and <= 9999.99m &&
        decimal.Round(request.DetourToleranceKm, 2) == request.DetourToleranceKm &&
        request.LuggageCapacity >= 0 && request.JourneyCost is >= 0 and <= 9999999999.99m &&
        decimal.Round(request.JourneyCost.Value, 2) == request.JourneyCost;

    private static bool IsPlace(RidePlaceDto? place) =>
        place?.Name?.Trim() is { Length: > 0 and <= 200 } && place.Point is { IsValid: true };

    internal static RideShare BuildRide(int driverId, PublishRideRequest request, RouteCandidateDto route, DateTimeOffset now)
    {
        var origin = request.Origin!;
        var destination = request.Destination!;
        var ride = new RideShare
        {
            DriverUserId = driverId, VehicleId = request.VehicleId, Visibility = "Public",
            Origin = origin.Name!.Trim(), Destination = destination.Name!.Trim(),
            OriginLatitude = (decimal)origin.Point!.Latitude!.Value,
            OriginLongitude = (decimal)origin.Point.Longitude!.Value,
            DestinationLatitude = (decimal)destination.Point!.Latitude!.Value,
            DestinationLongitude = (decimal)destination.Point.Longitude!.Value,
            DepartureTime = request.DepartureAt.UtcDateTime, JourneyCost = request.JourneyCost,
            RouteDistanceKm = Math.Round((decimal)route.DistanceMeters / 1000m, 3),
            RouteGeometryJson = JsonSerializer.Serialize(new
            {
                type = "LineString",
                coordinates = route.Geometry.Select(point => new[] { point.Longitude, point.Latitude })
            }),
            RideStatus = "Published", CreatedAt = now.UtcDateTime, LuggageCapacity = request.LuggageCapacity, DetourToleranceKm = request.DetourToleranceKm
        };

        var distance = 0d;
        var seconds = 0d;
        var stops = request.Stopovers ?? [];
        for (var index = 0; index < stops.Count; index++)
        {
            distance += route.Legs[index].DistanceMeters;
            seconds += route.Legs[index].DurationSeconds;
            var stop = stops[index]!;
            ride.Stopovers.Add(new Stopover
            {
                LocationName = stop.Name!.Trim(), Latitude = (decimal)stop.Point!.Latitude!.Value,
                Longitude = (decimal)stop.Point.Longitude!.Value, StopOrder = index + 1, StopType = "DriverStop",
                RouteKm = Math.Round((decimal)distance / 1000m, 3),
                EstimatedArrivalTime = request.DepartureAt.UtcDateTime.AddSeconds(seconds)
            });
        }

        foreach (var number in request.SeatNumbers!.Order())
            ride.RideSeats.Add(new RideSeat { SeatNumber = number });

        ride.RideEvents.Add(new RideEvent
        {
            UserId = driverId, EventType = "RidePublished", OccurredAt = now.UtcDateTime,
            EventDataJson = JsonSerializer.Serialize(new { route.Id, route.DistanceMeters, route.DurationSeconds })
        });
        return ride;
    }
}
