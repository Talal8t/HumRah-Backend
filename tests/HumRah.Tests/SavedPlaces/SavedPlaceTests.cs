using fyp_Humrah.Services.SavedPlaces;
using Xunit;
namespace HumRah.Tests.SavedPlaces;
public class SavedPlaceTests
{
    [Fact]
    public void EmptyStopoversAreAnArray() =>
        Assert.Equal("[]", SavedPlacesService.ValidateStops([]));
    [Fact]
    public void SixthStopIsRejected() =>
        Assert.Throws<ArgumentException>(() => SavedPlacesService.ValidateStops(
            Enumerable.Range(0, 6).Select(_ => new SavedPoint { LocationName = "Test" }).ToList()));
    [Fact]
    public void InvalidCoordinateIsRejected() =>
        Assert.Throws<ArgumentException>(() => SavedPlacesService.ValidateStops(
            [new SavedPoint { LocationName = "Test", Latitude = 91 }]));
}
