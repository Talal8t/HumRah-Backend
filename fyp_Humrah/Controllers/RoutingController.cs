using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using fyp_Humrah.DTOs.Matching;
using Microsoft.Extensions.Options;

namespace HumRah.Routing
{
    [ApiController]
    [Route("api/routing")]
    [Authorize]
    public class RoutingController : ControllerBase
    {
        private readonly PlannedStopRouteService _routes;
        private readonly MatchingOptions _limits;

        public RoutingController(PlannedStopRouteService routes, IOptions<MatchingOptions> options)
        {
            _routes = routes;
            _limits = options.Value;
        }

        [HttpGet("limits")]
        public IActionResult GetLimits() => Ok(new
        {
            _limits.DefaultDriverDetourKm,
            _limits.MaximumDriverDetourKm,
            RiderLocationFlexibilityMeters = _limits.EffectiveRiderLocationFlexibilityMeters,
            _limits.MaximumRiderLocationFlexibilityMeters,
            EffectiveMaximumRiderLocationFlexibilityMeters =
                _limits.GetEffectiveRiderFlexibilityMeters(_limits.MaximumRiderLocationFlexibilityMeters),
            _limits.IndividualRiderFlexibilityEnabled,
            _limits.StopoverCorridorKm,
            _limits.MaximumStopoverCorridorKm,
            _limits.MaximumPlannedExtraPercent,
            _limits.MaximumPlannedExtraKm
        });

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
                    await _routes.GetRoutesAsync(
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