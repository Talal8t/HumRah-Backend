using System.Net;
using fyp_Humrah.BusinessLogic.Matching;
using HumRah.Locations;
using HumRah.Routing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace HumRah.Tests.Mapping;

public class Batch03MappingTests
{
    private static CoordinateDto Point(double lat, double lon) =>
        new() { Latitude = lat, Longitude = lon };

    [Fact]
    public void Haversine_UsesMetersAndIsSymmetric()
    {
        // Equator par ek degree ka fasla taqriban 111.195 km hai.
        var a = Point(0, 0);
        var b = Point(0, 1);
        Assert.Equal(0, DistanceCalculator.CalculateMeters(a, a));
        double meters = DistanceCalculator.CalculateMeters(a, b);
        Assert.InRange(meters, 111194, 111196);
        Assert.InRange(Math.Abs(meters - DistanceCalculator.CalculateMeters(b, a)), 0, 1e-8);
    }

    [Theory]
    [InlineData(91, 0)]
    [InlineData(0, -181)]
    [InlineData(double.NaN, 0)]
    [InlineData(0, double.PositiveInfinity)]
    public void InvalidGeographicCoordinatesAreRejected(double lat, double lon)
    {
        Assert.False(DistanceCalculator.IsValidCoordinate(Point(lat, lon)));
        Assert.Throws<ArgumentException>(() => DistanceCalculator.CalculateMeters(Point(0, 0), Point(lat, lon)));
    }

    [Fact]
    public void ProjectionAndSlicingPreserveRouteDirection()
    {
        List<double[]> line = [[0, 0], [0.01, 0], [0.02, 0]];
        var path = Assert.IsType<RoutePath>(RoutePath.Create(line));
        var point = Point(0.001, 0.005);
        double length = NavigationProgressCalculator.GetLength(line);
        Assert.InRange(length, 2223, 2225);
        var projection = Assert.IsType<NavigationProjection>(NavigationProgressCalculator.Project(point, line, 0, length));
        Assert.InRange(projection.AlongMeters, 555, 557);
        Assert.InRange(projection.DistanceMeters, 111, 112);
        var slice = Assert.IsType<RoutePath>(path.Slice(length / 4, 3 * length / 4));
        Assert.InRange(slice.LengthMeters, 1111, 1113);
        Assert.True(slice.Points[0].Longitude < slice.Points[^1].Longitude);
        line.Reverse();
        var reverse = Assert.IsType<NavigationProjection>(NavigationProgressCalculator.Project(point, line, 0, length));
        Assert.InRange(reverse.AlongMeters, 1667, 1669);
    }

    [Fact]
    public void EmptyDegenerateAndDuplicateGeometry()
    {
        Assert.Null(RoutePath.Create([]));
        Assert.Null(RoutePath.Create([[0, 0], [0, 0]]));
        Assert.Throws<ArgumentException>(() => NavigationProgressCalculator.GetLength([]));
        Assert.Equal(0, NavigationProgressCalculator.GetLength([[0, 0], [0, 0]]));
        var path = Assert.IsType<RoutePath>(RoutePath.Create([[0, 0], [0, 0], [0.001, 0]]));
        Assert.InRange(path.LengthMeters, 111, 112);
    }

    [Theory]
    [InlineData("malformed", 502)]
    [InlineData("no-route", 422)]
    [InlineData("unavailable", 503)]
    [InlineData("timeout", 504)]
    public async Task OsrmFailuresAreMappedWithoutSharedServiceChanges(string mode, int expected)
    {
        using var client = new HttpClient(new StubOsrm(mode))
        {
            BaseAddress = new Uri("http://127.0.0.1:1"),
            Timeout = TimeSpan.FromMilliseconds(200)
        };
        var limits = Microsoft.Extensions.Options.Options.Create(new fyp_Humrah.DTOs.Matching.MatchingOptions());
        var controller = new RoutingController(new PlannedStopRouteService(new OsrmRoutingService(client), limits), limits);
        var result = Assert.IsAssignableFrom<ObjectResult>(await controller.GetRoutes(
            new RouteRequestDto { Pickup = Point(33.59, 73.05), Destination = Point(33.7, 73.05) },
            CancellationToken.None));
        Assert.Equal(expected, result.StatusCode);
    }

    [Fact]
    public void MissingLocationDatabaseReturnsUnavailable()
    {
        // Read-only SQLite missing path ko create nahi karega.
        var missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "missing.db");
        var config = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["LocationSearch:DatabasePath"] = missing }).Build();
        var controller = new LocationsController(new LocationService(config), NullLogger<LocationsController>.Instance);
        Assert.Equal(503, Assert.IsType<ObjectResult>(controller.Search("Rawalpindi")).StatusCode);
        Assert.Equal(503, Assert.IsType<ObjectResult>(controller.ReverseGeocode(33.6, 73.05)).StatusCode);
        Assert.False(File.Exists(missing));
    }

    private sealed class StubOsrm(string mode) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            switch (mode)
            {
                case "unavailable": throw new HttpRequestException("Synthetic connection refusal");
                case "timeout": await Task.Delay(Timeout.Infinite, cancellationToken); break;
            }
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(mode == "no-route" ? """{"code":"NoRoute"}""" : "{")
            };
        }
    }
}
