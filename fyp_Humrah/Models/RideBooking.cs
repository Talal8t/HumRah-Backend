using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class RideBooking
{
    public int BookingId { get; set; }

    public int? RequestId { get; set; }

    public int? RideShareId { get; set; }

    public int? RiderUserId { get; set; }

    public string? BookingStatus { get; set; }

    public DateTime? ConfirmedAt { get; set; }

    public DateTime? ScheduledPickupAt { get; set; }

    public DateTime? PickupTime { get; set; }

    public DateTime? DropoffTime { get; set; }

    public virtual BookingPickupEstimate? BookingPickupEstimate { get; set; }

    public virtual ICollection<IssueReport> IssueReports { get; set; } = new List<IssueReport>();

    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public virtual ICollection<Rating> Ratings { get; set; } = new List<Rating>();

    public virtual ICollection<RideEvent> RideEvents { get; set; } = new List<RideEvent>();

    public virtual ICollection<RideLiveStatus> RideLiveStatuses { get; set; } = new List<RideLiveStatus>();

    public virtual ICollection<RideMessage> RideMessages { get; set; } = new List<RideMessage>();

    public virtual RideRequest? RideRequest { get; set; }

    public virtual ICollection<RideSeat> RideSeats { get; set; } = new List<RideSeat>();

    public virtual ICollection<Stopover> Stopovers { get; set; } = new List<Stopover>();
}
