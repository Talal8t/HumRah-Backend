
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

    // Additional registration existing verification status par depend nahi karti.
    [HttpPost]
    public Task<IActionResult> Register([FromBody] RegisterVehicleDto input)=>Managed(async id=>Ok(await _vehicleService.RegisterAsync(id,input)));
    [HttpPost("{vehicleId:int}/{operation:regex(^(deactivate|reactivate|remove|reverify)$)}")]
    public Task<IActionResult> ChangeState(int vehicleId,string operation,[FromBody] VehicleStateDto input)=>
        Managed(async id=>Ok(await _vehicleService.ChangeStateAsync(id,vehicleId,operation,input.RowVersion)));
    [HttpGet("{vehicleId:int}/documents")]
    public Task<IActionResult> Documents(int vehicleId)=>Managed(async id=>Ok(await _vehicleService.GetVehicleDocumentsAsync(id,vehicleId)));
    [HttpPost("{vehicleId:int}/documents")]
    [RequestSizeLimit(6*1024*1024)]
    public Task<IActionResult> UploadDocument(int vehicleId,[FromForm] VehicleDocumentUploadDto input,CancellationToken ct)=>
        Managed(async id=>Ok(new{documentId=await _vehicleService.UploadDocumentAsync(id,vehicleId,input,ct)}));
    private async Task<IActionResult> Managed(Func<int,Task<IActionResult>> action)
    {
        if(!int.TryParse(User.FindFirst("sub")?.Value,out int id)||id<=0)return Unauthorized();
        try{return await action(id);}
        catch(fyp_Humrah.Services.RideManagement.DriverRide.RideOperationException ex){return StatusCode(ex.StatusCode,new{message=ex.Message});}
        catch(Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException){return Conflict(new{message="Vehicle changed. Refresh first."});}
        catch(Microsoft.EntityFrameworkCore.DbUpdateException ex) when(fyp_Humrah.Services.Common.Messaging.MessageIdempotencyPolicy.SqlErrorNumber(ex) is 2601 or 2627)
        {return Conflict(new{message="Vehicle registration or document already exists."});}
    }
}

