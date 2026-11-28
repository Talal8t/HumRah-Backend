using fyp_Humrah.Services.Matching.RideMatching;
using fyp_Humrah.Services.RideManagement.DriverRide;

using HumRah.Routing;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace fyp_Humrah.Controllers
{
    [ApiController]

    [Route("api/matching")]

    [Authorize(AuthenticationSchemes =
        JwtBearerDefaults.AuthenticationScheme)]

    public class RideMatchingController
        : ControllerBase
    {
        private readonly IRideMatchingService _matching;

        public RideMatchingController(
            IRideMatchingService matching)
        {
            _matching = matching;
        }


        // ==========================================
        // RIDER FINDS MATCHING DRIVERS
        // ==========================================

        [HttpGet("rider/{tripPlanId:int}/rides")]
        public Task<IActionResult> FindRides(
            int tripPlanId,
            CancellationToken cancellationToken)
        {
            return ExecuteAsync(async userId =>
            {
                var result = await _matching
                    .FindRidesForRiderAsync(
                        userId,
                        tripPlanId,
                        cancellationToken
                    );

                return Ok(result);
            });
        }


        // ==========================================
        // DRIVER FINDS MATCHING RIDERS
        // ==========================================

        [HttpGet("driver/{rideId:int}/riders")]
        public Task<IActionResult> FindRiders(
            int rideId,
            CancellationToken cancellationToken)
        {
            return ExecuteAsync(async userId =>
            {
                var result = await _matching
                    .FindRidersForDriverAsync(
                        userId,
                        rideId,
                        cancellationToken
                    );

                return Ok(result);
            });
        }


        // ==========================================
        // COMMON JWT AND ERROR HANDLING
        // ==========================================

        private async Task<IActionResult> ExecuteAsync(
            Func<int, Task<IActionResult>> operation)
        {
            // JWT se logged-in user identify karna
            if (!int.TryParse(
                User.FindFirst("sub")?.Value,
                out int userId))
            {
                return Unauthorized();
            }

            try
            {
                return await operation(userId);
            }
            catch (RideOperationException ex)
            {
                return StatusCode(
                    ex.StatusCode,
                    new
                    {
                        message = ex.Message
                    }
                );
            }
            catch (RoutingException)
            {
                return StatusCode(502, new
                {
                    message =
                        "Routing engine returned invalid data."
                });
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, new
                {
                    message =
                        "Routing engine is unavailable."
                });
            }
            catch (OperationCanceledException)
                when (!HttpContext.RequestAborted
                    .IsCancellationRequested)
            {
                return StatusCode(504, new
                {
                    message =
                        "Routing request timed out."
                });
            }
        }
    }
}