using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class ShareRide
{
    public int ShareRideId { get; set; }

    // Legacy rows NULL booking aur false consent retain karti hain; associations guess nahi karni.
    public int? BookingId { get; set; }
    public bool IncludeOwnLocation { get; set; }

    public int? RideShareId { get; set; }

    public int? SharedByUserId { get; set; }

    public byte[]? ShareTokenHash { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual RideShare? RideShare { get; set; }

    public virtual User? SharedByUser { get; set; }
}
