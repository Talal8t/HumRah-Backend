using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace fyp_Humrah.DTOs.Groups;

public class SendGroupMessageDto
{
    // New message ka UUID client generate karega. Retry mein same UUID.
    public Guid ClientMessageId { get; set; }

    [Required]
    [StringLength(500, MinimumLength = 1)]
    public string MessageText { get; set; } = "";
}

public class GroupMessageDto
{
    public int GroupMessageId { get; set; }
    public int GroupId { get; set; }
    public int SenderUserId { get; set; }
    public string SenderName { get; set; } = "";
    public string MessageText { get; set; } = "";
    public DateTimeOffset SentAt { get; set; }
    public Guid ClientMessageId { get; set; }
    public bool IsMine { get; set; }
}

public class GroupMessagePageDto
{
    public int GroupId { get; set; }
    public List<GroupMessageDto> Items { get; set; } = new();
    public bool HasMore { get; set; }
    public int? NextBeforeId { get; set; }
    public int? NextAfterId { get; set; }
}
