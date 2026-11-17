using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class RideLiveStatus
{
    public int LiveStatusId { get; set; }

    public int? RideShareId { get; set; }

    public int? UserId { get; set; }

    public int? BookingId { get; set; }

    public string? ParticipantRole { get; set; }

    public string? TravelStatus { get; set; }

    public decimal? Latitude { get; set; }

    public decimal? Longitude { get; set; }

    public decimal? LocationAccuracyMeters { get; set; }

    public short? HeadingDegrees { get; set; }

    public decimal? SpeedKmh { get; set; }

    public decimal? RouteProgressKm { get; set; }

    public DateTime? ExpectedReadyAt { get; set; }

    public bool? LocationSharingEnabled { get; set; }

    public DateTime? LocationCapturedAt { get; set; }

    public DateTime? LocationReceivedAt { get; set; }

    public DateTime? StatusChangedAt { get; set; }

    public DateTime? LastUpdatedAt { get; set; }

    public DateTime? TrackingEndedAt { get; set; }

    public virtual RideBooking? RideBooking { get; set; }

    public virtual RideShare? RideShare { get; set; }

    public virtual User? User { get; set; }
}
