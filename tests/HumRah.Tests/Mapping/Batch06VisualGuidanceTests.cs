using fyp_Humrah.BusinessLogic.Matching;
using HumRah.Routing;
using Xunit;

namespace HumRah.Tests.Mapping;

public class Batch06VisualGuidanceTests
{
    [Fact]
    public void UpcomingTurnAndArrivalUseRemainingStepDistances()
    {
        // Dono steps barabar geometry length rakhte hain; in ke road costs alag hain.
        var route = BuildRoute();
        var initial = VisualGuidanceCalculator.Calculate(route, 0, 5, 7, "Pickup");
        Assert.NotNull(initial);
        Assert.Equal("turn", initial.ManeuverType);
        Assert.Equal("left", initial.Modifier);
        Assert.Equal("Test road", initial.RoadName);
        Assert.Equal(100, initial.DistanceToManeuverMeters);
        Assert.Equal(250, initial.RemainingDrivingDistanceMeters);
        Assert.Equal(50, initial.RemainingDrivingSeconds);
        double length = NavigationProgressCalculator.GetLength(route.Geometry.Coordinates);
        var passed = VisualGuidanceCalculator.Calculate(route, length * 0.75, 5, 7, "Pickup");
        Assert.NotNull(passed);
        Assert.Equal("arrive", passed.ManeuverType);
        Assert.InRange(Assert.IsType<double>(passed.RemainingDrivingDistanceMeters), 74.9, 75.1);
        var arrived = VisualGuidanceCalculator.Calculate(route, length, 5, 7, "Pickup");
        Assert.NotNull(arrived);
        Assert.Equal("NearStop", arrived.Status);
        Assert.Equal(0, arrived.RemainingDrivingDistanceMeters);
    }

    [Fact]
    public void OldOrDisconnectedGeometryCannotProduceGuidance()
    {
        var route = BuildRoute();
        route.Legs[0].Steps[1].Geometry.Coordinates[0] = [1, 0];
        Assert.False(VisualGuidanceCalculator.IsValid(route));
        Assert.Null(VisualGuidanceCalculator.Calculate(route, 0, null, null, "Destination"));
        route.Legs[0].Steps.Clear();
        Assert.False(VisualGuidanceCalculator.IsValid(route));
    }

    private static RouteOptionDto BuildRoute()
    {
        double[] a = [0, 0], b = [0.001, 0], c = [0.002, 0];
        return new RouteOptionDto
        {
            DistanceMeters = 250,
            DurationSeconds = 50,
            Geometry = new RouteGeometryDto { Coordinates = [a, b, c] },
            Legs = [new RouteLegDto
            {
                DistanceMeters = 250,
                DurationSeconds = 50,
                Steps =
                [
                    Step("depart", a, [a, b], 100, 20),
                    Step("turn", b, [b, c], 150, 30),
                    Step("arrive", c, [c], 0, 0)
                ]
            }]
        };
    }

    private static RouteStepDto Step(string type, double[] position, List<double[]> points,
        double distance, double seconds) =>
        new()
        {
            ManeuverType = type,
            Modifier = type == "turn" ? "left" : "",
            Name = "Test road",
            ManeuverLocation = position.ToList(),
            Geometry = new RouteGeometryDto { Coordinates = points },
            DistanceMeters = distance,
            DurationSeconds = seconds
        };
}
