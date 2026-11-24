using fyp_Humrah.Services.Booking.BookingManagement;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace fyp_Humrah.Controllers;

[ApiController]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[Route("api/rides/{rideId:int}/bookings/{bookingId:int}/cancel")]
public sealed class BookingCancellationController(IBookingService bookings) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Cancel(int rideId, int bookingId, CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirst("sub")?.Value, out var userId) || userId <= 0)
            return Unauthorized();

        var result = await bookings.CancelAsync(rideId, bookingId, userId, cancellationToken);
        return StatusCode(result.Status, result.Booking is not null ? result.Booking : new { code = result.Error });
    }
}
