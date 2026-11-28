namespace fyp_Humrah.DTOs.RideTracking
{
    public class PassengerPickupEtaDto
    {
        public int BookingId { get; set; }
        public string BookingStatus { get; set; } = "";

        // Confirmed pickup time ko change nahi karna
        public DateTimeOffset? ScheduledPickupAt { get; set; }

        // Latest dynamic pickup estimate
        public decimal? DriverDistanceToPickupKm { get; set; }
        public short? DriverEtaToPickupMinutes { get; set; }
        public DateTimeOffset? DriverEstimatedArrivalAt { get; set; }
        public DateTimeOffset? CalculatedAt { get; set; }
        public string? EstimateMethod { get; set; }
        public bool IsEstimateAvailable { get; set; }
    }

    public class PickupEtaDto
    {
        public int RideShareId { get; set; }
        public string RideMode { get; set; } = "";
        public string RideStatus { get; set; } = "";
        public DateTimeOffset ServerTime { get; set; }
        public bool HasFreshDriverLocation { get; set; }

        // Sirf driver ko next stop ki details return karni hain
        public int? NextStopId { get; set; }
        public string? NextStopType { get; set; }
        public int? NextBookingId { get; set; }
        public bool CanCompleteDriverStop { get; set; }

        public List<PassengerPickupEtaDto> Passengers { get; set; }
            = new List<PassengerPickupEtaDto>();
    }
}
