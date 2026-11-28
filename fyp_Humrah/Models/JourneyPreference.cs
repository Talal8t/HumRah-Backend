using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class JourneyPreference
{
    public int JourneyPreferenceId { get; set; }

    public int? PreferenceId { get; set; }

    public int? RiderTripPlanId { get; set; }

    public int? RideShareId { get; set; }

    public bool? BooleanValue { get; set; }

    public int? NumberValue { get; set; }
    // Is specific journey ke liye compromise allowed hai ya nahi
    public bool AllowCompromise { get; set; }
    public virtual Preference? Preference { get; set; }

    public virtual RideShare? RideShare { get; set; }

    public virtual RiderTripPlan? RiderTripPlan { get; set; }
}
