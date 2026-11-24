using fyp_Humrah.Services.Booking.BookingManagement;
using fyp_Humrah.DTOs.Rides;
using fyp_Humrah.Services.Booking.RideRequest;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace fyp_Humrah.Controllers;

[ApiController]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[Route("api/rides/{rideId:int}/requests")]
public sealed class RideRequestsController(IRideRequestService requests) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Submit(int rideId, JoinRideRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();
        return ToResponse(await requests.SubmitAsync(rideId, userId, request, cancellationToken));
    }

    [HttpGet]
    public async Task<IActionResult> List(int rideId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();
        var pending = await requests.ListPendingAsync(rideId, userId, cancellationToken);
        return pending is null ? NotFound() : Ok(pending);
    }

    [HttpGet("{requestId:int}/mine")]
    public async Task<IActionResult> GetMine(int rideId, int requestId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();
        var request = await requests.GetMineAsync(rideId, requestId, userId, cancellationToken);
        return request is null ? NotFound() : Ok(request);
    }

    [HttpPost("{requestId:int}/accept")]
    public async Task<IActionResult> Accept(int rideId, int requestId,
        [FromServices] IBookingService bookings, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var driverId))
            return Unauthorized();

        var result = await bookings.AcceptAsync(rideId, requestId, driverId, cancellationToken);
        return StatusCode(result.Status, result.Booking is not null ? result.Booking : new { code = result.Error });
    }

    [HttpPost("{requestId:int}/withdraw")]
    public Task<IActionResult> Withdraw(int rideId, int requestId, CancellationToken cancellationToken) =>
        Close(rideId, requestId, true, cancellationToken);

    [HttpPost("{requestId:int}/reject")]
    public Task<IActionResult> Reject(int rideId, int requestId, CancellationToken cancellationToken) =>
        Close(rideId, requestId, false, cancellationToken);

    private async Task<IActionResult> Close(int rideId, int requestId, bool withdraw, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();
        return ToResponse(await requests.CloseAsync(rideId, requestId, userId, withdraw, cancellationToken));
    }

    private IActionResult ToResponse(RideRequestResult result) =>
        StatusCode(result.Status, result.Request is not null ? result.Request : new { code = result.Error });

    private bool TryGetUserId(out int userId) =>
        int.TryParse(User.FindFirst("sub")?.Value, out userId) && userId > 0;
}
