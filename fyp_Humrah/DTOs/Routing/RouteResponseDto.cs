namespace HumRah.Routing
{
    public class RouteResponseDto
    {
        // Pickup aur destination ka seedha fasla
        public double StraightLineDistanceMeters { get; set; }

        // OSRM se alternative routes request kiye gaye hain
        public bool AlternativesRequested { get; set; }

        // OSRM se milne wale routes
        public List<RouteOptionDto> Routes { get; set; }
            = new List<RouteOptionDto>();

        // Road par adjust ki gayi locations
        public List<RouteWaypointDto> Waypoints { get; set; }
            = new List<RouteWaypointDto>();
    }

    public class RouteOptionDto
    {
        // Current response mein route ka index
        public int RouteIndex { get; set; }

        // Road ka total fasla meters mein
        public double DistanceMeters { get; set; }

        // Estimated travel time seconds mein
        public double DurationSeconds { get; set; }

        // Route ko map par draw karne ke coordinates
        public RouteGeometryDto Geometry { get; set; }
            = new RouteGeometryDto();

        // Route ke alag alag hissay
        public List<RouteLegDto> Legs { get; set; }
            = new List<RouteLegDto>();
    }

    public class RouteGeometryDto
    {
        public string Type { get; set; } = "LineString";

        // Har array mein longitude aur latitude hogi
        public List<double[]> Coordinates { get; set; }
            = new List<double[]>();
    }

    public class RouteLegDto
    {
        public double DistanceMeters { get; set; }

        public double DurationSeconds { get; set; }

        // Is route leg ki turn-by-turn information
        public List<RouteStepDto> Steps { get; set; } = new();
    }

    public class RouteWaypointDto
    {
        public double Latitude { get; set; }

        public double Longitude { get; set; }

        // Original location se road tak ka fasla
        public double SnapDistanceMeters { get; set; }
    }
}
