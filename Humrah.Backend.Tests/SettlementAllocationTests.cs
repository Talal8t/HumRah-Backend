using fyp_Humrah.Models;
using fyp_Humrah.Services.CostSharing.CostAllocation;
using fyp_Humrah.Services.CostSharing.CostFinalization;
using Xunit;

namespace Humrah.Backend.Tests;

public sealed class SettlementAllocationTests
{
    [Fact]
    public void SplitsSecondHalfOfThousandRupeeRide()
    {
        var ride = Ride([(1, 5, "Pickup"), (1, 10, "Dropoff")], [1]);
        var plan = SettlementAllocation.Build(ride, [new() { BookingId = 1 }], new CostAllocationService())!;
        Assert.Equal(250m, plan.Bookings[1].Calculated);
        Assert.Equal(750m, ride.JourneyCost - plan.Bookings[1].Calculated);
        Assert.Equal(1000m, plan.Segments.Sum(segment => segment.EligibleCost));
    }

    [Theory]
    [InlineData(true, "166.66", "166.66")]
    [InlineData(false, "150.00", "150.00")]
    public void CountsOccupantsOnlyAcrossTheirOwnLegs(bool overlap, string first, string second)
    {
        var ride = Ride(overlap
            ? [(1, 1, "Pickup"), (2, 3, "Pickup"), (1, 5, "Dropoff"), (2, 7, "Dropoff")]
            : [(1, 1, "Pickup"), (1, 4, "Dropoff"), (2, 5, "Pickup"), (2, 8, "Dropoff")], [1, 2]);
        var plan = SettlementAllocation.Build(ride, [new() { BookingId = 1 }, new() { BookingId = 2 }],
            new CostAllocationService())!;
        Assert.Equal(decimal.Parse(first, System.Globalization.CultureInfo.InvariantCulture), plan.Bookings[1].Calculated);
        Assert.Equal(decimal.Parse(second, System.Globalization.CultureInfo.InvariantCulture), plan.Bookings[2].Calculated);
    }

    [Fact]
    public void RejectsBackwardsDistanceAndDuplicateSeatInventory()
    {
        var ride = Ride([(1, 8, "Pickup"), (1, 6, "Dropoff")], [1]);
        Assert.Null(SettlementAllocation.Build(ride, [new() { BookingId = 1 }], new CostAllocationService()));
        ride = Ride([(1, 1, "Pickup"), (1, 8, "Dropoff")], [1, 1]);
        ride.RideSeats.Last().SeatNumber = 1;
        Assert.Null(SettlementAllocation.Build(ride, [new() { BookingId = 1 }], new CostAllocationService()));
    }

    private static RideShare Ride((int BookingId, decimal Km, string Type)[] stops, int[] seats) => new()
    {
        RouteDistanceKm = 10m,
        JourneyCost = 1000m,
        Stopovers = stops.Select((stop, index) => new Stopover { BookingId = stop.BookingId,
            StopOrder = index + 1, RouteKm = stop.Km, StopType = stop.Type }).ToList(),
        RideSeats = seats.Select((bookingId, index) => new RideSeat { BookingId = bookingId, SeatNumber = index + 1 }).ToList()
    };
}
