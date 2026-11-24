using fyp_Humrah.DTOs.Routing;
using fyp_Humrah.Models;
using fyp_Humrah.Services.Common.RideTracking;
using Xunit;

namespace Humrah.Backend.Tests;

public sealed class TrackingTests
{
    [Fact]
    public void ValidatesCoordinatesTimeAndNoiseAllowance()
    {
        var now = DateTime.UtcNow;
        var options = new TrackingOptions();
        var fix = new DriverLocationInput(33.5, 73, 10, new DateTimeOffset(now));
        Assert.True(RideTrackingService.Valid(fix, now, options));
        Assert.False(RideTrackingService.Valid(fix with { Latitude = 91 }, now, options));
        Assert.False(RideTrackingService.Valid(fix with { AccuracyMeters = 120 }, now, options));
        Assert.False(RideTrackingService.Valid(fix with { CapturedAt = fix.CapturedAt!.Value.AddMinutes(-3) }, now, options));
        Assert.False(RideTrackingService.IsJump(33.5001, 73, 10, now.AddSeconds(-1), fix, options));
        Assert.True(RideTrackingService.IsJump(33.6, 73, 10, now.AddSeconds(-1), fix, options));
    }

    [Fact]
    public void ComputesProgressOnlyOnUsableGeometry()
    {
        const string route = """{"type":"LineString","coordinates":[[73,33.5],[73.1,33.5]]}""";
        var service = new RouteProgressService();
        var progress = service.Project(route, 10, new(33.5, 73.05), 200)!;
        Assert.Equal(0.5, progress.Fraction, 3);
        Assert.Equal(5000, progress.RemainingMeters, 1);
        Assert.Null(service.Project(route, 10, new(33.6, 73.05), 200));
        Assert.Null(service.Project("{}", 10, new(33.5, 73.05), 200));
    }

    [Fact]
    public void LifecycleControlsOrderedStopsAndEtaAddsRoadLegs()
    {
        var stops = new[] {
            new Stopover { StopOrder = 4, BookingId = 2, StopType = "Dropoff" },
            new Stopover { StopOrder = 2, BookingId = 2, StopType = "Pickup" },
            new Stopover { StopOrder = 1, BookingId = 1, StopType = "Pickup" },
            new Stopover { StopOrder = 3, BookingId = 1, StopType = "Dropoff" }
        };
        var remaining = RouteProgressService.RemainingStops(stops, new Dictionary<int, string?>
        {
            [1] = "Onboard", [2] = "Confirmed"
        });
        Assert.Equal(new[] { 2, 3, 4 }, remaining.Select(stop => stop.StopOrder!.Value));
        var now = DateTimeOffset.UtcNow;
        var route = new RouteCandidateDto("fixture", 300, 60, [], [new(100, 20), new(100, 40)]);
        Assert.Equal(new[] { now.AddSeconds(20), now.AddSeconds(60) }, EtaService.ArrivalTimes(route, 2, now));
    }
}
