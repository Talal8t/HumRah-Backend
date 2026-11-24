using fyp_Humrah.DTOs.Rides;
using fyp_Humrah.Services.RideManagement.DriverRide;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace fyp_Humrah.Controllers;

[ApiController]
[Route("api/driver/rides")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public sealed class DriverRidesController(IDriverRideService rides) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Publish(PublishRideRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await rides.PublishAsync(userId, request, cancellationToken);
        if (result.Ride is { } ride)
            return CreatedAtAction(nameof(Get), new { rideId = ride.RideId }, ride);

        return StatusCode(result.ErrorStatus, new { code = result.ErrorCode });
    }

    [HttpGet("{rideId:int}")]
    public async Task<IActionResult> Get(int rideId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var ride = await rides.GetAsync(userId, rideId, cancellationToken);
        return ride is null ? NotFound() : Ok(ride);
    }

    private bool TryGetUserId(out int userId) =>
        int.TryParse(User.FindFirst("sub")?.Value, out userId) && userId > 0;
}
