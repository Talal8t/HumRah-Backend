using fyp_Humrah.Services.Common.RideTracking;
using fyp_Humrah.Services.RideManagement.DriverRide;
using HumRah.Routing;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Controllers
{
    [ApiController]
    [Route("api/rides/{rideId:int}/tracking/navigation")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class RideNavigationController : ControllerBase
    {
        private readonly IRideNavigationService _navigation;

        public RideNavigationController(IRideNavigationService navigation)
        {
            _navigation = navigation;
        }

        // Driver ki latest saved GPS se navigation process karna
        [HttpPost("process")]
        public Task<IActionResult> Process(
            int rideId, CancellationToken cancellationToken)
        {
            return ExecuteAsync(async userId => Ok(
                await _navigation.ProcessAsync(
                    userId, rideId, cancellationToken)));
        }

        // Driver current route aur progress retrieve karega
        [HttpGet]
        public Task<IActionResult> Get(int rideId)
        {
            return ExecuteAsync(async userId => Ok(
                await _navigation.GetAsync(userId, rideId)));
        }

        // JWT se authenticated user ki ID lena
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
                return Conflict(new { message = "Navigation state changed." });
            }
            catch (SqlException ex) when (ex.Number == 1205 || ex.Number == 1222)
            {
                return Conflict(new { message = "Another ride operation is in progress." });
            }
            catch (DbUpdateException ex) when (
                ex.InnerException is SqlException sql &&
                (sql.Number == 1205 || sql.Number == 1222 ||
                 sql.Number == 2601 || sql.Number == 2627))
            {
                return Conflict(new { message = "A competing navigation operation occurred." });
            }
            catch (RoutingException)
            {
                return StatusCode(502, new { message = "Remaining route is unavailable." });
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, new { message = "Local routing engine is unavailable." });
            }
            catch (OperationCanceledException)
                when (!HttpContext.RequestAborted.IsCancellationRequested)
            {
                return StatusCode(504, new { message = "Routing request timed out." });
            }
        }
    }
}
