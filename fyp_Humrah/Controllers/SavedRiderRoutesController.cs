using System.ComponentModel.DataAnnotations;
using fyp_Humrah.Data;
using fyp_Humrah.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Controllers;

[ApiController]
[Authorize]
[Route("api/rider/saved-routes")]
public sealed class SavedRiderRoutesController(customDbContext db) : ControllerBase
{
    private const string SavedStatus = "SavedRoute";

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken token)
    {
        if (!TryUserId(out var userId)) return Unauthorized();

        return Ok(await OwnedRoutes(userId).AsNoTracking()
            .OrderByDescending(route => route.TripPlanId)
            .Select(route => new SavedRouteResponse(
                route.TripPlanId, route.SavedRouteName,
                new SavedRoutePlace(route.Origin, route.OriginLatitude, route.OriginLongitude),
                new SavedRoutePlace(route.Destination, route.DestinationLatitude, route.DestinationLongitude)))
            .ToListAsync(token));
    }

    [HttpPost]
    public async Task<IActionResult> Create(SaveRouteRequest request, CancellationToken token)
    {
        if (!TryUserId(out var userId)) return Unauthorized();
        if (!HasSeparatePoints(request)) return BadRequest(new { message = "Select different locations." });

        var route = new RiderTripPlan
        {
            UserId = userId, PlanStatus = SavedStatus, CreatedAt = DateTime.UtcNow
        };
        Apply(route, request);
        db.RiderTripPlans.Add(route);
        await db.SaveChangesAsync(token);
        return Created($"/api/rider/saved-routes/{route.TripPlanId}", new { id = route.TripPlanId });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, SaveRouteRequest request, CancellationToken token)
    {
        if (!TryUserId(out var userId)) return Unauthorized();
        if (!HasSeparatePoints(request)) return BadRequest(new { message = "Select different locations." });

        var route = await OwnedRoutes(userId).SingleOrDefaultAsync(item => item.TripPlanId == id, token);
        if (route == null) return NotFound();

        Apply(route, request);
        await db.SaveChangesAsync(token);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken token)
    {
        if (!TryUserId(out var userId)) return Unauthorized();

        var route = await OwnedRoutes(userId).SingleOrDefaultAsync(item => item.TripPlanId == id, token);
        if (route == null) return NotFound();

        db.RiderTripPlans.Remove(route);
        await db.SaveChangesAsync(token);
        return NoContent();
    }

    // Sirf logged-in Rider ke saved templates load karo.
    private IQueryable<RiderTripPlan> OwnedRoutes(int userId) =>
        db.RiderTripPlans.Where(route => route.UserId == userId && route.PlanStatus == SavedStatus);

    private bool TryUserId(out int userId) =>
        int.TryParse(User.FindFirst("sub")?.Value, out userId) && userId > 0;

    private static bool HasSeparatePoints(SaveRouteRequest request) =>
        Math.Round(request.Pickup.Latitude!.Value, 6) != Math.Round(request.Destination.Latitude!.Value, 6) ||
        Math.Round(request.Pickup.Longitude!.Value, 6) != Math.Round(request.Destination.Longitude!.Value, 6);

    private static void Apply(RiderTripPlan route, SaveRouteRequest request)
    {
        route.SavedRouteName = request.Name?.Trim();
        route.Origin = request.Pickup.Address!.Trim();
        route.OriginLatitude = request.Pickup.Latitude;
        route.OriginLongitude = request.Pickup.Longitude;
        route.Destination = request.Destination.Address!.Trim();
        route.DestinationLatitude = request.Destination.Latitude;
        route.DestinationLongitude = request.Destination.Longitude;
    }

    public sealed record SaveRouteRequest(
        [StringLength(60)] string? Name,
        [Required] SavedRoutePlace Pickup,
        [Required] SavedRoutePlace Destination);

    public sealed record SavedRoutePlace(
        [Required, StringLength(200)] string? Address,
        [Required, Range(-90, 90)] decimal? Latitude,
        [Required, Range(-180, 180)] decimal? Longitude);

    private sealed record SavedRouteResponse(int Id, string? Name, SavedRoutePlace Pickup, SavedRoutePlace Destination);
}
