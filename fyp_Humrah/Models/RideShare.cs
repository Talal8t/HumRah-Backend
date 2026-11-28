using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class RideShare
{
    public int RideShareId { get; set; }

    public int? DriverUserId { get; set; }

    public int? VehicleId { get; set; }

    public int? GroupId { get; set; }

    public int? GroupScheduleId { get; set; }

    public string? Visibility { get; set; }

    public string? Origin { get; set; }

    public string? Destination { get; set; }

    public decimal? OriginLatitude { get; set; }

    public decimal? OriginLongitude { get; set; }

    public decimal? DestinationLatitude { get; set; }

    public decimal? DestinationLongitude { get; set; }

    public decimal? RouteDistanceKm { get; set; }

    public string? RouteGeometryJson { get; set; }

    public string RideMode { get; set; } = "Scheduled";

    public DateTime? DepartureTime { get; set; }

    public decimal? JourneyCost { get; set; }

    public string? RideStatus { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public short? LuggageCapacity { get; set; }

    public decimal? DetourToleranceKm { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual User? DriverUser { get; set; }

    public virtual RideGroup? Group { get; set; }

    public virtual GroupSchedule? GroupSchedule { get; set; }

    public virtual ICollection<IssueReport> IssueReports { get; set; } = new List<IssueReport>();

    public virtual ICollection<JourneyPreference> JourneyPreferences { get; set; } = new List<JourneyPreference>();

    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public virtual ICollection<RideEvent> RideEvents { get; set; } = new List<RideEvent>();

    public virtual ICollection<RideLiveStatus> RideLiveStatuses { get; set; } = new List<RideLiveStatus>();

    public virtual ICollection<RideRequest> RideRequests { get; set; } = new List<RideRequest>();

    public virtual ICollection<RideSeat> RideSeats { get; set; } = new List<RideSeat>();

    public virtual ICollection<ShareRide> ShareRides { get; set; } = new List<ShareRide>();

    public virtual ICollection<Stopover> Stopovers { get; set; } = new List<Stopover>();

    public virtual Vehicle? Vehicle { get; set; }
}
