using System;
using System.Threading.Tasks;
using fyp_Humrah.DTOs.Groups;
using fyp_Humrah.Services.Common.Messaging;
using fyp_Humrah.Services.Groups;
using fyp_Humrah.Services.RideManagement.DriverRide;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Controllers;

[ApiController]
[Route("api/groups/{groupId:int}/messages")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class GroupMessagingController : ControllerBase
{
    private readonly GroupMessagingService _messaging;

    public GroupMessagingController(GroupMessagingService messaging)
    {
        _messaging = messaging;
    }

    [HttpGet]
    public Task<IActionResult> GetMessages(int groupId,
        [FromQuery] int? beforeId = null, [FromQuery] int? afterId = null,
        [FromQuery] int take = 30)
    {
        return ExecuteAsync(async userId => Ok(await _messaging.GetMessagesAsync(
            userId, groupId, beforeId, afterId, take)));
    }

    [HttpPost]
    public Task<IActionResult> SendMessage(int groupId, [FromBody] SendGroupMessageDto input)
    {
        return ExecuteAsync(async userId => Ok(await _messaging.SendMessageAsync(
            userId, groupId, input)));
    }

    private async Task<IActionResult> ExecuteAsync(Func<int, Task<IActionResult>> operation)
    {
        Response.Headers["Cache-Control"] = "no-store";
        // Sender ki identity body se nahi, authenticated JWT sub se lo.
        if (!int.TryParse(User.FindFirst("sub")?.Value, out int userId) || userId <= 0)
            return Unauthorized();

        try
        {
            return await operation(userId);
        }
        // UUID doosre message ya group ke liye use ho chuki hai.
        catch (GroupMessageIdentityConflictException ex)
        {
            return Conflict(new
            {
                message = ex.Message,
                code = "GROUP_CHAT_IDENTITY_CONFLICT"
            });
        }
        catch (RideOperationException ex)
        {
            // Is service mein baqi 409 existing group lock conflict hai.
            if (ex.StatusCode == 409)
                return Conflict(new
                {
                    message = ex.Message,
                    code = "GROUP_CHAT_RETRYABLE_CONFLICT"
                });

            return StatusCode(ex.StatusCode, new { message = ex.Message });
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new
            {
                message = "Group conversation changed. Refresh and retry.",
                code = "GROUP_CHAT_RETRYABLE_CONFLICT"
            });
        }
        catch (Exception ex) when (MessageIdempotencyPolicy.SqlErrorNumber(ex) is 1205 or 1222)
        {
            return Conflict(new
            {
                message = "Concurrent group operation. Refresh before retrying; reuse the same message UUID.",
                code = "GROUP_CHAT_RETRYABLE_CONFLICT"
            });
        }
        catch (DbUpdateException ex) when (MessageIdempotencyPolicy.SqlErrorNumber(ex) is 2601 or 2627)
        {
            // Competing submission ko duplicate record nahi banane dena.
            return Conflict(new
            {
                message = "Message operation conflicted. Refresh and retry the same UUID.",
                code = "GROUP_CHAT_RETRYABLE_CONFLICT"
            });
        }
        // Unexpected errors existing global exception handler handle karega.
    }
}
