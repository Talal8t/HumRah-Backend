using fyp_Humrah.DTOs.RiderTripPlan;

using fyp_Humrah.Services.RideManagement.RiderTripPlan;
using fyp_Humrah.Services.RideManagement.DriverRide;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace fyp_Humrah.Controllers
{
    [ApiController]

    [Route("api/rider/trip-plans")]

    [Authorize(AuthenticationSchemes =
        JwtBearerDefaults.AuthenticationScheme)]

    public class RiderTripPlanController: ControllerBase
    {
        private readonly IRiderTripPlanService
            _tripPlanService;

        public RiderTripPlanController(
            IRiderTripPlanService tripPlanService)
        {
            _tripPlanService = tripPlanService;
        }


        // ==========================================
        // 1. CREATE TRIP PLAN
        // ==========================================

        [HttpPost]
        public Task<IActionResult> CreateTripPlan(
            [FromBody] CreateTripPlanDto request)
        {
            return ExecuteAsync(async userId =>
            {
                var plan = await _tripPlanService
                    .CreateTripPlanAsync(
                        userId,
                        request
                    );

                return CreatedAtAction(
                    nameof(GetTripPlanById),
                    new
                    {
                        tripPlanId = plan.TripPlanId
                    },
                    plan
                );
            });
        }


        // ==========================================
        // 2. GET ALL MY TRIP PLANS
        // ==========================================

        [HttpGet]
        public Task<IActionResult> GetMyTripPlans()
        {
            return ExecuteAsync(async userId =>
            {
                var plans = await _tripPlanService
                    .GetMyTripPlansAsync(userId);

                return Ok(plans);
            });
        }


        // ==========================================
        // 3. GET SPECIFIC TRIP PLAN
        // ==========================================

        [HttpGet("{tripPlanId:int}")]
        public Task<IActionResult> GetTripPlanById(
            int tripPlanId)
        {
            return ExecuteAsync(async userId =>
            {
                var plan = await _tripPlanService
                    .GetTripPlanByIdAsync(
                        userId,
                        tripPlanId
                    );

                if (plan == null)
                {
                    return NotFound(new
                    {
                        message = "Trip plan not found."
                    });
                }

                return Ok(plan);
            });
        }


        // ==========================================
        // 4. UPDATE TRIP PLAN
        // ==========================================

        [HttpPut("{tripPlanId:int}")]
        public Task<IActionResult> UpdateTripPlan(
            int tripPlanId,
            [FromBody] CreateTripPlanDto request)
        {
            return ExecuteAsync(async userId =>
            {
                var plan = await _tripPlanService
                    .UpdateTripPlanAsync(
                        userId,
                        tripPlanId,
                        request
                    );

                if (plan == null)
                {
                    return NotFound(new
                    {
                        message = "Trip plan not found."
                    });
                }

                return Ok(plan);
            });
        }


        // ==========================================
        // 5. CANCEL TRIP PLAN
        // ==========================================

        [HttpPatch("{tripPlanId:int}/cancel")]
        public Task<IActionResult> CancelTripPlan(
            int tripPlanId)
        {
            return ExecuteAsync(async userId =>
            {
                bool cancelled =
                    await _tripPlanService
                        .CancelTripPlanAsync(
                            userId,
                            tripPlanId
                        );

                if (!cancelled)
                {
                    return NotFound(new
                    {
                        message = "Trip plan not found."
                    });
                }

                return Ok(new
                {
                    message =
                        "Trip plan cancelled successfully."
                });
            });
        }


        // ==========================================
        // COMMON AUTHENTICATION AND ERROR HANDLING
        // ==========================================

        private async Task<IActionResult> ExecuteAsync(
            Func<int, Task<IActionResult>> operation)
        {
            // JWT se logged-in user ki ID lena
            if (!int.TryParse(
                User.FindFirst("sub")?.Value,
                out int userId))
            {
                return Unauthorized();
            }

            try
            {
                // Authenticated user ka operation execute karna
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
        }
        [HttpGet("smoking-preference")]
        public Task<IActionResult> GetSmokingPreference()
        {
            return ExecuteAsync(async userId =>
            {
                int preferenceId =
                    await _tripPlanService
                        .GetSmokingPreferenceIdAsync();

                return Ok(new
                {
                    preferenceId = preferenceId
                });
            });
        }
    }
}