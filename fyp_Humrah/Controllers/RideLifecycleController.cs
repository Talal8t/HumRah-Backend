using fyp_Humrah.DTOs.RideLifecycle;
using fyp_Humrah.Services.RideManagement.DriverRide;
using fyp_Humrah.Services.RideManagement.RideLifecycle;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Controllers
{
    [ApiController]
    [Route("api/rides/{rideId:int}/lifecycle")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class RideLifecycleController : ControllerBase
    {
        private readonly IRideLifecycleService _lifecycle;

        public RideLifecycleController(IRideLifecycleService lifecycle)
        {
            _lifecycle = lifecycle;
        }

        // Driver ko tamam bookings aur rider ko sirf apni booking dikhani hai.
        [ProducesResponseType(typeof(RideLifecycleDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [HttpGet]
        public Task<IActionResult> GetState(int rideId) =>
            ExecuteAsync(userId => _lifecycle.GetStateAsync(userId, rideId));

        // Service ride ownership, stop order aur state transition check karti hai.
        [HttpPost("start")]
        public Task<IActionResult> Start(int rideId) =>
            ExecuteAsync(userId => _lifecycle.ChangeRideAsync(
                userId, rideId, "start"));

        [HttpPost("complete")]
        public Task<IActionResult> Complete(int rideId) =>
            ExecuteAsync(userId => _lifecycle.ChangeRideAsync(
                userId, rideId, "complete"));

        [HttpPost("bookings/{bookingId:int}/arrive")]
        public Task<IActionResult> Arrive(int rideId, int bookingId) =>
            ExecuteAsync(userId => _lifecycle.ChangePassengerAsync(
                userId, rideId, bookingId, "arrive"));

        [HttpPost("bookings/{bookingId:int}/pickup")]
        public Task<IActionResult> Pickup(int rideId, int bookingId) =>
            ExecuteAsync(userId => _lifecycle.ChangePassengerAsync(
                userId, rideId, bookingId, "pickup"));

        [HttpPost("bookings/{bookingId:int}/drop-off")]
        public Task<IActionResult> Dropoff(int rideId, int bookingId) =>
            ExecuteAsync(userId => _lifecycle.ChangePassengerAsync(
                userId, rideId, bookingId, "dropoff"));

        [HttpPost("bookings/{bookingId:int}/no-show")]
        public Task<IActionResult> NoShow(int rideId, int bookingId) =>
            ExecuteAsync(userId => _lifecycle.ChangePassengerAsync(
                userId, rideId, bookingId, "no-show"));

        private async Task<IActionResult> ExecuteAsync(
            Func<int, Task<RideLifecycleDto>> operation)
        {
            // User ID request body se nahi, JWT ke sub claim se lena hai.
            if (!int.TryParse(User.FindFirst("sub")?.Value, out int userId) || userId <= 0)
                return Unauthorized();

            try
            {
                return Ok(await operation(userId));
            }
            catch (RideOperationException ex)
            {
                return StatusCode(ex.StatusCode, new { message = ex.Message });
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new { message = "Ride changed. Refresh and try again." });
            }
            catch (SqlException ex) when (ex.Number is 1205 or 1222)
            {
                return Conflict(new { message = "Another ride operation is in progress." });
            }
            catch (DbUpdateException ex) when (
                ex.InnerException is SqlException sql && sql.Number is 1205 or 1222 or 2601 or 2627)
            {
                return Conflict(new { message = "A competing ride operation occurred." });
            }
        }
    }
}
