using fyp_Humrah.BusinessLogic.Matching;
using fyp_Humrah.Data;
using fyp_Humrah.DTOs.Matching;
using fyp_Humrah.Models;
using HumRah.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;

namespace HumRah.Tests.Completion;

public class IndividualRiderFlexibilityTests
{
    [Theory]
    [InlineData(null, 500)]
    [InlineData(0d, 0)]
    [InlineData(750d, 750)]
    [InlineData(2000d, 1500)]
    public void SelectedValueRespectsDefaultAndEndpointCap(double? selected, double expected)
    {
        Assert.Equal(expected, new MatchingOptions().GetEffectiveRiderFlexibilityMeters(selected));
    }

    [Fact]
    public void ServerMaximumAlsoCapsStoredValuesAfterConfigChange()
    {
        var limits = new MatchingOptions { MaximumRiderLocationFlexibilityMeters = 800 };
        Assert.Equal(800d, limits.GetEffectiveRiderFlexibilityMeters(1300));
    }

    [Fact]
    public void BothEndpointsMustRespectTheSelectedLimit()
    {
        var limits = new MatchingOptions();
        var route = new List<double[]> { new[] { 73.02, 0d }, new[] { 73.10, 0d } };
        var pickup = new CoordinateDto { Latitude = 0, Longitude = 73.04 };
        var dropoff = new CoordinateDto { Latitude = 0, Longitude = 73.08 };
        double zero = limits.GetEffectiveRiderFlexibilityMeters(0);
        Assert.NotNull(PointToRouteCalculator.FindOrderedMatch(pickup, dropoff, route, zero));
        dropoff.Latitude = .001;
        Assert.Null(PointToRouteCalculator.FindOrderedMatch(pickup, dropoff, route, zero));
        double selected = limits.GetEffectiveRiderFlexibilityMeters(200);
        Assert.NotNull(PointToRouteCalculator.FindOrderedMatch(pickup, dropoff, route, selected));
        pickup.Latitude = .002;
        Assert.Null(PointToRouteCalculator.FindOrderedMatch(pickup, dropoff, route, selected));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EfOnlyMapsTheColumnWhenExplicitlyEnabled(bool enabled)
    {
        var options = new DbContextOptionsBuilder<customDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=fyp_Humrah_Test;Integrated Security=true").Options;
        using var db = new customDbContext(options, matching: Options.Create(new MatchingOptions
        {
            IndividualRiderFlexibilityEnabled = enabled
        }));
        var property = db.Model.FindEntityType(typeof(RiderTripPlan))!
            .FindProperty(nameof(RiderTripPlan.RiderLocationFlexibilityMeters));
        Assert.Equal(enabled, property != null);
        if (property != null) Assert.True(property.IsNullable);
    }
}
