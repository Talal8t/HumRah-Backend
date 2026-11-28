namespace fyp_Humrah.DTOs.RideTracking
{
    public class NavigationOptions
    {
        // Genuine route deviation ke liye minimum distance
        public double OffRouteMeters { get; set; } = 50;
        public int RequiredOffRouteFixes { get; set; } = 3;
        public int MaximumFixGapSeconds { get; set; } = 15;
        public int RerouteCooldownSeconds { get; set; } = 15;
        public double MaximumSnapDistanceMeters { get; set; } = 150;

        // GPS projection ko nearby route progress tak rakhna
        public double BacktrackMeters { get; set; } = 80;
        public double MinimumLookAheadMeters { get; set; } = 150;
        public double MaximumProgressSpeedMps { get; set; } = 75;
    }
}
