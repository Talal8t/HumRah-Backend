using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class EmergencyContact
{
    public int ContactId { get; set; }

    public int? UserId { get; set; }

    public string? ContactName { get; set; }

    public string? PhoneNumber { get; set; }

    public string? Relationship { get; set; }

    public bool? IsPrimary { get; set; }

    public bool? IsActive { get; set; }

    public virtual User? User { get; set; }
}
