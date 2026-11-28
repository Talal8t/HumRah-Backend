using fyp_Humrah.DTOs.RideRequest;

using fyp_Humrah.Services.Booking.RideRequest;
using fyp_Humrah.Services.RideManagement.DriverRide;

using HumRah.Routing;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Controllers
{
    [ApiController]

    [Route("api/ride-requests")]

    [Authorize(AuthenticationSchemes =
        JwtBearerDefaults.AuthenticationScheme)]

    public class RideRequestController : ControllerBase
    {
        private readonly IRideRequestService _requestService;

        public RideRequestController(
            IRideRequestService requestService)
        {
            _requestService = requestService;
        }


        // ==========================================
        // 1. CREATE REQUEST OR INVITATION
        // ==========================================

        [HttpPost]
        public Task<IActionResult> Create(
            [FromBody] CreateRideRequestDto request,
            CancellationToken cancellationToken)
        {
            return ExecuteAsync(async userId =>
            {
                var result =
                    await _requestService.CreateAsync(
                        userId,
                        request,
                        cancellationToken
                    );

                return CreatedAtAction(
                    nameof(GetById),
                    new
                    {
                        requestId = result.RequestId
                    },
                    result
                );
            });
        }


        // ==========================================
        // 2. GET MY REQUESTS
        // ==========================================

        [HttpGet]
        public Task<IActionResult> GetMyRequests(
            [FromQuery] string? direction)
        {
            return ExecuteAsync(async userId =>
            {
                var requests =
                    await _requestService
                        .GetMyRequestsAsync(userId);

                // Incoming requests filter karna
                if (string.Equals(
                    direction,
                    "incoming",
                    StringComparison.OrdinalIgnoreCase))
                {
                    requests = requests
                        .Where(r =>
                            r.Direction == "Incoming")
                        .ToList();
                }

                // Outgoing requests filter karna
                else if (string.Equals(
                    direction,
                    "outgoing",
                    StringComparison.OrdinalIgnoreCase))
                {
                    requests = requests
                        .Where(r =>
                            r.Direction == "Outgoing")
                        .ToList();
                }
                else if (!string.IsNullOrWhiteSpace(direction))
                {
                    return BadRequest(new
                    {
                        message =
                            "Direction must be incoming or outgoing."
                    });
                }

                return Ok(requests);
            });
        }


        // ==========================================
        // 3. GET SPECIFIC REQUEST
        // ==========================================

        [HttpGet("{requestId:int}")]
        public Task<IActionResult> GetById(
            int requestId)
        {
            return ExecuteAsync(async userId =>
            {
                var request =
                    await _requestService.GetByIdAsync(
                        userId,
                        requestId
                    );

                return Ok(request);
            });
        }


        // ==========================================
        // 4. GET LATEST ROUTE AND FARE PREVIEW
        // ==========================================

        [HttpGet("{requestId:int}/preview")]
        public Task<IActionResult> Preview(
            int requestId,
            CancellationToken cancellationToken)
        {
            return ExecuteAsync(async userId =>
            {
                var result =
                    await _requestService.PreviewAsync(
                        userId,
                        requestId,
                        cancellationToken
                    );

                return Ok(result);
            });
        }


        // ==========================================
        // 5. REJECT REQUEST
        // ==========================================

        [HttpPatch("{requestId:int}/reject")]
        public Task<IActionResult> Reject(
            int requestId)
        {
            return ExecuteAsync(async userId =>
            {
                await _requestService.RejectAsync(
                    userId,
                    requestId
                );

                return Ok(new
                {
                    message =
                        "Ride request rejected successfully."
                });
            });
        }


        // ==========================================
        // 6. CANCEL REQUEST
        // ==========================================

        [HttpPatch("{requestId:int}/cancel")]
        public Task<IActionResult> Cancel(
            int requestId)
        {
            return ExecuteAsync(async userId =>
            {
                await _requestService.CancelAsync(
                    userId,
                    requestId
                );

                return Ok(new
                {
                    message =
                        "Ride request cancelled successfully."
                });
            });
        }


        // ==========================================
        // COMMON AUTHENTICATION AND ERROR HANDLING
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
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new
                {
                    message =
                        "Request has changed. Refresh and try again."
                });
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