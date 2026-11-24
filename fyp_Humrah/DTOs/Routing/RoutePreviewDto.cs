namespace fyp_Humrah.DTOs.Routing;

public sealed record RoutePointDto(double? Latitude, double? Longitude)
{
    internal bool IsValid => Latitude is >= -90 and <= 90 && Longitude is >= -180 and <= 180;
}

public sealed record RoutePreviewRequest(
    RoutePointDto? Origin, RoutePointDto? Destination,
    IReadOnlyList<RoutePointDto?>? Stopovers, string RoutePreference = "fastest",
    bool IncludeAlternatives = false);

public sealed record RouteLegDto(double DistanceMeters, double DurationSeconds);

public sealed record RouteCandidateDto(
    string Id, double DistanceMeters, double DurationSeconds,
    IReadOnlyList<RoutePointDto> Geometry, IReadOnlyList<RouteLegDto> Legs);

public sealed record RoutePreviewDto(
    string Provider, DateTimeOffset GeneratedAtUtc, string SelectedRouteId,
    IReadOnlyList<RouteCandidateDto> Routes);
