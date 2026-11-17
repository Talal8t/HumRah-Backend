using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class Notification
{
    public int NotificationId { get; set; }

    public int? UserId { get; set; }

    public string? Title { get; set; }

    public string? Message { get; set; }

    public string? NotificationType { get; set; }

    public int? RideShareId { get; set; }

    public int? BookingId { get; set; }

    public int? RideEventId { get; set; }

    public string? DedupKey { get; set; }

    public bool? IsRead { get; set; }

    public string? DeliveryStatus { get; set; }

    public int? AttemptCount { get; set; }

    public DateTime? LastAttemptAt { get; set; }

    public DateTime? NextAttemptAt { get; set; }

    public DateTime? AcknowledgedAt { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual RideBooking? RideBooking { get; set; }

    public virtual RideEvent? RideEvent { get; set; }

    public virtual RideShare? RideShare { get; set; }

    public virtual User? User { get; set; }
}
