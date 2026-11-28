using fyp_Humrah.Services.Common.Notifications;
using fyp_Humrah.Services.RideManagement.DriverRide;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Controllers
{
    [ApiController]
    [Route("api/notifications")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class NotificationController : ControllerBase
    {
        private readonly INotificationService _notifications;
        public NotificationController(INotificationService notifications)
        {
            _notifications = notifications;
        }

        [HttpGet]
        public Task<IActionResult> Get([FromQuery] int? beforeId = null,
            [FromQuery] int take = 30)
        {
            return ExecuteAsync(async userId => Ok(
                await _notifications.GetAsync(userId, beforeId, take)));
        }

        [HttpGet("unread-count")]
        public Task<IActionResult> GetUnreadCount()
        {
            return ExecuteAsync(async userId => Ok(new
            {
                unreadCount = await _notifications.GetUnreadCountAsync(userId)
            }));
        }

        [HttpGet("{id:int}")]
        public Task<IActionResult> GetById(int id)
        {
            return ExecuteAsync(async userId => Ok(
                await _notifications.GetByIdAsync(userId, id)));
        }

        [HttpPatch("{id:int}/acknowledge")]
        public Task<IActionResult> Acknowledge(int id)
        {
            return ExecuteAsync(async userId =>
            {
                // ACK: mobile ne item receive aur store kar liya.
                await _notifications.AcknowledgeAsync(userId, id);
                return NoContent();
            });
        }

        [HttpPatch("{id:int}/read")]
        public Task<IActionResult> MarkRead(int id)
        {
            return ExecuteAsync(async userId =>
            {
                await _notifications.MarkReadAsync(userId, id);
                return NoContent();
            });
        }

        [HttpPatch("read-all")]
        public Task<IActionResult> MarkAllRead()
        {
            return ExecuteAsync(async userId =>
            {
                await _notifications.MarkAllReadAsync(userId);
                return NoContent();
            });
        }

        // Common authentication aur existing business errors ka mapping.
        private async Task<IActionResult> ExecuteAsync(
            Func<int, Task<IActionResult>> action)
        {
            if (!int.TryParse(User.FindFirst("sub")?.Value,
                out int userId) || userId <= 0) return Unauthorized();
            try { return await action(userId); }
            catch (RideOperationException ex)
            {
                return StatusCode(ex.StatusCode, new { message = ex.Message });
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new { message = "Notification changed." });
            }
            catch (SqlException ex) when (ex.Number == 1205 || ex.Number == 1222)
            {
                return Conflict(new { message = "Try the operation again." });
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sql &&
                (sql.Number == 1205 || sql.Number == 1222))
            {
                return Conflict(new { message = "Try the operation again." });
            }
        }
    }
}
