namespace fyp_Humrah.DTOs.CostSharing
{
    public class DriverFinancialSummaryDto
    {
        public int RideShareId { get; set; }

        public string RideStatus { get; set; } = "";

        public string Currency { get; set; } = "PKR";

        // Driver ki original journey ka estimated fuel cost.
        public decimal? BaseJourneyCost { get; set; }

        // Actual additional cost abhi measure nahi hoti.
        public decimal? AdditionalJourneyCost { get; set; }

        public decimal? TotalJourneyCost { get; set; }

        // Tamam eligible passengers ki payable contribution.
        public decimal? PassengerContributionTotal { get; set; }

        // Additional expenses ke baghair remaining cost.
        public decimal? BaseCostBalance { get; set; }

        // Original estimated cost ka kitna hissa cover hua.
        public decimal? ContributionCoveragePercentage { get; set; }

        // Actual expenses available hone par calculate hongi.
        public decimal? DriverContribution { get; set; }

        public decimal? NetSavings { get; set; }

        public decimal? SavingsPercentage { get; set; }

        // Kya required passenger amounts available hain?
        public bool ContributionsComplete { get; set; }

        // Kya backend ne passenger fares finalize kar diye?
        public bool IsFinalized { get; set; }

        // Latest financial state.
        public string CalculationState { get; set; } = "";

        public DateTimeOffset AsOfUtc { get; set; }

        public byte[] RowVersion { get; set; } =
            Array.Empty<byte>();

        // Har passenger ki individual contribution.
        public List<DriverPassengerContributionDto> Passengers
        {
            get;
            set;
        } = new List<DriverPassengerContributionDto>();
    }


    public class DriverPassengerContributionDto
    {
        public int BookingId { get; set; }

        public string? RiderName { get; set; }

        public string BookingStatus { get; set; } = "";

        // Passenger ki booked contribution.
        public decimal? LockedAmount { get; set; }

        // Latest recalculated contribution.
        public decimal? CurrentAmount { get; set; }

        // Journey complete hone ke baad final contribution.
        public decimal? FinalAmount { get; set; }

        // Is waqt summary mein use hone wali amount.
        public decimal? PayableAmount { get; set; }

        public string? CalculationStatus { get; set; }

        public bool IsIncluded { get; set; }
    }
}