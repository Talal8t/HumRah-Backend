namespace HumRah.Locations
{
    public class LocationDto
    {
        // Database mein location ki ID
        public long Id { get; set; }

        // Location ka naam
        public string Name { get; set; } = "";

        // Location ki category
        public string Category { get; set; } = "";

        // Geographical coordinates
        public double Latitude { get; set; }

        public double Longitude { get; set; }

        // Reverse geocoding mein location ka fasla
        public double? DistanceMeters { get; set; }
    }
}