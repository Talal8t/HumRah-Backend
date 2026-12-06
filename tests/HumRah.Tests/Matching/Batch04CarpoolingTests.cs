using fyp_Humrah.BusinessLogic.Matching;
using fyp_Humrah.Models;
using fyp_Humrah.Services.UserManagement.Profile;
using fyp_Humrah.Services.CostSharing.CostAllocation;
using Xunit;
using HumRah.Routing;

namespace HumRah.Tests.Matching;

public class Batch04CarpoolingTests
{
    [Fact]
    public void EmptyPreferenceAgreementIsValid()
    {
        // Agar dono ne preference select nahi ki, khali agreement bhi valid hai.
        Assert.True(PreferenceCompatibilityCalculator.IsGroupCompatible([[], []], [], 0));
        Assert.Empty(PreferenceCompatibilityCalculator.ResolveBooleanAgreement([[], []], [], [])!);
    }

    [Fact]
    public void DriverAloneCoversCost()
    {
        var result = new CostAllocationService().Allocate(10, 1000, 2, 0, []);
        Assert.Equal(1200m, result.DriverContribution);
        Assert.Empty(result.Passengers);
    }

    [Fact]
    public void HalfJourneyCostsOneQuarter()
    {
        // Doosra segment driver aur rider barabar share karte hain.
        var result = new CostAllocationService().Allocate(10, 1000, 0, 0,
            [new() { TripPlanId = 1, PickupRouteKm = 5, DropoffRouteKm = 10, Seats = 1 }]);
        Assert.Equal(250m, Assert.Single(result.Passengers).PayableAmount);
        Assert.Equal(750m, result.DriverContribution);
    }

    [Fact]
    public void OverlapConservesCostAndRespectsCap()
    {
        // Overlapping segment mein driver aur teen rider seats hain.
        var result = new CostAllocationService().Allocate(15, 1500, 1, 1,
            [
                new() { TripPlanId = 1, PickupRouteKm = 0, DropoffRouteKm = 10, Seats = 2, MaximumPayableAmount = 500.009m },
                new() { TripPlanId = 2, PickupRouteKm = 5, DropoffRouteKm = 15, Seats = 1 }
            ]);
        Assert.Equal(500m, result.Passengers[0].PayableAmount);
        Assert.Equal(408.33m, result.Passengers[1].PayableAmount);
        Assert.Equal(691.67m, result.DriverContribution);
        Assert.Equal(1600m, result.DriverContribution + result.Passengers.Sum(p => p.PayableAmount));
        Assert.All(result.Passengers, p => Assert.Equal(0m, p.PlatformFeeAmount));
    }

    [Fact]
    public void ProjectionChecksOrderAndDistance()
    {
        // GeoJSON mein longitude pehle aati hai.
        List<double[]> route = [[0, 0], [0.01, 0], [0.02, 0]];
        var start = new CoordinateDto { Longitude = 0.003, Latitude = 0 };
        var end = new CoordinateDto { Longitude = 0.016, Latitude = 0 };
        Assert.NotNull(PointToRouteCalculator.FindOrderedMatch(start, end, route, 50));
        Assert.Null(PointToRouteCalculator.FindOrderedMatch(end, start, route, 50));
        var far = new CoordinateDto { Longitude = 0.003, Latitude = 0.01 };
        Assert.Null(PointToRouteCalculator.FindOrderedMatch(far, end, route, 50));
        Assert.Null(PointToRouteCalculator.FindOrderedMatch(start, far, route, 50));
    }

    [Fact]
    public void GroupCannotOverrideStrictOrLockedSmoking()
    {
        var catalog = new Dictionary<int, Preference> { [3] = new() { ValueType = "Boolean" } };
        var driver = new JourneyPreference { PreferenceId = 3, BooleanValue = false };
        var flexible = new JourneyPreference { PreferenceId = 3, BooleanValue = true, AllowCompromise = true };
        var strict = new JourneyPreference { PreferenceId = 3, BooleanValue = true };
        var agreement = Assert.IsType<Dictionary<int, bool>>(
            PreferenceCompatibilityCalculator.ResolveBooleanAgreement([[driver], [flexible]], catalog, []));
        Assert.False(agreement[3]);
        Assert.Null(PreferenceCompatibilityCalculator.ResolveBooleanAgreement([[driver], [flexible], [strict]], catalog, []));
        Assert.Null(PreferenceCompatibilityCalculator.ResolveBooleanAgreement([[strict]], catalog, new Dictionary<int, bool> { [3] = false }));
    }

    [Theory]
    [InlineData(false, false, null)]
    [InlineData(false, true, true)]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    public void FlexibleParticipantCanAcceptTheOtherValue(
        bool driverFlexible, bool riderFlexible, bool? expectedAgreement)
    {
        // AC gaari ki capability hai. Baqi preferences mein flexible user adjust kar sakta hai.
        foreach (string code in JourneyPreferenceCatalog.AllowedCodes.Where(
            code => code != "DRIVER_AC_AVAILABLE"))
        {
            var catalog = new Dictionary<int, Preference>
            {
                [1] = new() { PreferenceId = 1, PreferenceCode = code, ValueType = "Boolean" }
            };
            var driver = new JourneyPreference
            {
                PreferenceId = 1, BooleanValue = true, AllowCompromise = driverFlexible
            };
            var rider = new JourneyPreference
            {
                PreferenceId = 1, BooleanValue = false, AllowCompromise = riderFlexible
            };

            Assert.Equal(expectedAgreement.HasValue,
                PreferenceCompatibilityCalculator.AreCompatible(driver, rider));
            var agreement = PreferenceCompatibilityCalculator.ResolveBooleanAgreement(
                [[driver], [rider]], catalog, []);
            Assert.Equal(expectedAgreement, agreement?[1]);
        }
    }

    [Fact]
    public void AirConditioningUsesDriverCapabilityAndPreservesLockedAgreement()
    {
        var catalog = new Dictionary<int, Preference>
        {
            [1] = new() { PreferenceId = 1, PreferenceCode = "DRIVER_AC_AVAILABLE", ValueType = "Boolean" }
        };
        var driver = new JourneyPreference { PreferenceId = 1, BooleanValue = false, AllowCompromise = true };
        var rider = new JourneyPreference { PreferenceId = 1, BooleanValue = true };

        // Flexible driver bhi aisi AC availability promise nahi kar sakta jo gaari mein nahi hai.
        Assert.Null(PreferenceCompatibilityCalculator.ResolveBooleanAgreement([[driver], [rider]], catalog, []));
        Assert.Null(PreferenceCompatibilityCalculator.ResolveBooleanAgreement([[], [rider]], catalog, []));

        rider.AllowCompromise = true;
        Assert.False(PreferenceCompatibilityCalculator.ResolveBooleanAgreement([[driver], [rider]], catalog, [])![1]);
        Assert.Empty(PreferenceCompatibilityCalculator.ResolveBooleanAgreement([[], [rider]], catalog, [])!);
        Assert.Null(PreferenceCompatibilityCalculator.ResolveBooleanAgreement(
            [[driver], [rider]], catalog, new Dictionary<int, bool> { [1] = true }));
    }
}
