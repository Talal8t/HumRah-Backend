using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class BookingPickupEstimate
{
    public int BookingId { get; set; }

    public decimal? DriverDistanceToPickupKm { get; set; }

    public short? DriverEtaToPickupMinutes { get; set; }

    public DateTime? DriverEstimatedArrivalAt { get; set; }

    public decimal? RiderDistanceToPickupKm { get; set; }

    public short? RiderEtaToPickupMinutes { get; set; }

    public string? EstimateMethod { get; set; }

    public DateTime? DriverLocationCapturedAt { get; set; }

    public DateTime? RiderLocationCapturedAt { get; set; }

    public DateTime? CalculatedAt { get; set; }

    public virtual RideBooking Booking { get; set; } = null!;
}
