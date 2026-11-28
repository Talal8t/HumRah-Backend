namespace fyp_Humrah.DTOs.RideTracking
{
    public class PickupEtaOptions
    {
        // OSRM refresh ke darmiyan minimum waqt
        public int RefreshSeconds { get; set; } = 20;

        // Estimate kitni dair tak fresh rahega
        public int StaleSeconds { get; set; } = 45;

        // Pickup aur dropoff par expected rukne ka waqt
        public int PickupDwellSeconds { get; set; } = 60;
        public int DropoffDwellSeconds { get; set; } = 30;
        public int DriverStopDwellSeconds { get; set; } = 60;

        // GPS ya stop road se kitna door snap ho sakta hai
        public double MaximumSnapDistanceMeters { get; set; } = 150;
    }
}
