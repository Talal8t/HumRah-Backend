using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class RideEvent
{
    public int EventId { get; set; }

    public int? RideShareId { get; set; }

    public int? BookingId { get; set; }

    public int? UserId { get; set; }

    public string? EventType { get; set; }

    public string? EventDataJson { get; set; }

    public DateTime? OccurredAt { get; set; }

    public virtual ICollection<IssueReport> IssueReports { get; set; } = new List<IssueReport>();

    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public virtual RideBooking? RideBooking { get; set; }

    public virtual RideShare RideShare { get; set; } = null!;

    public virtual User? User { get; set; }
}
