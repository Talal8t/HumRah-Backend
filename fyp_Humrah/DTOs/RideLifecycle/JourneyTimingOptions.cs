namespace fyp_Humrah.DTOs.RideLifecycle
{
    public class JourneyTimingOptions
    {
        // Instant driver 5 minutes baad depart karega
        public int InstantDepartureMinutes { get; set; } = 5;

        // Instant rider 20 minutes tak pickup wait kar sakta hai
        public int InstantPickupWindowMinutes { get; set; } = 20;

        // Driver kitni jaldi ride start kar sakta hai
        public int EarlyStartMinutes { get; set; } = 5;

        // Passenger ka no-show waiting time
        public int NoShowWaitMinutes { get; set; } = 5;
    }
}