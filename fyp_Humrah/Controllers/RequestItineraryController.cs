using fyp_Humrah.Services.Routing;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace fyp_Humrah.Controllers;

[ApiController]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[Route("api/rides/{rideId:int}/requests/{requestId:int}/itinerary-preview")]
public sealed class RequestItineraryController(RequestItineraryPreviewService previews) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Preview(int rideId, int requestId, CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirst("sub")?.Value, out var driverId) || driverId <= 0)
            return Unauthorized();

        var result = await previews.PreviewAsync(rideId, requestId, driverId, cancellationToken);
        return result.Preview is not null ? Ok(result.Preview) : StatusCode(result.Status, new { code = result.Error });
    }
}
