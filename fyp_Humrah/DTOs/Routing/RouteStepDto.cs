namespace HumRah.Routing
{
    public class RouteStepDto
    {
        // Maneuver se agle maneuver tak road distance aur waqt
        public double DistanceMeters { get; set; }
        public double DurationSeconds { get; set; }

        // Road ka naam aur optional road reference
        public string Name { get; set; } = "";
        public string RoadRef { get; set; } = "";

        // OSRM maneuver ki original type aur direction
        public string ManeuverType { get; set; } = "";
        public string Modifier { get; set; } = "";
        public int? Exit { get; set; }

        // GeoJSON order longitude, latitude hai
        public List<double> ManeuverLocation { get; set; } = new();
        public RouteGeometryDto Geometry { get; set; } = new();
    }
}
