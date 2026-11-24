using fyp_Humrah.DTOs.Routing;
using fyp_Humrah.Services.Routing;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace fyp_Humrah.Controllers;

[ApiController]
[Route("api/routing")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public sealed class RoutingController(IRoutingService routingService) : ControllerBase
{
    [HttpPost("preview")]
    public async Task<IActionResult> Preview(RoutePreviewRequest request, CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirst("sub")?.Value, out var userId) || userId <= 0)
            return Unauthorized();

        var result = await routingService.PreviewAsync(request, cancellationToken);
        if (result.Preview is not null)
            return Ok(result.Preview);

        return result.Error switch
        {
            RoutePreviewError.InvalidInput => BadRequest(new
                { code = "invalid_route_input", message = "Provide valid distinct coordinates, up to eight stops, and the fastest preference." }),
            RoutePreviewError.NoRoute => UnprocessableEntity(new
                { code = "no_route", message = "No road route was found for these points." }),
            RoutePreviewError.Timeout => StatusCode(504, new
                { code = "routing_timeout", message = "The routing provider timed out." }),
            _ => StatusCode(503, new
                { code = "routing_unavailable", message = "The routing provider is unavailable." })
        };
    }
}
