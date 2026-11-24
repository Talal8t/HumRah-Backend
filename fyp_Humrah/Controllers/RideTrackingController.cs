using fyp_Humrah.Services.Common.RideTracking;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace fyp_Humrah.Controllers;

[ApiController]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class RideTrackingController(IRideTrackingService tracking, EtaService eta) : ControllerBase
{
    [HttpPost("api/rides/{rideId:int}/location")]
    public async Task<IActionResult> Update(int rideId, DriverLocationInput input, CancellationToken token)
    {
        if (!GetUser(out var userId))
            return Unauthorized();
        return Respond(await tracking.UpdateAsync(rideId, userId, input, token));
    }

    [HttpGet("api/rides/{rideId:int}/tracking")]
    public Task<IActionResult> Ride(int rideId, CancellationToken token) => Read(rideId, false, token);

    [HttpGet("api/bookings/{bookingId:int}/tracking")]
    public Task<IActionResult> Booking(int bookingId, CancellationToken token) => Read(bookingId, true, token);

    [HttpGet("api/bookings/{bookingId:int}/eta")]
    public async Task<IActionResult> Eta(int bookingId, CancellationToken token)
    {
        if (!GetUser(out var userId))
            return Unauthorized();
        return Respond(await eta.GetAsync(bookingId, userId, token));
    }

    private async Task<IActionResult> Read(int id, bool bookingScoped, CancellationToken token)
    {
        if (!GetUser(out var userId))
            return Unauthorized();
        return Respond(await tracking.ReadAsync(id, bookingScoped, userId, token));
    }

    private IActionResult Respond<T>(TrackingResult<T> result) where T : class =>
        StatusCode(result.Status, result.Value is not null ? result.Value : new { code = result.Error });

    private bool GetUser(out int userId) => int.TryParse(User.FindFirst("sub")?.Value, out userId) && userId > 0;
}
