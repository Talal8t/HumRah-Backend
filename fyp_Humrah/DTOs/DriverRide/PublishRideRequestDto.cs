using HumRah.Routing;
using System.ComponentModel.DataAnnotations;

namespace fyp_Humrah.DTOs.DriverRide
{
    public class PublishRideRequestDto
    {
        public int? GroupId { get; set; }
        public int? GroupScheduleId { get; set; }
        public string Visibility { get; set; } = "Public";

        // Driver ki selected vehicle
        [Range(1, int.MaxValue)]
        public int VehicleId { get; set; }

        // Pickup location ka naam
        [Required]
        [StringLength(200)]
        public string Origin { get; set; } = "";

        // Destination ka naam
        [Required]
        [StringLength(200)]
        public string Destination { get; set; } = "";

        // Pickup ke coordinates
        [Required]
        public CoordinateDto? Pickup { get; set; }

        // Destination ke coordinates
        [Required]
        public CoordinateDto? DropOff { get; set; }

        // Driver ka selected route index
        [Range(0, int.MaxValue)]
        public int SelectedRouteIndex { get; set; }
        // Instant ya Scheduled ride
        public string RideMode { get; set; } = "Scheduled";

        // Selected route ki preview geometry
        [Required]
        public List<double[]>? SelectedRouteCoordinates { get; set; }

        // Driver ke intermediate stops
        public List<DriverStopoverDto> Stopovers { get; set; }= new List<DriverStopoverDto>();

        // Ride start hone ka time
        public DateTimeOffset? DepartureTime { get; set; }

        // Kitni passenger seats offer karni hain
        [Range(1, int.MaxValue)]
        public int AvailableSeats { get; set; }

        // Luggage bags ki capacity
        [Range(0, short.MaxValue)]
        public short LuggageCapacity { get; set; }

        // Driver kitna extra fasla travel kar sakta hai
        [Range(0, 100)]
        public decimal? DetourToleranceKm { get; set; }

        // Stops ke saath wohi original alternative index bhejo jo preview mein use hua.
        public int BaselineRouteIndex { get; set; }

        // Ride ke specific preferences
        public List<RidePreferenceInputDto> Preferences { get; set; }
            = new List<RidePreferenceInputDto>();
    }

    public class DriverStopoverDto
    {
        // Stopover ka naam
        [Required]
        [StringLength(200)]
        public string LocationName { get; set; } = "";

        // Stopover ke coordinates
        [Required]
        public CoordinateDto? Location { get; set; }
    }

    public class RidePreferenceInputDto
    {
        // Preference ki database ID
        [Range(1, int.MaxValue)]
        public int PreferenceId { get; set; }

        // Boolean preference ki original value
        public bool? BooleanValue { get; set; }

        // Numeric preference ki original value
        public int? NumberValue { get; set; }

        // User compromise karna chahta hai ya nahi
        public bool AllowCompromise { get; set; } = false;
    }
}
