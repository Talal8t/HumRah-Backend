namespace fyp_Humrah.DTOs.Booking
{
    public class BookingResponseDto
    {
        public int BookingId { get; set; }

        public int RequestId { get; set; }

        public int RideShareId { get; set; }

        public int TripPlanId { get; set; }

        public int DriverUserId { get; set; }

        public int RiderUserId { get; set; }

        public string BookingStatus { get; set; } = "";

        public string PickupLocation { get; set; } = "";

        public string DropoffLocation { get; set; } = "";

        public DateTimeOffset? ConfirmedAt { get; set; }

        public DateTimeOffset? ScheduledPickupAt { get; set; }

        public DateTimeOffset? PickupTime { get; set; }

        public DateTimeOffset? DropoffTime { get; set; }

        // Rider ko allocate hone wali seats
        public List<int> SeatNumbers { get; set; }
            = new List<int>();

        // Confirmed journey conditions
        public Dictionary<int, bool> PreferenceAgreement
        {
            get;
            set;
        } = new Dictionary<int, bool>();

        // Fare ki complete information
        public decimal? EstimatedAmount { get; set; }

        public decimal? MaximumAcceptedAmount { get; set; }

        public decimal? LockedAmount { get; set; }

        public decimal? CurrentAmount { get; set; }

        public decimal? FinalAmount { get; set; }

        public string? CalculationStatus { get; set; }

        public string Currency { get; set; } = "PKR";

        public bool CanCancel { get; set; }
    }
}