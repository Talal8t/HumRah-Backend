using HumRah.Routing;

namespace fyp_Humrah.DTOs.RideRequest
{
    public class RideRequestResponseDto
    {
        public int RequestId { get; set; }

        public int RideShareId { get; set; }

        public int TripPlanId { get; set; }

        public int DriverUserId { get; set; }

        public int RiderUserId { get; set; }

        public string RiderName { get; set; } = "";
        public string DriverName { get; set; } = "";
        public int? BookingId { get; set; }
        public DateTimeOffset? ExpiresAt { get; set; }
        public decimal? MaximumAmount { get; set; }
        public decimal? SharedDistanceKm { get; set; }

        // Kis user ne request initiate ki
        public int InitiatedByUserId { get; set; }

        // Request receive karne wala user
        public int RecipientUserId { get; set; }

        // RiderRequest ya DriverInvitation
        public string RequestType { get; set; } = "";

        // Incoming ya Outgoing
        public string Direction { get; set; } = "";

        public string PickupLocation { get; set; } = "";

        public string DropoffLocation { get; set; } = "";

        public CoordinateDto? Pickup { get; set; }

        public CoordinateDto? DropOff { get; set; }

        public decimal? PickupRouteKm { get; set; }

        public decimal? DropoffRouteKm { get; set; }

        public int RequestedSeats { get; set; }

        public int LuggageBags { get; set; }

        public string RequestStatus { get; set; } = "";

        public DateTimeOffset? RequestedAt { get; set; }

        // Journey ki agreed preferences
        public Dictionary<int, bool> PreferenceAgreement
        {
            get;
            set;
        } = new Dictionary<int, bool>();

        // Rider ka estimated contribution
        public decimal? EstimatedAmount { get; set; }

        public decimal? MaximumAcceptedAmount { get; set; }

        public decimal? LockedAmount { get; set; }

        public decimal? CurrentAmount { get; set; }

        public decimal? FinalAmount { get; set; }

        public string? CalculationStatus { get; set; }

        public string Currency { get; set; } = "PKR";

        public bool CanAccept { get; set; }

        public bool CanReject { get; set; }

        public bool CanCancel { get; set; }
    }
}