using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class RideRequest
{
    public int RequestId { get; set; }

    public int? RideShareId { get; set; }

    public int? RiderUserId { get; set; }

    public int? InitiatedByUserId { get; set; }

    public int? TripPlanId { get; set; }

    public string? PickupLocation { get; set; }

    public string? DropoffLocation { get; set; }

    public decimal? PickupLatitude { get; set; }

    public decimal? PickupLongitude { get; set; }

    public decimal? DropoffLatitude { get; set; }

    public decimal? DropoffLongitude { get; set; }

    public decimal? PickupRouteKm { get; set; }

    public decimal? DropoffRouteKm { get; set; }

    public int? RequestedSeats { get; set; }

    public short? LuggageBags { get; set; }

    public string? PreferenceAgreementJson { get; set; }

    public string? RequestStatus { get; set; }

    public DateTime? RequestedAt { get; set; }

    public virtual User? InitiatedByUser { get; set; }

    public virtual ICollection<RideBooking> RideBookings { get; set; } = new List<RideBooking>();

    public virtual ICollection<RideCostCalculation> RideCostCalculations { get; set; } = new List<RideCostCalculation>();

    public virtual RideShare RideShare { get; set; } = null!;

    public virtual RiderTripPlan? RiderTripPlan { get; set; }

    public virtual User RiderUser { get; set; } = null!;
}
