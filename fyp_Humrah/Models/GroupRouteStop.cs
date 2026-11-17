using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class GroupRouteStop
{
    public int GroupRouteStopId { get; set; }

    public int? GroupRouteId { get; set; }

    public int? StopOrder { get; set; }

    public string? LocationName { get; set; }

    public decimal? Latitude { get; set; }

    public decimal? Longitude { get; set; }

    public virtual GroupRoute? GroupRoute { get; set; }
}
