namespace fyp_Humrah.DTOs.CostSharing
{
    public class CostSharingOptions
    {
        // Petrol ki configured price PKR per litre
        public decimal FuelPricePerLiter { get; set; }
            = 260;

        // Gaari ki default fuel average KM per litre
        public decimal DefaultFuelEfficiencyKmPerLiter
        {
            get;
            set;
        } = 12;
    }
}