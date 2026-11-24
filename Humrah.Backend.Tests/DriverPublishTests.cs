using System.Text.Json;
using fyp_Humrah.DTOs.Rides;
using fyp_Humrah.DTOs.Routing;
using fyp_Humrah.Services.RideManagement.DriverRide;
using Xunit;

namespace Humrah.Backend.Tests;

public class DriverPublishTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-11-22T10:00:00+05:00");
    private static readonly RoutePointDto Start = new(33.5, 73.1);
    private static readonly RoutePointDto Stop = new(33.6, 73.2);
    private static readonly RoutePointDto End = new(33.7, 73.3);
    private static readonly string RouteId = new('a', 64);
    private static readonly PublishRideRequest Request =
        new(7, new("Origin", Start), new("Destination", End), [new("Stop", Stop)],
            RouteId, Now.AddHours(1), [2, 1], 1000m, DetourToleranceKm: 0.5m);

    [Fact]
    public void RejectsInvalidRequestsBeforeDatabaseAccess()
    {
        Assert.True(DriverRideService.IsValid(Request, Now));
        Assert.False(DriverRideService.IsValid(Request with { DepartureAt = Now }, Now));
        Assert.False(DriverRideService.IsValid(Request with { SeatNumbers = [1, 1] }, Now));
        Assert.False(DriverRideService.IsValid(Request with { JourneyCost = 999.999m }, Now));
        Assert.False(DriverRideService.IsValid(Request with { Origin = new("Origin", new(91, 73)) }, Now));
    }

    [Fact]
    public void BuildsOneGraphWithOrderedStopsFreeSeatsAndPublicationEvent()
    {
        var route = new RouteCandidateDto(RouteId, 8000, 900, [Start, Stop, End], [new(2500, 300), new(5500, 600)]);
        var ride = DriverRideService.BuildRide(4, Request, route, Now);

        Assert.Equal(4, ride.DriverUserId);
        Assert.Equal("Published", ride.RideStatus);
        Assert.Equal("Public", ride.Visibility);
        Assert.Equal(8m, ride.RouteDistanceKm);
        Assert.Equal(0.5m, ride.DetourToleranceKm);
        Assert.Equal(Request.DepartureAt.UtcDateTime, ride.DepartureTime);
        var stop = Assert.Single(ride.Stopovers);
        Assert.Equal(1, stop.StopOrder);
        Assert.Equal(2.5m, stop.RouteKm);
        Assert.Equal(Request.DepartureAt.AddMinutes(5).UtcDateTime, stop.EstimatedArrivalTime);
        Assert.Equal(new int?[] { 1, 2 }, ride.RideSeats.Select(seat => seat.SeatNumber));
        Assert.All(ride.RideSeats, seat => Assert.Null(seat.BookingId));
        Assert.Equal("RidePublished", Assert.Single(ride.RideEvents).EventType);
        using var geometry = JsonDocument.Parse(ride.RouteGeometryJson!);
        Assert.Equal(73.1, geometry.RootElement.GetProperty("coordinates")[0][0].GetDouble());
    }
}
