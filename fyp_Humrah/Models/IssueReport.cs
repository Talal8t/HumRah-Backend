using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class IssueReport
{
    public int ReportId { get; set; }

    public int? ReportedByUserId { get; set; }

    public int? RideShareId { get; set; }

    public int? BookingId { get; set; }

    public int? RideEventId { get; set; }

    public string? Title { get; set; }

    public string? Description { get; set; }

    public string? ReportStatus { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? ResolvedAt { get; set; }

    public virtual User? ReportedByUser { get; set; }

    public virtual RideBooking? RideBooking { get; set; }

    public virtual RideEvent? RideEvent { get; set; }

    public virtual RideShare? RideShare { get; set; }
}
