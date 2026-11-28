namespace fyp_Humrah.DTOs.RideTracking
{
    public class VisualGuidanceDto
    {
        // Navigating, NearStop, ya Unavailable
        public string Status { get; set; } = "Unavailable";
        public string Instruction { get; set; } = "Navigation unavailable";
        public string IconKey { get; set; } = "unavailable";
        public string RoadName { get; set; } = "";
        public string ManeuverType { get; set; } = "";
        public string Modifier { get; set; } = "";
        public int? Exit { get; set; }

        // Turn tak road distance, straight line distance nahi
        public double? DistanceToManeuverMeters { get; set; }
        public double? RemainingDrivingDistanceMeters { get; set; }
        public double? RemainingDrivingSeconds { get; set; }

        // Pehle pending waypoint ki information
        public int? NextStopoverId { get; set; }
        public int? NextBookingId { get; set; }
        public string NextStopType { get; set; } = "";

        // RouteId NavigationDto mein pehle se available hai
        public int? LegIndex { get; set; }
        public int? StepIndex { get; set; }
    }
}
