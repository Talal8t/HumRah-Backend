using fyp_Humrah.BusinessLogic.Matching;
using fyp_Humrah.DTOs.Matching;
using HumRah.Routing;
using Microsoft.Extensions.Options;
using Xunit;

namespace HumRah.Tests.Completion;

public class PlannedStopRouteTests
{
    [Fact]
    public async Task NearbyStopsUseOneDirectBaseline()
    {
        var routing = new TestRouting(24_000);
        var result = await Service(routing).GetRoutesAsync(Request(Point(33.60, 73.05), Point(33.60, 73.08)));
        Assert.Equal(24_000d, Assert.Single(result.Routes).DistanceMeters);
        Assert.Equal(2, routing.Calls.Count);
        Assert.Empty(routing.Calls[0].Stopovers!);
        Assert.True(routing.Calls[0].IncludeAlternatives);
    }

    [Fact]
    public async Task SecondStopCannotExtendFirstStopsCorridor()
    {
        var routing = new TestRouting(20_000);
        var error = await Assert.ThrowsAsync<RoutingException>(() =>
            Service(routing).GetRoutesAsync(Request(Point(33.62, 73.06), Point(33.64, 73.06))));
        Assert.Contains("Stopover 2", error.Message);
        Assert.Single(routing.Calls);
    }

    [Theory]
    [InlineData(25_001, 20_000, "5 km")]
    [InlineData(120_001, 100_000, "20 km")]
    public async Task CumulativeExtraDistanceUsesTheLowerLimit(int proposed, int baseline, string limit)
    {
        var routing = new TestRouting(proposed, baseline);
        var error = await Assert.ThrowsAsync<RoutingException>(() =>
            Service(routing).GetRoutesAsync(Request(Point(33.60, 73.05), Point(33.60, 73.08))));
        Assert.Contains(limit, error.Message);
        Assert.Equal(2, routing.Calls.Count);
    }

    [Fact]
    public async Task SelectedDirectAlternativeDefinesTheCorridor()
    {
        var request = Request(Point(33.64, 73.06));
        request.BaselineRouteIndex = 1;
        var routing = new TestRouting(24_000);
        await Service(routing).GetRoutesAsync(request);
        request.BaselineRouteIndex = 0;
        await Assert.ThrowsAsync<RoutingException>(() => Service(routing).GetRoutesAsync(request));
    }

    [Fact]
    public async Task UnknownBaselineOptionIsRejected()
    {
        var request = Request(Point(33.60, 73.06));
        request.BaselineRouteIndex = 8;
        var error = await Assert.ThrowsAsync<RoutingException>(() =>
            Service(new TestRouting(24_000)).GetRoutesAsync(request));
        Assert.Contains("Original route option is unavailable", error.Message);
    }

    [Fact]
    public void ConfiguredRiderFlexibilityAppliesToBothEndpoints()
    {
        var options = new MatchingOptions();
        var geometry = new List<double[]> { new[] { 73.02, 33.60 }, new[] { 73.10, 33.60 } };
        var nearbyPickup = Point(33.603, 73.04);
        var nearbyDropoff = Point(33.603, 73.08);
        var distantPickup = Point(33.606, 73.04);
        var distantDropoff = Point(33.606, 73.08);
        double limit = options.EffectiveRiderLocationFlexibilityMeters;
        Assert.NotNull(PointToRouteCalculator.FindOrderedMatch(nearbyPickup, nearbyDropoff, geometry, limit));
        Assert.Null(PointToRouteCalculator.FindOrderedMatch(distantPickup, nearbyDropoff, geometry, limit));
        Assert.Null(PointToRouteCalculator.FindOrderedMatch(nearbyPickup, distantDropoff, geometry, limit));
        options.RiderLocationFlexibilityMeters = 1_000;
        Assert.NotNull(PointToRouteCalculator.FindOrderedMatch(distantPickup, distantDropoff, geometry,
            options.EffectiveRiderLocationFlexibilityMeters));
    }

    private static PlannedStopRouteService Service(TestRouting routing) =>
        new(routing, Options.Create(new MatchingOptions()));

    private static CoordinateDto Point(double lat, double lon) => new() { Latitude = lat, Longitude = lon };

    private static RouteRequestDto Request(params CoordinateDto[] stops) => new()
    {
        Pickup = Point(33.60, 73.02), Destination = Point(33.60, 73.10),
        Stopovers = stops.Cast<CoordinateDto?>().ToList()
    };

    private sealed class TestRouting(double plannedMeters, double baselineMeters = 20_000) : IRoutingService
    {
        public List<RouteRequestDto> Calls { get; } = [];

        public Task<RouteResponseDto> GetRoutesAsync(RouteRequestDto request, CancellationToken ct = default)
        {
            Calls.Add(request);
            return Task.FromResult(new RouteResponseDto
            {
                Routes = request.Stopovers?.Count > 0
                    ? [Route(0, plannedMeters, 33.60)]
                    : [Route(0, baselineMeters, 33.60), Route(1, baselineMeters, 33.64)]
            });
        }

        private static RouteOptionDto Route(int index, double meters, double latitude) => new()
        {
            RouteIndex = index, DistanceMeters = meters,
            Geometry = new() { Coordinates = [new[] { 73.02, latitude }, new[] { 73.10, latitude }] }
        };
    }
}
