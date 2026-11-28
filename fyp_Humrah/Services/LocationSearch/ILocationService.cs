using HumRah.Routing;

namespace HumRah.Locations
{
    public interface ILocationService
    {
        // Naam se locations search karna
        List<LocationDto> Search(string query);

        // Coordinates se nazdeeki location lena
        LocationDto? ReverseGeocode(
            CoordinateDto point
        );
    }
}