using fyp_Humrah.DTOs.Groups;

namespace fyp_Humrah.Services.Groups;

public interface IGroupService
{
    Task<GroupDto> CreateAsync(int userId, CreateGroupDto input);
    Task<List<GroupDto>> GetMineAsync(int userId);
    Task<GroupDto> GetAsync(int userId, int groupId);
    Task<GroupDto> UpdateAsync(int userId, int groupId,
        CreateGroupDto input);
    Task LeaveAsync(int userId, int groupId);
    Task RemoveAsync(int userId, int groupId, int memberUserId);
    Task DeactivateAsync(int userId, int groupId);
    Task<GroupInvitationDto> InviteAsync(int userId, int groupId,
        GroupInviteDto input);
    Task<List<GroupInvitationDto>> GetInvitationsAsync(int userId);
    Task<GroupInvitationDto> RespondAsync(int userId,
        int invitationId, bool accept);
    Task<GroupRouteDto> CreateRouteAsync(int userId, int groupId,
        CreateGroupRouteDto input, CancellationToken ct);
    Task<List<GroupRouteDto>> GetRoutesAsync(int userId, int groupId);
    Task<GroupScheduleDto> CreateScheduleAsync(int userId, int groupId,
        CreateGroupScheduleDto input);
    Task<List<GroupScheduleDto>> GetSchedulesAsync(int userId,
        int groupId);
    Task DeactivateRouteAsync(int userId, int groupId, int routeId);
    Task DeactivateScheduleAsync(int userId, int groupId,
        int scheduleId);
    Task<List<GroupOccurrenceDto>> GetOccurrencesAsync(
        int userId, int groupId, int scheduleId, int days);
}
