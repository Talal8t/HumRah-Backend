using fyp_Humrah.Data;
using fyp_Humrah.DTOs.Routing;
using fyp_Humrah.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace fyp_Humrah.Services.Common.RideTracking;

public sealed class RideTrackingService(customDbContext db, RouteProgressService progress,
    IOptions<TrackingOptions> options) : IRideTrackingService
{
    private readonly TrackingOptions _settings = options.Value;

    public async Task<TrackingResult<DriverLocationDto>> UpdateAsync(int rideId, int userId,
        DriverLocationInput input, CancellationToken token)
    {
        var now = DateTime.UtcNow;
        if (!Valid(input, now, _settings))
            return new(null, 400, "invalid_gps_sample");

        await using var transaction = await db.Database.BeginTransactionAsync(token);
        // Parent ride lock se concurrent GPS updates aur ride completion serialize hotay hain.
        var claimed = await db.RideShares.Where(ride => ride.RideShareId == rideId && ride.DriverUserId == userId &&
            ride.RideStatus == "InProgress").ExecuteUpdateAsync(
                update => update.SetProperty(ride => ride.RideStatus, ride => ride.RideStatus), token);
        if (claimed != 1)
        {
            var owned = await db.RideShares.AnyAsync(ride => ride.RideShareId == rideId && ride.DriverUserId == userId, token);
            return owned ? new(null, 409, "ride_not_active") : new(null, 404, "ride_not_found");
        }

        var row = await Latest(rideId, userId).FirstOrDefaultAsync(token);
        var captured = input.CapturedAt!.Value.UtcDateTime;
        var latitude = Round(input.Latitude!.Value, 6);
        var longitude = Round(input.Longitude!.Value, 6);
        var accuracy = Round(input.AccuracyMeters!.Value, 2);
        short? heading = input.HeadingDegrees is { } angle ? (short)((int)Math.Round(angle) % 360) : null;
        decimal? speed = input.SpeedKmh is { } kmh ? Round(kmh, 2) : null;
        if (row?.LocationCapturedAt is { } previous)
        {
            if (captured == previous && row.Latitude == latitude && row.Longitude == longitude &&
                row.LocationAccuracyMeters == accuracy && row.HeadingDegrees == heading && row.SpeedKmh == speed)
                return new(ToLocation(row, now, _settings), 200);
            if (captured <= previous)
                return new(null, 409, "out_of_order_sample");

            if (row.Latitude is { } lat && row.Longitude is { } lon &&
                IsJump((double)lat, (double)lon, (double)(row.LocationAccuracyMeters ?? 0), previous, input, _settings))
                return new(null, 422, "gps_jump");
        }

        if (row is null)
        {
            row = new RideLiveStatus { RideShareId = rideId, UserId = userId, ParticipantRole = "Driver" };
            db.RideLiveStatuses.Add(row);
        }

        row.Latitude = latitude;
        row.Longitude = longitude;
        row.LocationAccuracyMeters = accuracy;
        row.HeadingDegrees = heading;
        row.SpeedKmh = speed;
        row.LocationCapturedAt = captured;
        row.LocationReceivedAt = now;
        row.LastUpdatedAt = now;
        row.LocationSharingEnabled = true;
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return new(ToLocation(row, now, _settings), 200);
    }

    public async Task<TrackingResult<TrackingDto>> ReadAsync(int id, bool bookingScoped, int userId, CancellationToken token)
    {
        var result = await SnapshotAsync(id, bookingScoped, userId, token);
        return result is null ? new(null, 404, "tracking_not_found") : new(result.Tracking, 200);
    }

    internal async Task<TrackingSnapshot?> SnapshotAsync(int id, bool bookingScoped, int userId, CancellationToken token)
    {
        // Authorization and GPS selection share one SQL statement, including ride state.
        var rides = db.RideShares.AsNoTracking().Where(ride => ride.RideStatus == "InProgress");
        rides = bookingScoped ? rides.Where(ride => db.RideBookings.Any(booking => booking.BookingId == id &&
            booking.RideShareId == ride.RideShareId && (ride.DriverUserId == userId || booking.RiderUserId == userId) &&
            (booking.BookingStatus == "Confirmed" || booking.BookingStatus == "PickupArrived" || booking.BookingStatus == "Onboard")))
            : rides.Where(ride => ride.RideShareId == id && ride.DriverUserId == userId);

        var snapshot = await rides.Select(ride => new
        {
            Ride = ride,
            Location = ride.RideLiveStatuses.Where(row => row.UserId == ride.DriverUserId &&
                row.BookingId == null && row.ParticipantRole == "Driver" && row.TrackingEndedAt == null &&
                row.LocationSharingEnabled == true).OrderByDescending(row => row.LocationCapturedAt)
                .ThenByDescending(row => row.LiveStatusId).FirstOrDefault(),
            Stops = ride.Stopovers.ToList(),
            Bookings = db.RideBookings.Where(booking => booking.RideShareId == ride.RideShareId)
                .Select(booking => new { booking.BookingId, booking.BookingStatus }).ToList()
        }).AsSingleQuery().SingleOrDefaultAsync(token);
        if (snapshot is null)
            return null;

        var location = snapshot.Location is { } row ? ToLocation(row, DateTime.UtcNow, _settings) : null;
        var routeProgress = location is { IsStale: false }
            ? progress.Project(snapshot.Ride.RouteGeometryJson, snapshot.Ride.RouteDistanceKm,
                new((double)location.Latitude, (double)location.Longitude), _settings.RouteCorridorMeters)
            : null;
        var states = snapshot.Bookings.ToDictionary(item => item.BookingId, item => item.BookingStatus);
        var drivenKm = routeProgress?.Fraction * (double)(snapshot.Ride.RouteDistanceKm ?? 0);
        var stops = RouteProgressService.RemainingStops(snapshot.Stops, states)
            .Where(stop => stop.BookingId.HasValue || drivenKm is null || stop.RouteKm is null ||
                drivenKm.Value <= (double)stop.RouteKm.Value + 0.05).ToArray();
        var next = stops.FirstOrDefault();
        var type = next is null ? "Destination" :
            snapshot.Ride.DriverUserId == userId || next.BookingId == id ? next.StopType : "Stop";
        var tracking = new TrackingDto(snapshot.Ride.RideShareId, location, routeProgress?.RemainingMeters,
            routeProgress?.Fraction, type);
        return new(tracking, snapshot.Ride, stops);
    }

    private IQueryable<RideLiveStatus> Latest(int rideId, int userId) =>
        db.RideLiveStatuses.Where(row => row.RideShareId == rideId && row.UserId == userId &&
            row.ParticipantRole == "Driver" && row.BookingId == null && row.TrackingEndedAt == null)
            .OrderByDescending(row => row.LocationCapturedAt).ThenByDescending(row => row.LiveStatusId);

    private static DriverLocationDto? ToLocation(RideLiveStatus row, DateTime now, TrackingOptions settings) =>
        row.Latitude is { } lat && row.Longitude is { } lon && row.LocationAccuracyMeters is { } accuracy &&
        row.LocationCapturedAt is { } captured
            ? new(lat, lon, accuracy, row.HeadingDegrees, row.SpeedKmh,
                new DateTimeOffset(DateTime.SpecifyKind(captured, DateTimeKind.Utc)),
                (now - captured).TotalSeconds > settings.StaleAfterSeconds)
            : null;

    internal static bool Valid(DriverLocationInput sample, DateTime now, TrackingOptions settings) =>
        sample.Latitude is >= -90 and <= 90 && sample.Longitude is >= -180 and <= 180 &&
        sample.AccuracyMeters is > 0 && sample.AccuracyMeters <= settings.MaxAccuracyMeters &&
        (sample.HeadingDegrees is null or >= 0 and < 360) &&
        (sample.SpeedKmh is null || sample.SpeedKmh >= 0 && sample.SpeedKmh <= settings.MaxSpeedKmh) &&
        sample.CapturedAt is { } captured && (now - captured.UtcDateTime).TotalSeconds <= settings.MaxSampleAgeSeconds &&
        (captured.UtcDateTime - now).TotalSeconds <= settings.FutureSkewSeconds;

    internal static bool IsJump(double latitude, double longitude, double accuracy, DateTime previous,
        DriverLocationInput sample, TrackingOptions settings) =>
        RouteProgressService.DistanceMeters(latitude, longitude, sample.Latitude!.Value, sample.Longitude!.Value) >
        settings.MaxSpeedKmh / 3.6 * (sample.CapturedAt!.Value.UtcDateTime - previous).TotalSeconds +
        accuracy + sample.AccuracyMeters!.Value + settings.JumpSlackMeters;

    private static decimal Round(double value, int digits) => Math.Round((decimal)value, digits);
}

internal sealed record TrackingSnapshot(TrackingDto Tracking, RideShare Ride, IReadOnlyList<Stopover> Stops);
