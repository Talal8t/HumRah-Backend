namespace fyp_Humrah.DTOs.Notifications
{
    // DTO: sirf authorized inbox ka data client ko dena.
    public class NotificationDto
    {
        public int NotificationId { get; set; }
        public string Title { get; set; } = "";
        public string Message { get; set; } = "";
        public string NotificationType { get; set; } = "";
        public int? RideShareId { get; set; }
        public int? BookingId { get; set; }
        public int? RideEventId { get; set; }
        public bool IsRead { get; set; }
        public string DeliveryStatus { get; set; } = "";
        public DateTimeOffset? AcknowledgedAt { get; set; }
        public DateTimeOffset? CreatedAt { get; set; }
    }

    public class NotificationPageDto
    {
        public List<NotificationDto> Items { get; set; } = new();
        public int? NextBeforeId { get; set; }
    }

    // Internal DTO: yeh controller ke request body se nahi aata.
    // Recipient aur foreign keys trusted business service set karegi.
    public class CreateNotificationDto
    {
        public int UserId { get; set; }
        public string Title { get; set; } = "";
        public string Message { get; set; } = "";
        public string NotificationType { get; set; } = "";
        public string DedupKey { get; set; } = "";
        public int? RideShareId { get; set; }
        public int? BookingId { get; set; }
        public int? RideEventId { get; set; }
    }
}
