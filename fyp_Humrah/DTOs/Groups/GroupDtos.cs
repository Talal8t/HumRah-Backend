using System.ComponentModel.DataAnnotations;
using HumRah.Routing;

namespace fyp_Humrah.DTOs.Groups;

// DTO: sirf required data frontend aur backend ke darmiyan.
public class CreateGroupDto
{
    [Required, StringLength(100)]
    public string GroupName { get; set; } = "";
    [StringLength(500)]
    public string? Description { get; set; }
}

public class GroupDto
{
    public int GroupId { get; set; }
    public int CreatorUserId { get; set; }
    public string GroupName { get; set; } = "";
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public bool CanManage { get; set; }
    public List<int> MemberUserIds { get; set; } = new();
    // Sirf active members ke display names; private contact details nahi.
    public List<GroupMemberDto> Members { get; set; } = new();
}

public class GroupMemberDto
{
    public int UserId { get; set; }
    public string? FullName { get; set; }
}

public class GroupInviteDto
{
    [Range(1, int.MaxValue)]
    public int ReceiverUserId { get; set; }
}

public class GroupInvitationDto
{
    public int InvitationId { get; set; }
    public int GroupId { get; set; }
    public int SenderUserId { get; set; }
    public int ReceiverUserId { get; set; }
    // Invitation screen ke liye display names; database columns nahi.
    public string? GroupName { get; set; }
    public string? SenderName { get; set; }
    public string? ReceiverName { get; set; }
    public string Status { get; set; } = "";
    public DateTime? ExpiresAt { get; set; }
}

// Route template: asal ride nahi, reusable ordered points hain.
public class GroupStopDto
{
    [Required, StringLength(200)]
    public string LocationName { get; set; } = "";
    [Required]
    public CoordinateDto? Location { get; set; }
}

public class CreateGroupRouteDto
{
    [Required, StringLength(100)]
    public string RouteName { get; set; } = "";
    [Required, StringLength(200)]
    public string Origin { get; set; } = "";
    [Required, StringLength(200)]
    public string Destination { get; set; } = "";
    [Required]
    public CoordinateDto? Pickup { get; set; }
    [Required]
    public CoordinateDto? DropOff { get; set; }
    public List<GroupStopDto> Stops { get; set; } = new();
}

public class GroupRouteDto : CreateGroupRouteDto
{
    public bool IsActive { get; set; }
    public int GroupRouteId { get; set; }
    public int GroupId { get; set; }
}

// PKT weekly schedule, UTC journey timestamp se alag.
public class CreateGroupScheduleDto
{
    [Range(1, int.MaxValue)]
    public int GroupRouteId { get; set; }
    [Range(1, 127)]
    public int DaysOfWeekMask { get; set; }
    public TimeOnly DepartureTime { get; set; }
    public TimeOnly WindowStartTime { get; set; }
    public TimeOnly WindowEndTime { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveUntil { get; set; }
}

public class GroupScheduleDto : CreateGroupScheduleDto
{
    public bool IsActive { get; set; }
    public DateTime? NextDepartureUtc { get; set; }
    public int GroupScheduleId { get; set; }
    public int GroupId { get; set; }
}

// Schedule ki occurrence derive karni hai, database mein new ride nahi banani.
public class GroupOccurrenceDto
{
    public DateOnly LocalDate { get; set; }
    public DateTime DepartureUtc { get; set; }
    public string Status { get; set; } = "";
    public List<GroupOccurrenceRideDto> Rides { get; set; } = new();
}

public class GroupOccurrenceRideDto
{
    public int RideShareId { get; set; }
    public int? DriverUserId { get; set; }
    public DateTime DepartureUtc { get; set; }
    public string Status { get; set; } = "";
}
