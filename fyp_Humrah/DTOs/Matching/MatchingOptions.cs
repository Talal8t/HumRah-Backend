namespace fyp_Humrah.DTOs.Matching
{
    public class MatchingOptions
    {
        // Rider ka pickup aur dropoff route se kitna door ho sakta hai
        public double MaximumEndpointDistanceMeters { get; set; }
            = 1500;

        // Overlap calculate karne ke liye route corridor
        public double OverlapCorridorMeters { get; set; }
            = 200;

        // Rider route ka minimum overlap
        public double MinimumOverlapPercent { get; set; }
            = 70;

        // Driver ki original route kitni preserve honi chahiye
        public double MinimumDriverRetentionPercent { get; set; }
            = 90;

        // OSRM road snapping ki maximum distance
        public double MaximumSnapDistanceMeters { get; set; }
            = 150;

        // Aik search mein maximum candidates
        public int MaximumCandidates { get; set; }
            = 30;

        // Frontend ko maximum results
        public int MaximumResults { get; set; }
            = 10;
    }
}