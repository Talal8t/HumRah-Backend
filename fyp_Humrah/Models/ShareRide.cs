using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class ShareRide
{
    public int ShareRideId { get; set; }

    public int? RideShareId { get; set; }

    public int? SharedByUserId { get; set; }

    public byte[]? ShareTokenHash { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual RideShare? RideShare { get; set; }

    public virtual User? SharedByUser { get; set; }
}
