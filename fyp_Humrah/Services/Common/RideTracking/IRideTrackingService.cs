namespace fyp_Humrah.Services.Common.RideTracking;

public sealed record DriverLocationInput(double? Latitude, double? Longitude, double? AccuracyMeters,
    DateTimeOffset? CapturedAt, double? HeadingDegrees = null, double? SpeedKmh = null);
public sealed record DriverLocationDto(decimal Latitude, decimal Longitude, decimal AccuracyMeters,
    short? HeadingDegrees, decimal? SpeedKmh, DateTimeOffset CapturedAt, bool IsStale);
public sealed record TrackingDto(int RideId, DriverLocationDto? Location, double? RemainingRouteMeters,
    double? ProgressFraction, string? NextStopType);
public sealed record TrackingResult<T>(T? Value, int Status, string? Error = null) where T : class;

public interface IRideTrackingService
{
    Task<TrackingResult<DriverLocationDto>> UpdateAsync(int rideId, int userId, DriverLocationInput input, CancellationToken token);
    Task<TrackingResult<TrackingDto>> ReadAsync(int id, bool bookingScoped, int userId, CancellationToken token);
}

public sealed class TrackingOptions
{
    public int MaxSampleAgeSeconds { get; set; } = 120;
    public int FutureSkewSeconds { get; set; } = 15;
    public int StaleAfterSeconds { get; set; } = 45;
    public double MaxAccuracyMeters { get; set; } = 100;
    public double MaxSpeedKmh { get; set; } = 180;
    public double JumpSlackMeters { get; set; } = 35;
    public double RouteCorridorMeters { get; set; } = 200;
    public int EtaCacheSeconds { get; set; } = 15;
}
