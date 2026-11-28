namespace fyp_Humrah.DTOs.RideLifecycle
{
    public class JourneyTimingOptions
    {
        // Instant driver ko matching ke liye waqt dena
        public int InstantDepartureMinutes { get; set; } = 10;

        // Instant rider kitni dair pickup wait kar sakta hai
        public int InstantPickupWindowMinutes { get; set; } = 5;

        // Driver kitni jaldi ride start kar sakta hai
        public int EarlyStartMinutes { get; set; } = 5;

        // Passenger ka no-show waiting time
        public int NoShowWaitMinutes { get; set; } = 5;
    }
}