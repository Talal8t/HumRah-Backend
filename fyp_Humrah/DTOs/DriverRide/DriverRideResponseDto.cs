using HumRah.Routing;

namespace fyp_Humrah.DTOs.DriverRide
{
    public class DriverRideResponseDto
    {
        // Published ride ki ID
        public int RideShareId { get; set; }

        // Driver aur vehicle ki IDs
        public int DriverUserId { get; set; }

        public int? VehicleId { get; set; }

        // Ride ki locations
        public string Origin { get; set; } = "";

        public string Destination { get; set; } = "";
        public string RideMode { get; set; } = "";

        // Ride ke coordinates
        public CoordinateDto? Pickup { get; set; }
            = new CoordinateDto();

        public CoordinateDto? DropOff { get; set; }
            = new CoordinateDto();

        // OSRM se calculated distance
        public decimal? RouteDistanceKm { get; set; }

        // Map par route draw karne ke liye geometry
        public RouteGeometryDto? Geometry { get; set; }
            = new RouteGeometryDto();

        // Ride ka departure time
        public DateTime? DepartureTime { get; set; }

        // Total aur available seats
        public int TotalSeats { get; set; }

        public int AvailableSeats { get; set; }

        // Luggage aur detour details
        public short LuggageCapacity { get; set; }

        public decimal DetourToleranceKm { get; set; }

        // Journey cost calculation ke baad set hogi
        public decimal? JourneyCost { get; set; }

        // Ride ka current status
        public string RideStatus { get; set; } = "";

        // Ride ki visibility
        public string Visibility { get; set; } = "";
        public int? GroupId { get; set; }
        public int? GroupScheduleId { get; set; }

        // Ride ke stopovers
        public List<RideStopoverResponseDto> Stopovers { get; set; }
            = new List<RideStopoverResponseDto>();

        // Concurrent updates manage karne ke liye
        public byte[] RowVersion { get; set; }
            = Array.Empty<byte>();
        // Ride ki saved preferences
        public List<RidePreferenceInputDto> Preferences { get; set; }
            = new List<RidePreferenceInputDto>();
    }

    public class RideStopoverResponseDto
    {
        public int StopoverId { get; set; }

        public string LocationName { get; set; } = "";

        public double Latitude { get; set; }

        public double Longitude { get; set; }

        // Stop ka sequence number
        public int StopOrder { get; set; }

        // Pickup se stopover tak ka total fasla
        public decimal RouteKm { get; set; }

        // Estimated arrival time
        public DateTime? EstimatedArrivalTime { get; set; }
    }
}
