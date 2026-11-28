using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class Vehicle
{
    public int VehicleId { get; set; }
    public string? VehicleType { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? DeactivatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public int? UserId { get; set; }

    public string? Make { get; set; }

    public string? Model { get; set; }

    public short? ModelYear { get; set; }

    public string? Color { get; set; }

    public string? RegistrationNumber { get; set; }
    public string? RegistrationAuthority { get; set; }
    public int? PassengerCapacity { get; set; }

    public bool? IsVerified { get; set; }

    public virtual ICollection<RideShare> RideShares { get; set; } = new List<RideShare>();

    public virtual User User { get; set; } = null!;
}
