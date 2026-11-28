using System.Text.Json;
using fyp_Humrah.Services.SavedPlaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace fyp_Humrah.Controllers;

[ApiController]
[Route("api/profile")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class SavedPlacesController(ISavedPlacesService service, IConfiguration configuration) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirst("sub")!.Value);
    private bool Enabled => configuration.GetValue<bool>("SavedPlaces:Enabled");
    private int Limit(string kind) => Math.Clamp(configuration.GetValue<int>("SavedPlaces:" + kind, 50), 1, 500);
    private IActionResult Disabled() => StatusCode(503, new { Message = "Saved places are not enabled." });
    private static object RouteView(SavedRoute row) => new
    {
        row.SavedRouteId, row.RouteName, row.Origin, row.Destination,
        row.OriginLatitude, row.OriginLongitude, row.DestinationLatitude, row.DestinationLongitude,
        Stopovers = JsonSerializer.Deserialize<List<SavedPoint>>(row.StopoversJson),
        row.CreatedAt, row.UpdatedAt
    };

    [HttpGet("saved-locations")]
    public async Task<IActionResult> Locations() => !Enabled ? Disabled() : Ok(await service.Locations(UserId));
    [HttpGet("saved-locations/{id:int}")]
    public async Task<IActionResult> Location(int id)
    {
        if (!Enabled) return Disabled();
        var row = (await service.Locations(UserId)).SingleOrDefault(x => x.SavedLocationId == id);
        return row == null ? NotFound() : Ok(row);
    }
    [HttpPost("saved-locations")]
    public Task<IActionResult> CreateLocation(SavedLocationInput input) => SaveLocation(null, input);
    [HttpPut("saved-locations/{id:int}")]
    public Task<IActionResult> UpdateLocation(int id, SavedLocationInput input) => SaveLocation(id, input);
    private async Task<IActionResult> SaveLocation(int? id, SavedLocationInput input)
    {
        if (!Enabled) return Disabled();
        try
        {
            var row = await service.SaveLocation(UserId, id, input, Limit("MaximumLocations"));
            return row == null ? NotFound() : id.HasValue ? Ok(row) : CreatedAtAction(nameof(Location), new { id = row.SavedLocationId }, row);
        }
        catch (InvalidOperationException) { return Conflict(new { Message = "Saved location limit reached." }); }
    }
    [HttpDelete("saved-locations/{id:int}")]
    public async Task<IActionResult> DeleteLocation(int id) =>
        !Enabled ? Disabled() : await service.DeleteLocation(UserId, id) ? NoContent() : NotFound();

    [HttpGet("saved-routes")]
    public async Task<IActionResult> Routes() =>
        !Enabled ? Disabled() : Ok((await service.Routes(UserId)).Select(RouteView));
    [HttpGet("saved-routes/{id:int}")]
    public async Task<IActionResult> RouteById(int id)
    {
        if (!Enabled) return Disabled();
        var row = (await service.Routes(UserId)).SingleOrDefault(x => x.SavedRouteId == id);
        return row == null ? NotFound() : Ok(RouteView(row));
    }
    [HttpPost("saved-routes")]
    public Task<IActionResult> CreateRoute(SavedRouteInput input) => SaveRoute(null, input);
    [HttpPut("saved-routes/{id:int}")]
    public Task<IActionResult> UpdateRoute(int id, SavedRouteInput input) => SaveRoute(id, input);
    private async Task<IActionResult> SaveRoute(int? id, SavedRouteInput input)
    {
        if (!Enabled) return Disabled();
        try
        {
            var row = await service.SaveRoute(UserId, id, input, Limit("MaximumRoutes"));
            return row == null ? NotFound() : id.HasValue ? Ok(RouteView(row)) : CreatedAtAction(nameof(RouteById), new { id = row.SavedRouteId }, RouteView(row));
        }
        catch (ArgumentException) { return BadRequest(new { Message = "Invalid route stopovers." }); }
        catch (InvalidOperationException) { return Conflict(new { Message = "Saved route limit reached." }); }
    }
    [HttpDelete("saved-routes/{id:int}")]
    public async Task<IActionResult> DeleteRoute(int id) =>
        !Enabled ? Disabled() : await service.DeleteRoute(UserId, id) ? NoContent() : NotFound();
}
