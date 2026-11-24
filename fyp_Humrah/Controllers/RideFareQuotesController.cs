using fyp_Humrah.Services.CostSharing.CostEstimation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace fyp_Humrah.Controllers;

[ApiController]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[Route("api/rides/{rideId:int}/requests/{requestId:int}/fare-quote")]
public sealed class RideFareQuotesController(RideQuoteService quotes) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Preview(int rideId, int requestId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var riderId))
            return Unauthorized();

        var result = await quotes.PreviewAsync(rideId, requestId, riderId, cancellationToken);
        return result.Quote is not null ? Ok(result.Quote) : StatusCode(result.Status, new { code = result.Error });
    }

    [HttpPost("approve")]
    public async Task<IActionResult> Approve(int rideId, int requestId, RideFareApproval approval,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var riderId))
            return Unauthorized();

        var result = await quotes.ApproveAsync(rideId, requestId, riderId, approval, cancellationToken);
        return result.Quote is not null
            ? StatusCode(result.Status, new { result.ApprovalId, result.Quote })
            : StatusCode(result.Status, new { code = result.Error });
    }

    private bool TryGetUserId(out int riderId) =>
        int.TryParse(User.FindFirst("sub")?.Value, out riderId) && riderId > 0;
}
