namespace HumRah.Routing
{
    public class RouteRequestDto
    {
        // Ride ki starting location
        public CoordinateDto? Pickup { get; set; }

        // Ride ki ending location
        public CoordinateDto? Destination { get; set; }

        // Darmiyan mein rukne wali locations
        public List<CoordinateDto?>? Stopovers { get; set; }
            = new List<CoordinateDto?>();

        // Alternative routes bhi chahiye ya nahi
        public bool IncludeAlternatives { get; set; } = true;

        // Sirf active navigation ke liye detailed steps mangwana
        public bool IncludeSteps { get; set; } = false;
    }
}
