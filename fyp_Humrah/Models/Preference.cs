using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class Preference
{
    public int PreferenceId { get; set; }

    public string? PreferenceCode { get; set; }

    public string? PreferenceName { get; set; }

    public string? ValueType { get; set; }

    public int? CreatedByUserId { get; set; }

    public virtual User? CreatedByUser { get; set; }

    public virtual ICollection<JourneyPreference> JourneyPreferences { get; set; } = new List<JourneyPreference>();

    public virtual ICollection<UserPreference> UserPreferences { get; set; } = new List<UserPreference>();
}
