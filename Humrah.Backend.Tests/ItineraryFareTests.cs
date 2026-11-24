using fyp_Humrah.DTOs.Routing;
using fyp_Humrah.Services.CostSharing.CostEstimation;
using fyp_Humrah.Services.Routing;
using Xunit;

namespace Humrah.Backend.Tests;

public sealed class ItineraryFareTests
{
    [Fact]
    public void ChargesOnlyForLegsBetweenPickupAndDropoff()
    {
        var itinerary = Itinerary([5000, 5000, 0], 0, 1);
        var quote = new ItineraryFareCalculator().Calculate(1000m, itinerary, 1, []);
        Assert.Equal(250m, quote.Amount);
        Assert.Equal(5m, quote.SharedDistanceKm);
        Assert.Equal(750m, quote.Breakdown.DriverContribution);
    }

    [Fact]
    public void AccountsForOverlapAndAllSeatsInRiderParty()
    {
        var itinerary = Itinerary([1000, 2000, 3000, 4000, 0], 0, 2);
        var quote = new ItineraryFareCalculator().Calculate(1000m, itinerary, 2, [new(1, 3, 1)]);
        Assert.Equal(283.32m, quote.Amount);
        Assert.Equal(5m, quote.SharedDistanceKm);
        Assert.Equal(1000m, quote.Breakdown.DriverContribution + quote.Breakdown.Riders.Sum(item => item.Charge));
    }

    [Fact]
    public void RejectsZeroRoadDistanceBetweenPickupAndDropoff()
    {
        var itinerary = Itinerary([1000, 0, 1000], 0, 1);
        Assert.Throws<ArgumentException>(() => new ItineraryFareCalculator().Calculate(100m, itinerary, 1, []));
    }

    private static BookingItinerary Itinerary(int[] meters, int pickup, int dropoff) =>
        new(new RouteCandidateDto("route", meters.Sum(), 100, [],
            meters.Select(distance => new RouteLegDto(distance, 1)).ToArray()), [], pickup, dropoff, []);
}
