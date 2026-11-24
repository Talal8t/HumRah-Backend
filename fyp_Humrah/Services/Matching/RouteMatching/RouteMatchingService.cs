using System.Text.Json;
using fyp_Humrah.DTOs.Routing;

namespace fyp_Humrah.Services.Matching.RouteMatching;

public sealed class RouteMatchingService : IRouteMatchingService
{
    private const double MetersPerDegree = 111195;
    private const double CorridorMeters = 1000;

    public RouteMatch? Match(string geometryJson, RoutePointDto pickup, RoutePointDto dropoff)
    {
        if (!pickup.IsValid || !dropoff.IsValid || pickup == dropoff)
            return null;

        var points = Parse(geometryJson);
        if (points is null)
            return null;
        var from = Project(points, pickup);
        var to = Project(points, dropoff);
        return from.Offset <= CorridorMeters && to.Offset <= CorridorMeters && from.Order < to.Order
            ? new(from.Offset, to.Offset)
            : null;
    }

    public InsertionSlots? FindSlots(string geometryJson, RoutePointDto pickup, RoutePointDto dropoff,
        IReadOnlyList<RoutePointDto> existingStops)
    {
        var points = Parse(geometryJson);
        if (points is null || !pickup.IsValid || !dropoff.IsValid || existingStops.Any(stop => !stop.IsValid))
            return null;

        var from = Project(points, pickup);
        var to = Project(points, dropoff);
        if (from.Offset > CorridorMeters || to.Offset > CorridorMeters || from.Order >= to.Order)
            return null;

        var stops = existingStops.Select(stop => Project(points, stop)).ToArray();
        // Geometry aur saved itinerary ka order different ho to candidate ko reject karo.
        if (stops.Any(stop => stop.Offset > CorridorMeters) ||
            stops.Zip(stops.Skip(1)).Any(pair => pair.First.Order > pair.Second.Order))
            return null;

        return new(stops.Count(stop => stop.Order <= from.Order), stops.Count(stop => stop.Order <= to.Order));
    }

    internal static bool HasUsableGeometry(string? json) =>
        json is not null && Parse(json) is { } points && points.Skip(1).Any(point => point != points[0]);

    internal static IReadOnlyList<RoutePointDto>? Parse(string geometryJson)
    {
        try
        {
            using var json = JsonDocument.Parse(geometryJson);
            if (json.RootElement.ValueKind != JsonValueKind.Object ||
                !json.RootElement.TryGetProperty("type", out var type) || type.ValueKind != JsonValueKind.String ||
                type.GetString() != "LineString" ||
                !json.RootElement.TryGetProperty("coordinates", out var coordinates) ||
                coordinates.ValueKind != JsonValueKind.Array)
                return null;

            var points = new List<RoutePointDto>();
            foreach (var pair in coordinates.EnumerateArray())
            {
                if (pair.ValueKind != JsonValueKind.Array || pair.GetArrayLength() != 2 ||
                    pair[0].ValueKind != JsonValueKind.Number || pair[1].ValueKind != JsonValueKind.Number ||
                    !pair[0].TryGetDouble(out var longitude) || !pair[1].TryGetDouble(out var latitude))
                    return null;

                var point = new RoutePointDto(latitude, longitude);
                if (!point.IsValid)
                    return null;

                points.Add(point);
            }

            return points.Count >= 2 ? points : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static (double Offset, double Order) Project(IReadOnlyList<RoutePointDto> points, RoutePointDto target)
    {
        var longitudeScale = MetersPerDegree * Math.Cos(target.Latitude!.Value * Math.PI / 180);
        var best = (Offset: double.PositiveInfinity, Order: 0d);
        for (var index = 1; index < points.Count; index++)
        {
            var start = points[index - 1];
            var end = points[index];
            var x = (start.Longitude!.Value - target.Longitude!.Value) * longitudeScale;
            var y = (start.Latitude!.Value - target.Latitude.Value) * MetersPerDegree;
            var dx = (end.Longitude!.Value - start.Longitude.Value) * longitudeScale;
            var dy = (end.Latitude!.Value - start.Latitude.Value) * MetersPerDegree;
            var lengthSquared = dx * dx + dy * dy;
            if (lengthSquared <= 0)
                continue;

            var fraction = Math.Clamp(-(x * dx + y * dy) / lengthSquared, 0, 1);
            var offset = Math.Sqrt(Math.Pow(x + fraction * dx, 2) + Math.Pow(y + fraction * dy, 2));
            if (offset < best.Offset)
                best = (offset, index - 1 + fraction);
        }

        return best;
    }
}
