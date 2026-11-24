using fyp_Humrah.Services.CostSharing.CostFinalization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace fyp_Humrah.Controllers;

[ApiController]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class FareSettlementController(ICostFinalizationService settlement) : ControllerBase
{
    [HttpGet("api/bookings/{id:int}/settlement")]
    public Task<IActionResult> Booking(int id, CancellationToken token) => Handle(id, true, false, token);

    [HttpPost("api/bookings/{id:int}/settlement")]
    public Task<IActionResult> FinalizeBooking(int id, CancellationToken token) => Handle(id, true, true, token);

    [HttpGet("api/driver/rides/{id:int}/settlement")]
    public Task<IActionResult> Ride(int id, CancellationToken token) => Handle(id, false, false, token);

    [HttpPost("api/driver/rides/{id:int}/settlement")]
    public Task<IActionResult> FinalizeRide(int id, CancellationToken token) => Handle(id, false, true, token);

    private async Task<IActionResult> Handle(int id, bool bookingScoped, bool finalize, CancellationToken token)
    {
        if (!int.TryParse(User.FindFirst("sub")?.Value, out var userId) || userId <= 0)
            return Unauthorized();

        var result = finalize
            ? await settlement.FinalizeAsync(id, userId, bookingScoped, token)
            : await settlement.GetAsync(id, userId, bookingScoped, token);
        return StatusCode(result.Status, result.Settlement is not null ? result.Settlement : new { code = result.Error });
    }
}
