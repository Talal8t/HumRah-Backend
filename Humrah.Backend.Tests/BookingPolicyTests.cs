using fyp_Humrah.Services.Booking.SeatAllocation;
using fyp_Humrah.Services.CostSharing.CostAllocation;
using Xunit;

namespace Humrah.Backend.Tests;

public class BookingPolicyTests
{
    private readonly CostAllocationService _costs = new();
    private readonly SeatAllocationService _seats = new();

    [Fact]
    public void RiderOnlyPaysForSharedDistance()
    {
        var result = _costs.Allocate(1000m, [new(10m, []), new(10m, [17])]);

        Assert.Equal(250m, Assert.Single(result.Riders).Charge);
        Assert.Equal(750m, result.DriverContribution);
        Assert.Equal(new[] { 500m, 500m }, result.Segments.Select(segment => segment.AllocatedCost));
    }

    [Fact]
    public void UsesDistanceAndOccupancyAndReconcilesCents()
    {
        var result = _costs.Allocate(100m, [new(1m, [1]), new(2m, [2, 1])]);

        Assert.Equal(new[] { 38.88m, 22.22m }, result.Riders.Select(rider => rider.Charge));
        Assert.Equal(38.90m, result.DriverContribution);
        Assert.Equal(100m, result.Segments.Sum(segment => segment.AllocatedCost));
        Assert.Equal(100m, result.DriverContribution + result.Riders.Sum(rider => rider.Charge));
    }

    [Fact]
    public void AcceptedQuotesCapFinalCharges()
    {
        var result = _costs.Allocate(100m, [new(5m, [1, 2])],
            new Dictionary<int, decimal> { [1] = 15.50m, [2] = 40m });

        Assert.Equal(new[] { 15.50m, 33.33m }, result.Riders.Select(rider => rider.Charge));
        Assert.Equal(51.17m, result.DriverContribution);
    }

    [Fact]
    public void FinalCostRejectsMissingAcceptedQuote()
    {
        Assert.Throws<ArgumentException>(() =>
            _costs.Allocate(100m, [new(5m, [1, 2])], new Dictionary<int, decimal> { [1] = 20m }));
    }

    [Fact]
    public void SoloJourneyCostsFallEntirelyToDriver()
    {
        var result = _costs.Allocate(100m, [new(5m, [])]);

        Assert.Empty(result.Riders);
        Assert.Equal(100m, result.DriverContribution);
    }

    [Fact]
    public void RejectsInvalidMoneyDistanceAndDuplicateOccupants()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _costs.Allocate(1.001m, [new(1m, [])]));
        Assert.Throws<ArgumentException>(() => _costs.Allocate(10m, [new(0m, [])]));
        Assert.Throws<ArgumentException>(() => _costs.Allocate(10m, [new(1m, [3, 3])]));
    }

    [Fact]
    public void SeatSelectionHonorsAvailablePreferencesAndFillsGapsInOrder()
    {
        Assert.Equal(new[] { 4, 1 }, _seats.SelectSeats([4, 2, 1], 2, [3, 4]));
        Assert.Equal(new[] { 1, 2 }, _seats.SelectSeats([4, 2, 1], 2));
    }

    [Fact]
    public void UnavailableSeatsStayUnavailableAndShortageReturnsNoPartialAllocation()
    {
        Assert.Equal(new[] { 2 }, _seats.SelectSeats([2], 1, [1]));
        Assert.Empty(_seats.SelectSeats([2], 2));
    }
}
