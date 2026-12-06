using fyp_Humrah.DTOs.DriverRide;
using fyp_Humrah.Services.RideManagement.DriverRide;
using fyp_Humrah.Services.CostSharing.CostEstimation;
using HumRah.Routing;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace fyp_Humrah.Controllers
{
    [ApiController]

    [Route("api/driver/rides")]

    [Authorize(AuthenticationSchemes =
        JwtBearerDefaults.AuthenticationScheme)]

    public class DriverRideController : ControllerBase
    {
        private readonly IDriverRideService _rideService;

        // Journey cost calculate karne ke liye service
        private readonly ICostEstimationService _costEstimation;

        public DriverRideController(
            IDriverRideService rideService,
            ICostEstimationService costEstimation)
        {
            _rideService = rideService;

            _costEstimation = costEstimation;
        }

        // ==========================================
        // ESTIMATE JOURNEY COST
        // ==========================================

        [HttpGet("estimate")]
        public IActionResult EstimateCost(
    [FromQuery] decimal distanceKm)
        {
            // JWT se logged-in user verify karo
            if (!int.TryParse(
                User.FindFirst("sub")?.Value,
                out int userId))
            {
                return Unauthorized();
            }

            // Distance ko 3 decimal places tak round karo
            distanceKm = Math.Round(distanceKm, 3);

            // Valid distance required hai
            if (distanceKm <= 0)
            {
                return BadRequest(new
                {
                    message = "Route distance must be positive."
                });
            }

            try
            {
                // Journey cost ki complete details hasil karo
                var estimate = _costEstimation
                    .EstimateJourneyCostDetails(distanceKm);

                // Flutter ko complete cost breakdown return karo
                return Ok(estimate);
            }
            catch (OverflowException)
            {
                return BadRequest(new
                {
                    message = "Invalid route distance."
                });
            }
        }
        // ==========================================
        // 1. PUBLISH RIDE
        // ==========================================

        [HttpPost]
        public Task<IActionResult> PublishRide(
            [FromBody] PublishRideRequestDto request)
        {
            return ExecuteAsync(async userId =>
            {
                var ride = await _rideService
                    .PublishRideAsync(
                        userId,
                        request
                    );

                return CreatedAtAction(
                    nameof(GetRideById),
                    new
                    {
                        rideId = ride.RideShareId
                    },
                    ride
                );
            });
        }


        // ==========================================
        // 2. GET ALL MY RIDES
        // ==========================================

        [HttpGet]
        public Task<IActionResult> GetMyRides()
        {
            return ExecuteAsync(async userId =>
            {
                var rides = await _rideService
                    .GetMyRidesAsync(userId);

                return Ok(rides);
            });
        }


        // ==========================================
        // 3. GET SPECIFIC RIDE
        // ==========================================

        [HttpGet("{rideId:int}")]
        public Task<IActionResult> GetRideById(
            int rideId)
        {
            return ExecuteAsync(async userId =>
            {
                var ride = await _rideService
                    .GetRideByIdAsync(
                        userId,
                        rideId
                    );

                if (ride == null)
                {
                    return NotFound(new
                    {
                        message = "Ride not found."
                    });
                }

                return Ok(ride);
            });
        }


        // ==========================================
        // 4. UPDATE RIDE
        // ==========================================

        [HttpPut("{rideId:int}")]
        public Task<IActionResult> UpdateRide(
            int rideId,
            [FromBody] UpdateRideRequestDto request)
        {
            return ExecuteAsync(async userId =>
            {
                var ride = await _rideService
                    .UpdateRideAsync(
                        userId,
                        rideId,
                        request,
                        request.RowVersion
                    );

                if (ride == null)
                {
                    return NotFound(new
                    {
                        message = "Ride not found."
                    });
                }

                return Ok(ride);
            });
        }


        // ==========================================
        // 5. CANCEL RIDE
        // ==========================================

        [HttpPatch("{rideId:int}/cancel")]
        public Task<IActionResult> CancelRide(
            int rideId,
            [FromBody] CancelRideRequestDto request)
        {
            return ExecuteAsync(async userId =>
            {
                bool cancelled = await _rideService
                    .CancelRideAsync(
                        userId,
                        rideId,
                        request.RowVersion
                    );

                if (!cancelled)
                {
                    return NotFound(new
                    {
                        message = "Ride not found."
                    });
                }

                return Ok(new
                {
                    message = "Ride cancelled successfully."
                });
            });
        }


        // ==========================================
        // COMMON AUTHENTICATION AND ERROR HANDLING
        // ==========================================

        private async Task<IActionResult> ExecuteAsync(
            Func<int, Task<IActionResult>> operation)
        {
            // Existing controller jaisa JWT sub claim
            if (!int.TryParse(
                User.FindFirst("sub")?.Value,
                out int userId))
            {
                return Unauthorized();
            }

            try
            {
                // Authenticated user ke liye action run karna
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
                        "Ride was modified. Retrieve it again."
                });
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
            catch (RoutingException ex)
            {
                if (ex.Code == "InvalidInput")
                {
                    return BadRequest(new
                    {
                        message = ex.Message
                    });
                }

                if (ex.Code == "NoRoute")
                {
                    return UnprocessableEntity(new
                    {
                        message = ex.Message
                    });
                }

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
