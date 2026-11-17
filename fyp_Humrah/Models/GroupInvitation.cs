using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class GroupInvitation
{
    public int InvitationId { get; set; }

    public int? GroupId { get; set; }

    public int? SenderUserId { get; set; }

    public int? ReceiverUserId { get; set; }

    public string? InvitationStatus { get; set; }

    public DateTime? SentAt { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public virtual RideGroup? Group { get; set; }

    public virtual User? ReceiverUser { get; set; }

    public virtual User? SenderUser { get; set; }
}
