using fyp_Humrah.Services.Common.RideTracking;
using fyp_Humrah.Services.RideManagement.DriverRide;
using HumRah.Routing;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace fyp_Humrah.Controllers
{
    [ApiController]
    [Route("api/rides/{rideId:int}/tracking")]
    [Authorize(AuthenticationSchemes =
        JwtBearerDefaults.AuthenticationScheme)]
    public class PickupEtaController : ControllerBase
    {
        private readonly IPickupEtaService _eta;

        public PickupEtaController(IPickupEtaService eta)
        {
            _eta = eta;
        }

        // Driver ki request par latest pickup ETA calculate karna
        [HttpPost("pickup-eta/refresh")]
        public Task<IActionResult> Refresh(
            int rideId, CancellationToken cancellationToken)
        {
            return ExecuteAsync(async userId =>
            {
                var result = await _eta.RefreshAsync(
                    userId, rideId, cancellationToken);
                return Ok(result);
            });
        }

        // Driver ya authorized rider apni prediction dekh sakta hai
        [HttpGet("pickup-eta")]
        public Task<IActionResult> Get(int rideId)
        {
            return ExecuteAsync(async userId =>
            {
                var result = await _eta.GetAsync(userId, rideId);
                return Ok(result);
            });
        }

        // Driver ka next intermediate stop complete karna
        [HttpPost("driver-stops/{stopId:int}/complete")]
        public Task<IActionResult> CompleteDriverStop(int rideId, int stopId)
        {
            return ExecuteAsync(async userId =>
            {
                var result = await _eta.CompleteDriverStopAsync(
                    userId, rideId, stopId);
                return Ok(result);
            });
        }

        // JWT aur common error handling
        private async Task<IActionResult> ExecuteAsync(
            Func<int, Task<IActionResult>> operation)
        {
            if (!int.TryParse(User.FindFirst("sub")?.Value, out int userId))
                return Unauthorized();

            try
            {
                return await operation(userId);
            }
            catch (RideOperationException ex)
            {
                return StatusCode(ex.StatusCode, new { message = ex.Message });
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new { message = "Ride changed. Refresh again." });
            }
            catch (SqlException ex) when (ex.Number == 1205 || ex.Number == 1222)
            {
                return Conflict(new
                {
                    message = "Another ride operation is in progress."
                });
            }
            catch (DbUpdateException ex) when (
                ex.InnerException is SqlException sql &&
                (sql.Number == 1205 || sql.Number == 1222 ||
                 sql.Number == 2601 || sql.Number == 2627))
            {
                return Conflict(new
                {
                    message = "A competing ETA operation occurred."
                });
            }
            catch (RoutingException)
            {
                return StatusCode(502, new { message = "Remaining route is unavailable." });
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, new { message = "Local routing engine is unavailable." });
            }
            catch (OperationCanceledException) when (
                !HttpContext.RequestAborted.IsCancellationRequested)
            {
                return StatusCode(504, new { message = "Routing request timed out." });
            }
        }
    }
}
