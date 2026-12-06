namespace fyp_Humrah.DTOs.RideLifecycle
{
    public class RideLifecycleDto
    {
        public int RideShareId { get; set; }

        public int DriverUserId { get; set; }

        public string? DriverName { get; set; }
        public string? DriverProfileImageUrl { get; set; }
        public LifecycleVehicleDto? Vehicle { get; set; }

        // Instant ya Scheduled
        public string RideMode { get; set; } = "";

        // Journey ka current status
        public string RideStatus { get; set; } = "";

        public string Origin { get; set; } = "";

        public string Destination { get; set; } = "";
        // Journey ka agla pending stop
        public int? NextStopId { get; set; }

        // Agla stop pickup, dropoff ya driver stop hai
        public string? NextStopType { get; set; }

        // Agle stop ki sequence position
        public int? NextStopOrder { get; set; }

        // Driver intermediate stop complete kar sakta hai
        public bool CanCompleteDriverStop { get; set; }

        // Journey ke important timestamps
        public DateTimeOffset? DepartureTime { get; set; }

        public DateTimeOffset? StartedAt { get; set; }

        public DateTimeOffset? CompletedAt { get; set; }

        public DateTimeOffset? CancelledAt { get; set; }

        // Concurrency check ke liye
        public byte[] RowVersion { get; set; }
            = Array.Empty<byte>();

        // Driver ke available actions
        public bool CanStart { get; set; }

        public bool CanComplete { get; set; }

        public bool CanCancel { get; set; }

        // Journey ke passengers
        public List<PassengerLifecycleDto> Passengers
        {
            get;
            set;
        } = new List<PassengerLifecycleDto>();

        // Journey ki complete authorized event history
        public List<RideEventDto> Events
        {
            get;
            set;
        } = new List<RideEventDto>();
    }


    public class PassengerLifecycleDto
    {
        public int BookingId { get; set; }

        public int RiderUserId { get; set; }

        // Sirf authorized booking ke rider ki display information.
        public string? RiderName { get; set; }
        public string? RiderProfileImageUrl { get; set; }
        public List<int> SeatNumbers { get; set; } = new();

        public string BookingStatus { get; set; } = "";

        // Passenger ki journey locations
        public string PickupLocation { get; set; } = "";

        public string DropoffLocation { get; set; } = "";

        // Pickup aur dropoff timings
        public DateTimeOffset? ScheduledPickupAt { get; set; }

        public DateTimeOffset? ArrivedAt { get; set; }

        public DateTimeOffset? PickupTime { get; set; }

        public DateTimeOffset? DropoffTime { get; set; }

        public int RequestedSeats { get; set; }

        // Passenger ki contribution
        public decimal? CurrentAmount { get; set; }

        public decimal? FinalAmount { get; set; }

        // Passenger ke available lifecycle actions
        public bool CanArrive { get; set; }

        public bool CanPickup { get; set; }

        public bool CanDropoff { get; set; }

        public bool CanMarkNoShow { get; set; }

        public bool CanCancel { get; set; }
    }


    public class LifecycleVehicleDto
    {
        public int VehicleId { get; set; }
        public string? Make { get; set; }
        public string? Model { get; set; }
        public string? Color { get; set; }
        public string? RegistrationNumber { get; set; }
    }

    public class RideEventDto
    {
        public int EventId { get; set; }

        public int? BookingId { get; set; }

        // Journey mein konsa event hua
        public string EventType { get; set; } = "";

        // Event kis waqt hua
        public DateTimeOffset? OccurredAt { get; set; }
    }
}