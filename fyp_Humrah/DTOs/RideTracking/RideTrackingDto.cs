namespace fyp_Humrah.DTOs.RideTracking
{
    public class ParticipantLocationDto
    {
        public int UserId { get; set; }

        public int? BookingId { get; set; }

        public string ParticipantRole { get; set; } = "";

        public string TravelStatus { get; set; } = "";

        public bool LocationSharingEnabled { get; set; }

        // Stale ya disabled location return nahi karni
        public decimal? Latitude { get; set; }

        public decimal? Longitude { get; set; }

        public decimal? AccuracyMeters { get; set; }

        public short? HeadingDegrees { get; set; }

        public decimal? SpeedKmh { get; set; }

        public decimal? RouteProgressKm { get; set; }

        public DateTimeOffset? CapturedAt { get; set; }

        public DateTimeOffset? ReceivedAt { get; set; }

        public bool IsLocationStale { get; set; }

        public bool IsAccurateForNavigation { get; set; }
    }


    public class RideTrackingDto
    {
        public int RideShareId { get; set; }

        public string RideMode { get; set; } = "";

        public string RideStatus { get; set; } = "";

        public DateTimeOffset ServerTime { get; set; }

        // Driver ki authorized live location
        public ParticipantLocationDto? Driver { get; set; }

        // Driver ko active riders nazar aayenge
        // Rider ko sirf apni location
        public List<ParticipantLocationDto> Riders
        {
            get;
            set;
        } = new List<ParticipantLocationDto>();
    }
}
