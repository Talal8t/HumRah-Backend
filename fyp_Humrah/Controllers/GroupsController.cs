using fyp_Humrah.DTOs.Groups;
using fyp_Humrah.Services.Groups;
using fyp_Humrah.Services.RideManagement.DriverRide;
using HumRah.Routing;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Controllers;

[ApiController]
[Route("api/groups")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class GroupsController : ControllerBase
{
    private readonly IGroupService _groups;
    public GroupsController(IGroupService groups) { _groups = groups; }

    [HttpPost]
    public Task<IActionResult> Create(CreateGroupDto input) =>
        Execute(async u => Ok(await _groups.CreateAsync(u, input)));

    [HttpGet]
    public Task<IActionResult> Mine() =>
        Execute(async u => Ok(await _groups.GetMineAsync(u)));

    [HttpGet("{groupId:int}")]
    public Task<IActionResult> Get(int groupId) =>
        Execute(async u => Ok(await _groups.GetAsync(u, groupId)));

    [HttpPut("{groupId:int}")]
    public Task<IActionResult> Update(int groupId, CreateGroupDto input) =>
        Execute(async u => Ok(await _groups.UpdateAsync(u, groupId, input)));

    [HttpPost("{groupId:int}/leave")]
    public Task<IActionResult> Leave(int groupId) => Execute(async u =>
    { await _groups.LeaveAsync(u, groupId); return NoContent(); });

    [HttpDelete("{groupId:int}/members/{memberUserId:int}")]
    public Task<IActionResult> Remove(int groupId, int memberUserId) =>
        Execute(async u =>
        { await _groups.RemoveAsync(u, groupId, memberUserId); return NoContent(); });

    [HttpPost("{groupId:int}/deactivate")]
    public Task<IActionResult> Deactivate(int groupId) => Execute(async u =>
    { await _groups.DeactivateAsync(u, groupId); return NoContent(); });

    [HttpPost("{groupId:int}/invitations")]
    public Task<IActionResult> Invite(int groupId, GroupInviteDto input) =>
        Execute(async u => Ok(await _groups.InviteAsync(u, groupId, input)));

    [HttpGet("invitations")]
    public Task<IActionResult> Invitations() =>
        Execute(async u => Ok(await _groups.GetInvitationsAsync(u)));

    [HttpPost("invitations/{invitationId:int}/accept")]
    public Task<IActionResult> Accept(int invitationId) =>
        Execute(async u => Ok(await _groups.RespondAsync(u, invitationId, true)));

    [HttpPost("invitations/{invitationId:int}/reject")]
    public Task<IActionResult> Reject(int invitationId) =>
        Execute(async u => Ok(await _groups.RespondAsync(u, invitationId, false)));

    [HttpPost("{groupId:int}/routes")]
    public Task<IActionResult> CreateRoute(int groupId, CreateGroupRouteDto input,
        CancellationToken ct) => Execute(async u =>
            Ok(await _groups.CreateRouteAsync(u, groupId, input, ct)));

    [HttpGet("{groupId:int}/routes")]
    public Task<IActionResult> Routes(int groupId) =>
        Execute(async u => Ok(await _groups.GetRoutesAsync(u, groupId)));

    [HttpPost("{groupId:int}/routes/{routeId:int}/deactivate")]
    public Task<IActionResult> DeactivateRoute(int groupId, int routeId) =>
        Execute(async u =>
        { await _groups.DeactivateRouteAsync(u, groupId, routeId); return NoContent(); });

    [HttpPost("{groupId:int}/schedules")]
    public Task<IActionResult> CreateSchedule(int groupId,
        CreateGroupScheduleDto input) => Execute(async u =>
            Ok(await _groups.CreateScheduleAsync(u, groupId, input)));

    [HttpGet("{groupId:int}/schedules")]
    public Task<IActionResult> Schedules(int groupId) =>
        Execute(async u => Ok(await _groups.GetSchedulesAsync(u, groupId)));

    [HttpPost("{groupId:int}/schedules/{scheduleId:int}/deactivate")]
    public Task<IActionResult> DeactivateSchedule(int groupId, int scheduleId) =>
        Execute(async u =>
        { await _groups.DeactivateScheduleAsync(u, groupId, scheduleId); return NoContent(); });

    [HttpGet("{groupId:int}/schedules/{scheduleId:int}/occurrences")]
    public Task<IActionResult> Occurrences(int groupId, int scheduleId, [FromQuery] int days = 14) =>
        Execute(async u => Ok(await _groups.GetOccurrencesAsync(u, groupId, scheduleId, days)));

    private async Task<IActionResult> Execute(Func<int, Task<IActionResult>> action)
    {
        // JWT sub se authenticated database UserId milti hai.
        if (!int.TryParse(User.FindFirst("sub")?.Value, out int userId) ||
            userId <= 0) return Unauthorized();
        try { return await action(userId); }
        catch (RideOperationException ex)
        { return StatusCode(ex.StatusCode, new { message = ex.Message }); }
        catch (RoutingException ex)
        {
            if (ex.Code == "InvalidInput")
                return BadRequest(new { code = ex.Code, message = ex.Message });
            if (ex.Code == "NoRoute")
                return UnprocessableEntity(new { code = ex.Code, message = ex.Message });
            return StatusCode(502, new { code = ex.Code, message = ex.Message });
        }
        catch (HttpRequestException)
        { return StatusCode(503, new { message = "Routing engine is unavailable." }); }
        catch (OperationCanceledException) when (!HttpContext.RequestAborted.IsCancellationRequested)
        { return StatusCode(504, new { message = "Routing request timed out." }); }
        catch (DbUpdateConcurrencyException)
        { return Conflict(new { message = "Group information changed." }); }
        catch (SqlException ex) when (ex.Number == 1205 || ex.Number == 1222)
        { return Conflict(new { message = "Concurrent group operation." }); }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sql &&
            (sql.Number == 2601 || sql.Number == 2627 ||
             sql.Number == 1205 || sql.Number == 1222))
        { return Conflict(new { message = "Concurrent group operation." }); }
    }
}
