namespace fyp_Humrah.DTOs.RideTracking
{
    public class TrackingOptions
    {
        // GPS location kitni dair tak fresh samjhi jayegi
        public int StaleLocationSeconds { get; set; } = 30;

        // Mobile clock aur server clock ka allowed difference
        public int MaximumFutureSeconds { get; set; } = 5;

        // Maximum acceptable GPS accuracy
        public decimal MaximumAccuracyMeters { get; set; } = 100;

        // Navigation ke liye required GPS accuracy
        public decimal NavigationAccuracyMeters { get; set; } = 25;

        // Rider departure se kitni dair pehle sharing kar sakta hai
        public int RiderEarlyTrackingMinutes { get; set; } = 30;
    }
}
