using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using fyp_Humrah.DTOs.Routing;

namespace fyp_Humrah.Services.Routing;

public sealed class OsrmRoutingService(HttpClient client) : IRoutingService
{
    private const double MaximumAlternativeDistanceFactor = 1.5;
    private const double MaximumAlternativeDurationFactor = 1.5;

    public async Task<RoutePreviewResult> PreviewAsync(
        RoutePreviewRequest request, CancellationToken cancellationToken)
    {
        var stopovers = request.Stopovers ?? [];
        if (request.Origin is not { IsValid: true } origin ||
            request.Destination is not { IsValid: true } destination ||
            request.RoutePreference != "fastest" || stopovers.Count > 8 ||
            stopovers.Any(point => point is not { IsValid: true }))
        {
            return new(null, RoutePreviewError.InvalidInput);
        }

        RoutePointDto[] points = [origin, .. stopovers.Select(point => point!), destination];
        if (points.Distinct().Count() != points.Length)
            return new(null, RoutePreviewError.InvalidInput);

        // OSRM ko coordinates longitude,latitude aur stops travel order mein do.
        var coordinates = string.Join(';', points.Select(FormatPoint));
        var alternatives = request.IncludeAlternatives ? "true" : "false";
        var path = $"route/v1/driving/{coordinates}?overview=full&geometries=geojson&steps=false&alternatives={alternatives}";

        try
        {
            using var response = await client.GetAsync(path, cancellationToken);
            if (response.StatusCode == HttpStatusCode.RequestTimeout ||
                response.StatusCode == HttpStatusCode.GatewayTimeout)
            {
                return new(null, RoutePreviewError.Timeout);
            }

            if (!response.IsSuccessStatusCode && response.StatusCode != HttpStatusCode.BadRequest)
                return new(null, RoutePreviewError.Unavailable);

            var payload = await response.Content.ReadFromJsonAsync<OsrmResponse>(cancellationToken);
            if (payload?.Code is "NoRoute" or "NoSegment")
                return new(null, RoutePreviewError.NoRoute);

            if (!response.IsSuccessStatusCode || payload is not { Code: "Ok", Routes: not null })
                return new(null, RoutePreviewError.Unavailable);

            var candidates = payload.Routes
                .Select(route => Normalize(route, points.Length - 1))
                .OfType<RouteCandidateDto>()
                .OrderBy(route => route.DurationSeconds)
                .ThenBy(route => route.DistanceMeters)
                .DistinctBy(route => route.Id)
                .ToList();

            if (candidates.Count == 0)
                return new(null, RoutePreviewError.Unavailable);

            var fastest = candidates[0];
            // Provider ki genuine alternatives mein se bohat lambi detours hata do.
            var routes = candidates
                .Where(route => route.DistanceMeters <= fastest.DistanceMeters * MaximumAlternativeDistanceFactor &&
                    route.DurationSeconds <= fastest.DurationSeconds * MaximumAlternativeDurationFactor)
                .Take(request.IncludeAlternatives ? 3 : 1)
                .ToArray();

            return new(new("osrm", DateTimeOffset.UtcNow, fastest.Id, routes), null);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new(null, RoutePreviewError.Timeout);
        }
        catch (Exception error) when (error is HttpRequestException or JsonException or IOException)
        {
            return new(null, RoutePreviewError.Unavailable);
        }
    }

    private static RouteCandidateDto? Normalize(OsrmRoute? route, int legCount)
    {
        if (route is not { Distance: > 0 and < double.PositiveInfinity,
                Duration: > 0 and < double.PositiveInfinity,
                Geometry: { Type: "LineString", Coordinates.Length: >= 2 } geometry,
                Legs: not null } || route.Legs.Length != legCount ||
            route.Legs.Any(leg => leg is not { Distance: >= 0 and < double.PositiveInfinity,
                Duration: >= 0 and < double.PositiveInfinity }))
        {
            return null;
        }

        var points = new List<RoutePointDto>(geometry.Coordinates.Length);
        foreach (var pair in geometry.Coordinates)
        {
            if (pair is not [var longitude, var latitude])
                return null;

            var point = new RoutePointDto(latitude, longitude);
            if (!point.IsValid)
                return null;
            if (points.Count == 0 || points[^1] != point)
                points.Add(point);
        }

        if (points.Count < 2 || points[0] == points[^1])
            return null;

        var encoded = string.Join(';', points.Select(FormatPoint));
        var id = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(encoded))).ToLowerInvariant();
        return new(id, route.Distance.Value, route.Duration.Value, points,
            route.Legs.Select(leg => new RouteLegDto(leg!.Distance!.Value, leg.Duration!.Value)).ToArray());
    }

    private static string FormatPoint(RoutePointDto point) =>
        string.Create(CultureInfo.InvariantCulture, $"{point.Longitude:R},{point.Latitude:R}");

    private sealed record OsrmResponse(string? Code, OsrmRoute?[]? Routes);
    private sealed record OsrmRoute(double? Distance, double? Duration, OsrmGeometry? Geometry, OsrmLeg?[]? Legs);
    private sealed record OsrmGeometry(string? Type, double[]?[]? Coordinates);
    private sealed record OsrmLeg(double? Distance, double? Duration);
}
