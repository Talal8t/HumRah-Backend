using HumRah.Routing;

namespace fyp_Humrah.DTOs.RideTracking
{
    public class NavigationDto
    {
        public int RideShareId { get; set; }
        public string RideMode { get; set; } = "";
        public string Status { get; set; } = "WaitingForRoute";
        public bool HasFreshDriverLocation { get; set; }
        public Guid? RouteId { get; set; }
        public bool IsRouteUsable { get; set; }
        public bool IsReroutingRequired { get; set; }
        public int ConsecutiveOffRoute { get; set; }
        public double? DistanceFromRouteMeters { get; set; }
        public double? ProgressMeters { get; set; }
        public double? RemainingDistanceMeters { get; set; }
        public DateTimeOffset? CalculatedAt { get; set; }
        public DateTimeOffset? ProcessedGpsAt { get; set; }
        public DateTimeOffset ServerTime { get; set; }

        // Driver ko hi complete private route return karni hai
        // Distance aur duration initial route calculation ki hain
        public RouteOptionDto? Route { get; set; }

        // Driver ko visual navigation instructions dena
        public VisualGuidanceDto? Guidance { get; set; }
    }
}
