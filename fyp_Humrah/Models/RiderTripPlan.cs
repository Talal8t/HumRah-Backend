using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class RiderTripPlan
{
    public int TripPlanId { get; set; }

    public int? UserId { get; set; }

    public string? Origin { get; set; }

    public string? Destination { get; set; }

    public decimal? OriginLatitude { get; set; }

    public decimal? OriginLongitude { get; set; }

    public decimal? DestinationLatitude { get; set; }

    public decimal? DestinationLongitude { get; set; }

    public DateTime? DepartureWindowStart { get; set; }

    public DateTime? DepartureWindowEnd { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public int? RequiredSeats { get; set; }

    public double? RiderLocationFlexibilityMeters { get; set; }

    public short? LuggageBags { get; set; }

    public string? PlanStatus { get; set; }

    public DateTime? CreatedAt { get; set; }
    public string TripMode { get; set; } = "Scheduled";
    public virtual ICollection<JourneyPreference> JourneyPreferences { get; set; } = new List<JourneyPreference>();

    public virtual ICollection<RideRequest> RideRequests { get; set; } = new List<RideRequest>();

    public virtual User User { get; set; } = null!;
}
