using fyp_Humrah.DTOs.CostSharing;

namespace fyp_Humrah.DTOs.Matching
{
    public class RideMatchDto
    {
        public int RideShareId { get; set; }

        public int TripPlanId { get; set; }

        public int DriverUserId { get; set; }

        public int RiderUserId { get; set; }

        public string DriverOrigin { get; set; } = "";

        public string DriverDestination { get; set; } = "";

        public string RiderOrigin { get; set; } = "";

        public string RiderDestination { get; set; } = "";
        // Rider ke liye calculated fare
        public FareQuoteDto? Fare { get; set; }

        // Original published route ka distance
        public double DriverRouteDistanceKm { get; set; }

        // Rider ki independent route ka distance
        public double RiderReferenceDistanceKm { get; set; }

        // Proposed shared journey mein rider ka distance
        public double SharedDistanceKm { get; set; }

        // Rider ka route overlap percentage
        public double RouteOverlapPercent { get; set; }

        // Driver ki original route preservation
        public double DriverRouteRetentionPercent
        {
            get;
            set;
        }

        public double PickupDistanceFromRouteMeters
        {
            get;
            set;
        }

        public double DropOffDistanceFromRouteMeters
        {
            get;
            set;
        }
        public string RideMode { get; set; } = "";

        // Sirf already authorized match ki audience UI ko batani hai.
        public string Visibility { get; set; } = "";

        public string TripMode { get; set; } = "";

        // Original driver route par rider ki position
        public double PickupRouteKm { get; set; }

        public double DropOffRouteKm { get; set; }

        // Proposed complete journey ka road distance
        public double ProposedRouteDistanceKm { get; set; }

        // Original route se total additional distance
        public double TotalDetourKm { get; set; }

        // Driver aur rider ke estimated times
        public DateTimeOffset DriverDepartureTime
        {
            get;
            set;
        }

        public DateTimeOffset EstimatedPickupAt
        {
            get;
            set;
        }

        public DateTimeOffset EstimatedDropOffAt
        {
            get;
            set;
        }

        public double MatchScore { get; set; }

        // Agreed conditions frontend par display karna
        public Dictionary<int, bool> PreferenceAgreement
        {
            get;
            set;
        } = new Dictionary<int, bool>();

        // Request create karte waqt ride version check karna
        public byte[] RideRowVersion { get; set; }
            = Array.Empty<byte>();
    }


    public class RideMatchingResponseDto
    {
        public int CandidatesConsidered { get; set; }

        // Search limit ki wajah se kuch candidates skip hue
        public bool CandidateLimitReached { get; set; }

        public List<RideMatchDto> Matches { get; set; }
            = new List<RideMatchDto>();
    }
}
