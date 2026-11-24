using fyp_Humrah.DTOs.Routing;
using fyp_Humrah.Services.Routing;
using Xunit;

namespace Humrah.Backend.Tests;

public sealed class BookingItineraryTests
{
    private static readonly RoutePointDto Origin = new(33.50, 73.01);
    private static readonly RoutePointDto Pickup = new(33.51, 73.02);
    private static readonly RoutePointDto Existing = new(33.52, 73.03);
    private static readonly RoutePointDto Dropoff = new(33.53, 73.04);
    private static readonly RoutePointDto Destination = new(33.54, 73.05);
    private static readonly DateTimeOffset Departure = DateTimeOffset.Parse("2026-11-22T08:00:00Z");
    private static readonly BookingItineraryRequest Request =
        new(Origin, Destination, [new(Existing, Departure.AddMinutes(3))],
            Pickup, Dropoff, 0, 1, Departure, 5000, 500);

    [Theory]
    [InlineData(1)]
    [InlineData(0)]
    public async Task InsertsStopsWithoutReorderingTheExistingItinerary(int dropoffSlot)
    {
        var provider = new RoutingFixture();
        var result = await new BookingItineraryService(provider).EvaluateAsync(
            Request with { DropoffSlot = dropoffSlot }, default);

        RoutePointDto[] expected = dropoffSlot == 1 ? [Pickup, Existing, Dropoff] : [Pickup, Dropoff, Existing];
        Assert.Equal(expected, provider.Request!.Stopovers);
        var itinerary = Assert.IsType<BookingItinerary>(result.Itinerary);
        Assert.Equal(0, itinerary.PickupIndex);
        Assert.Equal(dropoffSlot + 1, itinerary.DropoffIndex);
        Assert.Equal(Departure.AddMinutes(3), itinerary.Arrivals[2]);
    }

    [Fact]
    public async Task RejectsRoadDetourOverDriverLimit()
    {
        var provider = new RoutingFixture { DistanceMeters = 5501 };
        var result = await new BookingItineraryService(provider).EvaluateAsync(Request, default);
        Assert.Equal(BookingItineraryError.ExcessDetour, result.Error);
    }

    [Fact]
    public async Task RejectsExistingCommitmentBreach()
    {
        var request = Request with { ExistingStops = [new(Existing, Departure.AddSeconds(119))] };
        var result = await new BookingItineraryService(new RoutingFixture()).EvaluateAsync(request, default);
        Assert.Equal(BookingItineraryError.ExistingCommitmentMissed, result.Error);
    }

    [Fact]
    public async Task RejectsReverseSlotsBeforeCallingRouting()
    {
        var provider = new RoutingFixture();
        var result = await new BookingItineraryService(provider).EvaluateAsync(
            Request with { PickupSlot = 1, DropoffSlot = 0 }, default);
        Assert.Equal(BookingItineraryError.InvalidInput, result.Error);
        Assert.Null(provider.Request);
    }

    [Theory]
    [InlineData(RoutePreviewError.NoRoute, BookingItineraryError.NoRoute)]
    [InlineData(RoutePreviewError.Timeout, BookingItineraryError.ProviderTimeout)]
    [InlineData(RoutePreviewError.Unavailable, BookingItineraryError.ProviderUnavailable)]
    public async Task PreservesProviderFailureCategory(RoutePreviewError error, BookingItineraryError expected)
    {
        var result = await new BookingItineraryService(new RoutingFixture { Error = error })
            .EvaluateAsync(Request, default);
        Assert.Equal(expected, result.Error);
    }

    [Fact]
    public async Task EndpointPickupAndDropoffPreserveZeroLegsAndStopArrivalTimes()
    {
        var provider = new RoutingFixture();
        var result = await new BookingItineraryService(provider).EvaluateAsync(
            Request with { Pickup = Origin, Dropoff = Destination }, default);

        Assert.Equal(new[] { Existing }, provider.Request!.Stopovers);
        var itinerary = Assert.IsType<BookingItinerary>(result.Itinerary);
        Assert.Equal(4, itinerary.Route.Legs.Count);
        Assert.Equal(0, itinerary.Route.Legs[0].DistanceMeters);
        Assert.Equal(0, itinerary.Route.Legs[3].DistanceMeters);
        Assert.Equal(Departure, itinerary.Arrivals[0]);
        Assert.Equal(Departure.AddMinutes(1), itinerary.Arrivals[1]);
        Assert.Equal(Departure.AddMinutes(2), itinerary.Arrivals[2]);
        Assert.Equal(0, itinerary.PickupIndex);
        Assert.Equal(2, itinerary.DropoffIndex);
    }

    private sealed class RoutingFixture : IRoutingService
    {
        public RoutePreviewRequest? Request { get; private set; }
        public double DistanceMeters { get; init; } = 5400;
        public RoutePreviewError? Error { get; init; }

        public Task<RoutePreviewResult> PreviewAsync(RoutePreviewRequest request, CancellationToken cancellationToken)
        {
            Request = request;
            if (Error is not null)
                return Task.FromResult(new RoutePreviewResult(null, Error));

            var legs = Enumerable.Repeat(new RouteLegDto(1350, 60), request.Stopovers!.Count + 1).ToArray();
            var route = new RouteCandidateDto("test", DistanceMeters, 240, [Origin, Destination], legs);
            return Task.FromResult(new RoutePreviewResult(new("fixture", Departure, route.Id, [route]), null));
        }
    }
}
