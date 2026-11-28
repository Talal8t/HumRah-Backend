using fyp_Humrah.DTOs.Booking;

using fyp_Humrah.Services.Booking.BookingManagement;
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

    [Route("api/bookings")]

    [Authorize(AuthenticationSchemes =
        JwtBearerDefaults.AuthenticationScheme)]

    public class BookingController : ControllerBase
    {
        private readonly IBookingService _bookingService;

        public BookingController(
            IBookingService bookingService)
        {
            _bookingService = bookingService;
        }


        // ==========================================
        // 1. ACCEPT REQUEST
        // ==========================================

        [HttpPost("requests/{requestId:int}/accept")]
        public Task<IActionResult> AcceptRequest(
            int requestId,
            [FromBody] AcceptBookingDto input,
            CancellationToken cancellationToken)
        {
            return ExecuteAsync(async userId =>
            {
                var booking =
                    await _bookingService.AcceptRequestAsync(
                        userId,
                        requestId,
                        input,
                        cancellationToken
                    );

                return Ok(booking);
            });
        }


        // ==========================================
        // 2. GET MY BOOKINGS
        // ==========================================

        [HttpGet]
        public Task<IActionResult> GetMyBookings()
        {
            return ExecuteAsync(async userId =>
            {
                var bookings =
                    await _bookingService
                        .GetMyBookingsAsync(userId);

                return Ok(bookings);
            });
        }


        // ==========================================
        // 3. GET SPECIFIC BOOKING
        // ==========================================

        [HttpGet("{bookingId:int}")]
        public Task<IActionResult> GetBooking(
            int bookingId)
        {
            return ExecuteAsync(async userId =>
            {
                var booking =
                    await _bookingService.GetByIdAsync(
                        userId,
                        bookingId
                    );

                return Ok(booking);
            });
        }


        // ==========================================
        // 4. CANCEL BOOKING
        // ==========================================

        [HttpPatch("{bookingId:int}/cancel")]
        public Task<IActionResult> CancelBooking(
            int bookingId)
        {
            return ExecuteAsync(async userId =>
            {
                await _bookingService.CancelAsync(
                    userId,
                    bookingId
                );

                return Ok(new
                {
                    message =
                        "Booking cancelled successfully."
                });
            });
        }


        // ==========================================
        // COMMON JWT AND ERROR HANDLING
        // ==========================================

        private async Task<IActionResult> ExecuteAsync(
            Func<int, Task<IActionResult>> operation)
        {
            // JWT se authenticated user ki ID lena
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
                        "Booking information changed. Refresh and try again."
                });
            }
            // SQL Server deadlock ya lock timeout
            catch (SqlException ex)
                when (ex.Number == 1205 ||
                      ex.Number == 1222)
            {
                return Conflict(new
                {
                    message =
                        "Another operation changed this ride. Please retry."
                });
            }
            // Kabhi SQL error DbUpdateException ke andar hota hai
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sql &&
                      (sql.Number == 1205 ||
                       sql.Number == 1222 ||
                       sql.Number == 2601 ||
                       sql.Number == 2627))
            {
                return Conflict(new
                {
                    message =
                        "A competing or duplicate booking operation occurred."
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