namespace fyp_Humrah.DTOs.CostSharing
{
    public class FareQuoteDto
    {
        public decimal JourneyCostSnapshot { get; set; }

        // Rider ko currently estimated amount
        public decimal EstimatedAmount { get; set; }

        // Protective maximum jo rider accept kar sakta hai
        public decimal MaximumAmount { get; set; }

        public decimal SharedDistanceKm { get; set; }

        public decimal SharedJourneyAmount { get; set; }

        public decimal EligibleDetourAmount { get; set; }

        public decimal PlatformFeeAmount { get; set; }

        public string Currency { get; set; } = "PKR";

        public List<CostSegmentDto> Segments { get; set; }
            = new List<CostSegmentDto>();
    }
}