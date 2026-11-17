using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class GroupRoute
{
    public int GroupRouteId { get; set; }

    public int? GroupId { get; set; }

    public string? RouteName { get; set; }

    public string? Origin { get; set; }

    public string? Destination { get; set; }

    public decimal? OriginLatitude { get; set; }

    public decimal? OriginLongitude { get; set; }

    public decimal? DestinationLatitude { get; set; }

    public decimal? DestinationLongitude { get; set; }

    public bool? IsActive { get; set; }

    public virtual RideGroup? Group { get; set; }

    public virtual ICollection<GroupRouteStop> GroupRouteStops { get; set; } = new List<GroupRouteStop>();

    public virtual ICollection<GroupSchedule> GroupSchedules { get; set; } = new List<GroupSchedule>();
}
