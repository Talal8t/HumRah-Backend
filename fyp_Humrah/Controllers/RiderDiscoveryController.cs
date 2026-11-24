using fyp_Humrah.DTOs.Rides;
using fyp_Humrah.Services.Matching.RideMatching;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace fyp_Humrah.Controllers;

[ApiController]
[Route("api/rider/rides")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public sealed class RiderDiscoveryController(IRideMatchingService matching) : ControllerBase
{
    [HttpPost("search")]
    public async Task<IActionResult> Search(RideDiscoveryRequest request, CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirst("sub")?.Value, out var userId) || userId <= 0)
            return Unauthorized();

        var rides = await matching.SearchAsync(userId, request, cancellationToken);
        if (rides is null)
            return BadRequest(new { code = "invalid_search_input" });
        return Ok(rides);
    }
}
