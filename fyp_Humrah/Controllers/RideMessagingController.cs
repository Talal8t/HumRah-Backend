using fyp_Humrah.DTOs.Messaging;
using fyp_Humrah.Services.Common.Messaging;
using fyp_Humrah.Services.RideManagement.DriverRide;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Controllers
{
    [ApiController]
    [Route("api/messages")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class RideMessagingController : ControllerBase
    {
        private readonly IRideMessagingService _messaging;

        public RideMessagingController(IRideMessagingService messaging)
        {
            _messaging = messaging;
        }

        // Inbox: current user ki authorized booking conversations.
        [HttpGet("conversations")]
        public Task<IActionResult> GetConversations(
            [FromQuery] int? beforeBookingId = null,
            [FromQuery] int take = 20)
        {
            return ExecuteAsync(async userId => Ok(
                await _messaging.GetConversationsAsync(userId,
                    beforeBookingId, take)));
        }

        // History: latest page, older messages ya newly arrived messages.
        [HttpGet("rides/{rideId:int}/bookings/{bookingId:int}")]
        public Task<IActionResult> GetMessages(int rideId, int bookingId,
            [FromQuery] int? beforeId = null,
            [FromQuery] int? afterId = null, [FromQuery] int take = 30)
        {
            return ExecuteAsync(async userId => Ok(
                await _messaging.GetMessagesAsync(userId, rideId,
                    bookingId, beforeId, afterId, take)));
        }

        // Send: client text aur cutover ke baad UUID bhejega; identity JWT se aayegi.
        [HttpPost("rides/{rideId:int}/bookings/{bookingId:int}")]
        public Task<IActionResult> Send(int rideId, int bookingId,
            [FromBody] SendRideMessageDto input)
        {
            return ExecuteAsync(async userId => Ok(
                await _messaging.SendAsync(userId, rideId, bookingId, input)));
        }

        // Read receipt: sirf received messages ko read mark karna.
        [HttpPatch("rides/{rideId:int}/bookings/{bookingId:int}/read")]
        public Task<IActionResult> MarkRead(int rideId, int bookingId,
            [FromBody] MarkMessagesReadDto input)
        {
            return ExecuteAsync(async userId =>
            {
                await _messaging.MarkReadAsync(userId, rideId,
                    bookingId, input);
                return NoContent();
            });
        }

        private async Task<IActionResult> ExecuteAsync(
            Func<int, Task<IActionResult>> operation)
        {
            // Authentication: existing JWT sub permanent user ID hai.
            // Authorization actual booking check service mein karti hai.
            if (!int.TryParse(User.FindFirst("sub")?.Value,
                out int userId) || userId <= 0)
                return Unauthorized();

            // Private chat responses browser/proxy cache mein save na hon.
            Response.Headers["Cache-Control"] = "no-store";
            try
            {
                return await operation(userId);
            }
            catch (RideOperationException ex)
            {
                return StatusCode(ex.StatusCode,
                    new { message = ex.Message });
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new { message = "Conversation changed." });
            }
            catch (Exception ex) when (MessageIdempotencyPolicy.SqlErrorNumber(ex) is 1205 or 1222)
            {
                // Wrapped deadlock ko HTTP 500 nahi banana; global automatic retry nahi karni.
                string code=MessageIdempotencyPolicy.SqlErrorNumber(ex)==1205 ? "sql_deadlock" : "sql_lock_timeout";
                return Conflict(new { message = "Ride operation in progress. Retry the same message UUID.", code });
            }
            catch (DbUpdateException ex) when (MessageIdempotencyPolicy.SqlErrorNumber(ex) is 2601 or 2627)
            {
                return Conflict(new { message = "Competing message operation.", code = "constraint_conflict" });
            }
            // Unexpected SQL details client ko expose nahi karne.
            // Existing global exception handler baqi errors handle karega.
        }
    }
}
