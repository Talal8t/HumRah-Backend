using fyp_Humrah.DTOs.Routing;
using fyp_Humrah.Models;
using fyp_Humrah.Services.Matching.RouteMatching;

namespace fyp_Humrah.Services.Common.RideTracking;

public sealed record RouteProgress(double Fraction, double RemainingMeters);

public sealed class RouteProgressService
{
    public RouteProgress? Project(string? geometry, decimal? distanceKm, RoutePointDto point, double corridorMeters)
    {
        if (geometry is null || distanceKm is not > 0 || !point.IsValid ||
            RouteMatchingService.Parse(geometry) is not { } points)
            return null;

        var scale = 111195 * Math.Cos(point.Latitude!.Value * Math.PI / 180);
        var total = 0d;
        var bestOffset = double.PositiveInfinity;
        var bestAlong = 0d;
        for (var i = 1; i < points.Count; i++)
        {
            var start = points[i - 1];
            var end = points[i];
            var x = (start.Longitude!.Value - point.Longitude!.Value) * scale;
            var y = (start.Latitude!.Value - point.Latitude.Value) * 111195;
            var dx = (end.Longitude!.Value - start.Longitude.Value) * scale;
            var dy = (end.Latitude!.Value - start.Latitude.Value) * 111195;
            var squared = dx * dx + dy * dy;
            if (squared <= 0)
                continue;
            var length = Math.Sqrt(squared);
            var part = Math.Clamp(-(x * dx + y * dy) / squared, 0, 1);
            var offset = Math.Sqrt(Math.Pow(x + part * dx, 2) + Math.Pow(y + part * dy, 2));
            if (offset < bestOffset)
            {
                bestOffset = offset;
                bestAlong = total + part * length;
            }
            total += length;
        }

        if (total <= 0 || bestOffset > corridorMeters)
            return null;

        var fraction = Math.Clamp(bestAlong / total, 0, 1);
        return new(fraction, (double)distanceKm.Value * 1000 * (1 - fraction));
    }

    internal static Stopover[] RemainingStops(IEnumerable<Stopover> stops, IReadOnlyDictionary<int, string?> states) =>
        stops.Where(stop => stop.BookingId is not { } id ||
            (states.TryGetValue(id, out var state) && (stop.StopType switch
            {
                "Pickup" => state == "Confirmed",
                "Dropoff" => state is "Confirmed" or "PickupArrived" or "Onboard",
                _ => false
            }))).OrderBy(stop => stop.StopOrder).ThenBy(stop => stop.StopoverId).ToArray();

    internal static double DistanceMeters(double lat1, double lon1, double lat2, double lon2)
    {
        const double rad = Math.PI / 180;
        var h = Math.Pow(Math.Sin((lat2 - lat1) * rad / 2), 2) +
            Math.Cos(lat1 * rad) * Math.Cos(lat2 * rad) * Math.Pow(Math.Sin((lon2 - lon1) * rad / 2), 2);
        return 12742000 * Math.Asin(Math.Sqrt(Math.Clamp(h, 0, 1)));
    }
}
