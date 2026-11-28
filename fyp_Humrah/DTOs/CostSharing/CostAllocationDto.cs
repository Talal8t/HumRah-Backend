namespace fyp_Humrah.DTOs.CostSharing
{
    // Aik rider booking party ki information
    public class PassengerCostInputDto
    {
        public int TripPlanId { get; set; }

        // Rider kahan se journey join karega
        public decimal PickupRouteKm { get; set; }

        // Rider kahan journey leave karega
        public decimal DropoffRouteKm { get; set; }

        // Rider ki total occupied seats
        public int Seats { get; set; }

        // Agar booking locked hai toh maximum payable amount
        public decimal? MaximumPayableAmount { get; set; }
    }


    // Aik shared segment ki calculation
    public class CostSegmentDto
    {
        public decimal StartKm { get; set; }

        public decimal EndKm { get; set; }

        public decimal DistanceKm { get; set; }

        // Driver bhi participant count mein shamil hai
        public int TotalOccupants { get; set; }

        public int RiderSeats { get; set; }

        public decimal SegmentCost { get; set; }

        // Is booking party ka contribution
        public decimal Contribution { get; set; }
    }


    // Aik passenger party ki complete calculation
    public class PassengerCostDto
    {
        public int TripPlanId { get; set; }

        public decimal SharedDistanceKm { get; set; }

        public decimal SharedJourneyAmount { get; set; }

        public decimal EligibleDetourAmount { get; set; }

        public decimal PlatformFeeAmount { get; set; }

        public decimal CapAdjustmentAmount { get; set; }

        public decimal PayableAmount { get; set; }

        public List<CostSegmentDto> Segments { get; set; }
            = new List<CostSegmentDto>();
    }


    // Poori gaari ki cost allocation
    public class CostAllocationResultDto
    {
        public decimal BaseJourneyCost { get; set; }

        public decimal AdditionalJourneyCost { get; set; }

        public decimal EligibleDetourCost { get; set; }

        public decimal TotalJourneyCost { get; set; }

        public decimal DriverContribution { get; set; }

        public List<PassengerCostDto> Passengers { get; set; }
            = new List<PassengerCostDto>();
    }
}