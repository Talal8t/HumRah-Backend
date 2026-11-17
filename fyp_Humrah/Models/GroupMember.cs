using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class GroupMember
{
    public int GroupMemberId { get; set; }

    public int? GroupId { get; set; }

    public int? UserId { get; set; }

    public string? MembershipStatus { get; set; }

    public DateTime? JoinedAt { get; set; }

    public virtual RideGroup? Group { get; set; }

    public virtual User? User { get; set; }
}
