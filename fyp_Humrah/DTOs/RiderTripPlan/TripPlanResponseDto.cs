using HumRah.Routing;

using fyp_Humrah.DTOs.DriverRide;

namespace fyp_Humrah.DTOs.RiderTripPlan
{
    public class TripPlanResponseDto
    {
        // Trip plan ki database ID
        public int TripPlanId { get; set; }

        // Rider ki ID
        public int UserId { get; set; }

        // Journey locations
        public string Origin { get; set; } = "";

        public string Destination { get; set; } = "";

        // Journey coordinates
        public CoordinateDto? Pickup { get; set; }

        public CoordinateDto? DropOff { get; set; }

        // Departure time range
        public DateTimeOffset? DepartureWindowStart
        {
            get;
            set;
        }

        public DateTimeOffset? DepartureWindowEnd
        {
            get;
            set;
        }

        // Plan ki expiry
        public DateTimeOffset? ExpiresAt { get; set; }

        // Seats aur luggage information
        public int RequiredSeats { get; set; }

        public double? RiderLocationFlexibilityMeters { get; set; }

        public short LuggageBags { get; set; }

        // Trip plan ka current status
        public string PlanStatus { get; set; } = "";
        public string TripMode { get; set; } = "";
        public DateTimeOffset? CreatedAt { get; set; }
        // Saved preferences
        public List<RidePreferenceInputDto> Preferences
        {
            get;
            set;
        } = new List<RidePreferenceInputDto>();
    }
}