using fyp_Humrah.DTOs.RideTracking;

using fyp_Humrah.Services.Common.RideTracking;
using fyp_Humrah.Services.RideManagement.DriverRide;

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

    public class RideTrackingController : ControllerBase
    {
        private readonly IRideTrackingService _tracking;

        public RideTrackingController(
            IRideTrackingService tracking)
        {
            _tracking = tracking;
        }


        // ==========================================
        // 1. ENABLE OR DISABLE LOCATION SHARING
        // ==========================================

        [HttpPut("sharing")]
        public Task<IActionResult> SetSharing(
            int rideId,
            [FromBody] LocationSharingDto request)
        {
            return ExecuteAsync(async userId =>
            {
                var result =
                    await _tracking.SetSharingAsync(
                        userId,
                        rideId,
                        request
                    );

                return Ok(result);
            });
        }


        // ==========================================
        // 2. UPDATE LIVE GPS LOCATION
        // ==========================================

        [HttpPost("location")]
        public Task<IActionResult> UpdateLocation(
            int rideId,
            [FromBody] LocationUpdateDto request)
        {
            return ExecuteAsync(async userId =>
            {
                var result =
                    await _tracking.UpdateLocationAsync(
                        userId,
                        rideId,
                        request
                    );

                return Ok(result);
            });
        }


        // ==========================================
        // 3. GET AUTHORIZED TRACKING INFORMATION
        // ==========================================

        [HttpGet]
        public Task<IActionResult> GetTracking(
            int rideId)
        {
            return ExecuteAsync(async userId =>
            {
                var result =
                    await _tracking.GetTrackingAsync(
                        userId,
                        rideId
                    );

                return Ok(result);
            });
        }


        // ==========================================
        // 4. COMMON JWT AND ERROR HANDLING
        // ==========================================

        private async Task<IActionResult> ExecuteAsync(
            Func<int, Task<IActionResult>> operation)
        {
            // JWT se actual user ki ID receive karna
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
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new
                {
                    message =
                        "Tracking information has changed."
                });
            }
            catch (SqlException ex)
                when (
                    ex.Number == 1205 ||
                    ex.Number == 1222
                )
            {
                return Conflict(new
                {
                    message =
                        "Another ride operation is in progress."
                });
            }
            catch (DbUpdateException ex)
                when (
                    ex.InnerException is SqlException sql &&
                    (
                        sql.Number == 1205 ||
                        sql.Number == 1222 ||
                        sql.Number == 2601 ||
                        sql.Number == 2627
                    ))
            {
                return Conflict(new
                {
                    message =
                        "A competing tracking operation occurred."
                });
            }
        }
    }
}
