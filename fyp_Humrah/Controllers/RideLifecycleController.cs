using fyp_Humrah.Services.RideManagement.RideLifecycle;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace fyp_Humrah.Controllers;

[ApiController]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[Route("api/driver/rides/{rideId:int}")]
public sealed class RideLifecycleController(IRideLifecycleService lifecycle) : ControllerBase
{
    [HttpPost("start")]
    public Task<IActionResult> Start(int rideId, CancellationToken cancellationToken) =>
        Apply(rideId, null, RideLifecycleAction.Start, cancellationToken);

    [HttpPost("bookings/{bookingId:int}/arrive")]
    public Task<IActionResult> Arrive(int rideId, int bookingId, CancellationToken cancellationToken) =>
        Apply(rideId, bookingId, RideLifecycleAction.Arrive, cancellationToken);

    [HttpPost("bookings/{bookingId:int}/board")]
    public Task<IActionResult> Board(int rideId, int bookingId, CancellationToken cancellationToken) =>
        Apply(rideId, bookingId, RideLifecycleAction.Board, cancellationToken);

    [HttpPost("bookings/{bookingId:int}/dropoff")]
    public Task<IActionResult> Dropoff(int rideId, int bookingId, CancellationToken cancellationToken) =>
        Apply(rideId, bookingId, RideLifecycleAction.Dropoff, cancellationToken);

    [HttpPost("complete")]
    public Task<IActionResult> Complete(int rideId, CancellationToken cancellationToken) =>
        Apply(rideId, null, RideLifecycleAction.Complete, cancellationToken);

    private async Task<IActionResult> Apply(int rideId, int? bookingId, RideLifecycleAction action,
        CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirst("sub")?.Value, out var driverId) || driverId <= 0)
            return Unauthorized();

        var result = await lifecycle.ApplyAsync(rideId, bookingId, driverId, action, cancellationToken);
        return StatusCode(result.Status, result.Transition is not null ? result.Transition : new { code = result.Error });
    }
}
