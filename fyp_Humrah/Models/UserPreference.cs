using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class UserPreference
{
    public int UserId { get; set; }

    public int PreferenceId { get; set; }

    public bool? BooleanValue { get; set; }

    public int? NumberValue { get; set; }
    // Is specific journey ke liye compromise allowed hai ya nahi
    public bool AllowCompromise { get; set; }
    public virtual Preference Preference { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
