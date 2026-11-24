using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using fyp_Humrah.Services.Verification.DriverVerification;

using fyp_Humrah.DTOs.Vehicle;
using fyp_Humrah.Services.VehicleManagement;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace fyp_Humrah.Controllers;

[ApiController]
[Route("api/driver/vehicles")]
[Authorize(AuthenticationSchemes =
    JwtBearerDefaults.AuthenticationScheme)]
public class DriverVehiclesController : ControllerBase
{
    private readonly IDriverVehicleService _vehicleService;

    public DriverVehiclesController(
        IDriverVehicleService vehicleService)
    {
        _vehicleService = vehicleService;
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(25_000_000)]
    public async Task<IActionResult> AddVehicle(
        [FromForm] AddVehicleDto request,
        [FromServices] IDriverVerificationService verification,
        CancellationToken token)
    {
        if (!int.TryParse(User.FindFirst("sub")?.Value, out var userId) || userId <= 0)
            return Unauthorized();

        try
        {
            var vehicleId = await verification.AddVehicleAsync(userId, request, token);
            return CreatedAtAction(nameof(GetVehicleById), new { vehicleId }, new { vehicleId });
        }
        catch (ArgumentException error)
        {
            return BadRequest(new { message = error.Message });
        }
        catch (InvalidOperationException error)
        {
            return Conflict(new { message = error.Message });
        }
        catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Conflict(new { message = "Vehicle registration already exists." });
        }
    }

    // ==========================================
    // GET ALL VEHICLES
    // ==========================================

    [HttpGet]
    public async Task<IActionResult> GetMyVehicles()
    {
        // JWT token se logged-in user ki ID lo
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        // Vehicle service se data retrieve karo
        var vehicles = await _vehicleService
            .GetMyVehiclesAsync(userId);

        return Ok(vehicles);
    }

    // ==========================================
    // GET VEHICLE BY ID
    // ==========================================

    [HttpGet("{vehicleId:int}")]
    public async Task<IActionResult> GetVehicleById(int vehicleId)
    {
        // JWT se UserId lo
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        if (vehicleId <= 0)
            return BadRequest(new
            {
                Message = "Invalid vehicle ID."
            });

        // Specific vehicle retrieve karo
        var vehicle = await _vehicleService
            .GetVehicleByIdAsync(userId, vehicleId);

        if (vehicle == null)
            return NotFound(new
            {
                Message = "Vehicle not found."
            });

        return Ok(vehicle);
    }

    // ==========================================
    // UPDATE VEHICLE
    // ==========================================

    [HttpPut("{vehicleId:int}")]
    public async Task<IActionResult> UpdateVehicle(
        int vehicleId,
        [FromBody] UpdateVehicleDto request)
    {
        // JWT se logged-in user identify karo
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        if (vehicleId <= 0)
            return BadRequest(new
            {
                Message = "Invalid vehicle ID."
            });

        // Service method execute karo
        var result = await _vehicleService
            .UpdateVehicleAsync(
                userId,
                vehicleId,
                request);

        return result switch
        {
            VehicleUpdateResult.Updated =>
                NoContent(),

            VehicleUpdateResult.NotFound =>
                NotFound(new
                {
                    Message = "Vehicle not found."
                }),

            VehicleUpdateResult.InUse =>
                Conflict(new
                {
                    Message = "Vehicle is linked to ride history and cannot be edited."
                }),

            VehicleUpdateResult.InvalidDetails =>
                BadRequest(new
                {
                    Message = "Invalid vehicle details."
                }),

            _ => StatusCode(500)
        };
    }
}
