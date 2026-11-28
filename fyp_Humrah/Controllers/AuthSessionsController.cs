using fyp_Humrah.Services.Authentication.Sessions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace fyp_Humrah.Controllers;
[ApiController,Route("api/auth"),Authorize(AuthenticationSchemes=JwtBearerDefaults.AuthenticationScheme)]
public class AuthSessionsController(AuthSessionService sessions):ControllerBase
{
    private int UserId=>int.Parse(User.FindFirst("sub")!.Value);
    [AllowAnonymous,HttpPost("refresh"),EnableRateLimiting("auth-sensitive")]
    public async Task<IActionResult> Refresh(RefreshRequest input){Response.Headers.CacheControl="no-store";return Ok(await sessions.RefreshAsync(input.RefreshToken));}
    [HttpGet("sessions")]public async Task<IActionResult> List()=>Ok(await sessions.ListAsync(UserId));
    [HttpPost("logout")]public async Task<IActionResult> Logout()
    {
        if(!Guid.TryParse(User.FindFirst("sid")?.Value,out Guid sid))return Unauthorized();
        await sessions.RevokeAsync(UserId,sid);return NoContent();
    }
    [HttpPost("logout-all")]public async Task<IActionResult> LogoutAll(){await sessions.RevokeAsync(UserId,null);return NoContent();}
    [HttpDelete("sessions/{sessionId:guid}")]public async Task<IActionResult> Revoke(Guid sessionId){await sessions.RevokeAsync(UserId,sessionId);return NoContent();}
    [HttpPost("recovery-code"),EnableRateLimiting("auth-sensitive")]
    public async Task<IActionResult> Generate(RecoverySetupRequest input){Response.Headers.CacheControl="no-store";return Ok(await sessions.GenerateRecoveryAsync(UserId,input.CurrentPassword));}
    [AllowAnonymous,HttpPost("recovery/reset"),EnableRateLimiting("auth-sensitive")]
    public async Task<IActionResult> Reset(RecoveryResetRequest input){await sessions.ResetAsync(input);return NoContent();}
}
