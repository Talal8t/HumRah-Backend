
using fyp_Humrah.Services.ProfileActivity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace fyp_Humrah.Controllers;

[ApiController]
[Route("api/profile")]
[Authorize(AuthenticationSchemes =
    JwtBearerDefaults.AuthenticationScheme)]
public class ProfileActivityController : ControllerBase
{
    private readonly IProfileActivityService _activityService;

    public ProfileActivityController(
        IProfileActivityService activityService)
    {
        _activityService = activityService;
    }

    // ==========================================
    // RIDER ACTIVITY
    // ==========================================

    [HttpGet("rider/activity")]
    public async Task<IActionResult> GetRiderActivity()
    {
        // JWT se logged-in user ID retrieve karo
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        // Rider activity service call karo
        var activity = await _activityService
            .GetRiderActivityAsync(userId);

        if (activity == null)
        {
            return NotFound(new
            {
                Message = "User not found."
            });
        }

        return Ok(activity);
    }

    // ==========================================
    // DRIVER ACTIVITY
    // ==========================================

    [HttpGet("driver/activity")]
    public async Task<IActionResult> GetDriverActivity()
    {
        // JWT se logged-in user ID retrieve karo
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        // Driver activity service call karo
        var activity = await _activityService
            .GetDriverActivityAsync(userId);

        if (activity == null)
        {
            return NotFound(new
            {
                Message = "User not found."
            });
        }

        return Ok(activity);
    }
}
