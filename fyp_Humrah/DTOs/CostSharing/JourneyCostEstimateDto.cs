namespace fyp_Humrah.DTOs.CostSharing
{
    public class JourneyCostEstimateDto
    {
        public decimal DistanceKm { get; set; }

        public decimal JourneyCost { get; set; }

        public string Currency { get; set; } = "PKR";

        public decimal FuelPricePerLiter { get; set; }

        public decimal FuelEfficiencyKmPerLiter { get; set; }

        public decimal EstimatedFuelLiters { get; set; }
    }
}