using System.ComponentModel.DataAnnotations;

using HumRah.Routing;

using fyp_Humrah.DTOs.DriverRide;

namespace fyp_Humrah.DTOs.RiderTripPlan
{
    public class CreateTripPlanDto
    {
        // Rider ki pickup location ka naam
        [Required]
        [StringLength(200)]
        public string Origin { get; set; } = "";

        // Rider ki destination ka naam
        [Required]
        [StringLength(200)]
        public string Destination { get; set; } = "";

        // Pickup ke coordinates
        [Required]
        public CoordinateDto? Pickup { get; set; }

        // Destination ke coordinates
        [Required]
        public CoordinateDto? DropOff { get; set; }

        // Rider kitni jaldi departure chahta hai
        
        public DateTimeOffset? DepartureWindowStart
        {
            get;
            set;
        }

        // Rider abhi jana chahta hai ya baad mein
        public string TripMode { get; set; } = "Scheduled";
        // Rider kitni dair tak departure accept karega
        
        public DateTimeOffset? DepartureWindowEnd
        {
            get;
            set;
        }

        // Trip plan kab expire hoga
        public DateTimeOffset? ExpiresAt { get; set; }

        // Rider ko kitni seats chahiye
        [Range(1, 10)]
        public int RequiredSeats { get; set; }

        public double? RiderLocationFlexibilityMeters { get; set; }

        // Rider ke luggage bags
        [Range(0, short.MaxValue)]
        public short LuggageBags { get; set; }

        // Journey ki specific preferences
        public List<RidePreferenceInputDto> Preferences
        {
            get;
            set;
        } = new List<RidePreferenceInputDto>();
    }
}