namespace fyp_Humrah.DTOs.Notifications
{
    public class NotificationOptions
    {
        // Worker kitni dair baad due records check karega.
        public int PollSeconds { get; set; } = 3;
        public int BatchSize { get; set; } = 20;
        public int SendTimeoutSeconds { get; set; } = 3;
        // Retry: pehli attempt ke baad wait time progressively barhta hai.
        public int[] RetrySeconds { get; set; } = Array.Empty<int>();
    }
}
