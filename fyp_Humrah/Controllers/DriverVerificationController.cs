
using fyp_Humrah.DTOs.DriverVerification;
using fyp_Humrah.Services.Verification.DriverVerification;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Controllers;

[ApiController]
[Route("api/driver-verification")]
[Authorize(
    AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class DriverVerificationController : ControllerBase
{
    private readonly IDriverVerificationService _service;

    public DriverVerificationController(
        IDriverVerificationService service)
    {
        _service = service;
    }

    [HttpPost("submit")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(50_000_000)]
    public async Task<IActionResult> Submit(
        [FromForm] DriverVerificationRequestDto request,
        CancellationToken cancellationToken)
    {
        string? userIdClaim = User.FindFirst("sub")?.Value;

        if (!int.TryParse(userIdClaim, out int userId))
            return Unauthorized();

        try
        {
            int vehicleId =
                await _service.SubmitDriverVerificationAsync(
                    userId,
                    request,
                    cancellationToken);

            return Ok(new
            {
                Message = "Driver verification completed (demo approval).",
                VehicleId = vehicleId,
                DriverVerified = true
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { Message = ex.Message });
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is SqlException sql &&
            sql.Number is 2601 or 2627 &&
            sql.Message.Contains("UX_Vehicle_Authority_Registration", StringComparison.OrdinalIgnoreCase))
        {
            // SQL unique index concurrent submissions ke liye bhi duplicate rokta hai.
            return Conflict(new { Message = "Vehicle registration is already in use." });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { Message = ex.Message });
        }
    }

    [HttpGet("status")]
    public async Task<IActionResult> GetStatus(
        CancellationToken cancellationToken)
    {
        string? userIdClaim =
            User.FindFirst("sub")?.Value;

        if (!int.TryParse(userIdClaim, out int userId))
            return Unauthorized();

        var result = await _service.GetStatusAsync(
            userId, cancellationToken);

        if (result == null)
            return NotFound(new
            {
                Message = "User not found."
            });

        return Ok(result);
    }

}
