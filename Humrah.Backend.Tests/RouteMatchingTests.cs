using fyp_Humrah.DTOs.Routing;
using fyp_Humrah.Services.Matching.RouteMatching;
using Xunit;

namespace Humrah.Backend.Tests;

public class RouteMatchingTests
{
    private readonly RouteMatchingService _matching = new();
    private const string Route = """
        {"type":"LineString","coordinates":[[73.0,33.55],[73.05,33.60],[73.10,33.60]]}
        """;

    [Fact]
    public void SelectsSlotsAroundSavedStops()
    {
        var slots = _matching.FindSlots(Route, new(33.575, 73.025), new(33.600, 73.075),
            [new(33.60, 73.05)]);
        Assert.Equal(new InsertionSlots(0, 1), slots);
    }

    [Fact]
    public void RejectsSavedStopsThatDisagreeWithGeometryOrder()
    {
        var slots = _matching.FindSlots(Route, new(33.575, 73.025), new(33.600, 73.075),
            [new(33.60, 73.09), new(33.60, 73.05)]);
        Assert.Null(slots);
    }

    [Fact]
    public void ProjectsPickupAndDropoffOntoDifferentOrderedLegs()
    {
        var match = _matching.Match(Route, new(33.575, 73.025), new(33.600, 73.075));

        Assert.NotNull(match);
        Assert.InRange(match.PickupOffsetMeters, 0, 0.1);
        Assert.InRange(match.DropoffOffsetMeters, 0, 0.1);
    }

    [Theory]
    [InlineData(33.600, 73.075, 33.575, 73.025)]
    [InlineData(33.620, 73.075, 33.600, 73.090)]
    [InlineData(33.575, 73.025, 33.575, 73.025)]
    public void RejectsReverseOutOfCorridorAndIdenticalPoints(double pLat, double pLon, double dLat, double dLon)
    {
        Assert.Null(_matching.Match(Route, new RoutePointDto(pLat, pLon), new RoutePointDto(dLat, dLon)));
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("null")]
    [InlineData("""{"type":"LineString","coordinates":[[73,33.5],["bad",33.7]]}""")]
    [InlineData("""{"type":"LineString","coordinates":[[73,33.5],[73,33.5]]}""")]
    public void SkipsCorruptAndDegenerateRoutes(string geometry)
    {
        Assert.Null(_matching.Match(geometry, new(33.575, 73.025), new(33.600, 73.075)));
    }
}
