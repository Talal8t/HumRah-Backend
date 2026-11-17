using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class RideGroup
{
    public int GroupId { get; set; }

    public int? CreatedByUserId { get; set; }

    public string? GroupName { get; set; }

    public string? Description { get; set; }

    public bool? IsActive { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual User? CreatedByUser { get; set; }

    public virtual ICollection<GroupInvitation> GroupInvitations { get; set; } = new List<GroupInvitation>();

    public virtual ICollection<GroupMember> GroupMembers { get; set; } = new List<GroupMember>();

    public virtual ICollection<GroupRoute> GroupRoutes { get; set; } = new List<GroupRoute>();

    public virtual ICollection<RideShare> RideShares { get; set; } = new List<RideShare>();
}
