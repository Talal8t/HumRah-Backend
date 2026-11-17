using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class GroupSchedule
{
    public int GroupScheduleId { get; set; }

    public int? GroupRouteId { get; set; }

    public int? GroupId { get; set; }

    public byte? DaysOfWeekMask { get; set; }

    public TimeOnly? DepartureTime { get; set; }

    public TimeOnly? WindowStartTime { get; set; }

    public TimeOnly? WindowEndTime { get; set; }

    public DateOnly? EffectiveFrom { get; set; }

    public DateOnly? EffectiveUntil { get; set; }

    public bool? IsActive { get; set; }

    public virtual GroupRoute? GroupRoute { get; set; }

    public virtual ICollection<RideShare> RideShares { get; set; } = new List<RideShare>();
}
