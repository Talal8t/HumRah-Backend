using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HumRah.Routing
{
    [ApiController]
    [Route("api/routing")]
    [Authorize]
    public class RoutingController : ControllerBase
    {
        private readonly IRoutingService _routingService;

        public RoutingController(
            IRoutingService routingService)
        {
            _routingService = routingService;
        }

        [HttpPost("routes")]
        public async Task<IActionResult> GetRoutes(
            [FromBody] RouteRequestDto request,
            CancellationToken cancellationToken)
        {
            try
            {
                // Public route preview mein maximum 5 stopovers
                if (request.Stopovers != null &&
                    request.Stopovers.Count > 5)
                {
                    return BadRequest(new
                    {
                        message = "Maximum five stopovers are allowed."
                    });
                }
                // Routing service se routes hasil karna
                RouteResponseDto result =
                    await _routingService.GetRoutesAsync(
                        request,
                        cancellationToken
                    );

                return Ok(result);
            }
            catch (RoutingException ex)
            {
                // Invalid input ka response
                if (ex.Code == "InvalidInput")
                {
                    return BadRequest(new
                    {
                        code = ex.Code,
                        message = ex.Message
                    });
                }

                // Agar driving route available nahi hai
                if (ex.Code == "NoRoute")
                {
                    return UnprocessableEntity(new
                    {
                        code = ex.Code,
                        message = ex.Message
                    });
                }

                // OSRM ka invalid response
                return StatusCode(502, new
                {
                    code = ex.Code,
                    message = ex.Message
                });
            }
            catch (HttpRequestException)
            {
                // Agar OSRM server band ho
                return StatusCode(503, new
                {
                    message = "Routing engine is unavailable."
                });
            }
            catch (OperationCanceledException)
                when (!cancellationToken.IsCancellationRequested)
            {
                // Agar OSRM response mein zyada time lage
                return StatusCode(504, new
                {
                    message = "Routing request timed out."
                });
            }
        }
    }
}