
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

    // =========================================================
    // REGISTER VEHICLE
    // =========================================================

    // Driver additional vehicle register kar sakta hai.
    // New vehicle registration existing driver verification
    // status par depend nahi karti.

    [HttpPost]
    public Task<IActionResult> Register(
        [FromBody] RegisterVehicleDto input)
    {
        // Managed method logged-in user ki ID retrieve karega
        // aur exceptions ko handle karega.

        return Managed(async id =>
        {
            // Service ko user ID aur vehicle ki information pass karte hain.
            var result = await _vehicleService.RegisterAsync(id, input);

            // Successful registration par HTTP 200 OK
            // ke sath registered vehicle ka data return hoga.
            return Ok(result);
        });
    }


    // =========================================================
    // CHANGE VEHICLE STATE
    // =========================================================

    // Regex ensure karta hai ke URL mein sirf ye 4 operations
    // accept hon: deactivate, reactivate, remove, reverify.

    [HttpPost("{vehicleId:int}/{operation:regex(^(deactivate|reactivate|remove|reverify)$)}")]
    public Task<IActionResult> ChangeState(
        int vehicleId,
        string operation,
        [FromBody] VehicleStateDto input)
    {
        return Managed(async id =>
        {
            // Service ko logged-in user ID, vehicle ID,
            // requested operation aur RowVersion pass karte hain.

            var result = await _vehicleService.ChangeStateAsync(
                id,
                vehicleId,
                operation,
                input.RowVersion
            );

            // Updated vehicle ka data frontend ko return karte hain.
            return Ok(result);
        });
    }


    // =========================================================
    // GET VEHICLE DOCUMENTS
    // =========================================================

    [HttpGet("{vehicleId:int}/documents")]
    public Task<IActionResult> Documents(int vehicleId)
    {
        return Managed(async id =>
        {
            // Logged-in user ki specific vehicle ke
            // uploaded documents service se retrieve karte hain.

            var documents = await _vehicleService
                .GetVehicleDocumentsAsync(id, vehicleId);

            // Documents ki list HTTP 200 OK ke sath return karte hain.
            return Ok(documents);
        });
    }


    // =========================================================
    // UPLOAD VEHICLE DOCUMENT
    // =========================================================

    [HttpPost("{vehicleId:int}/documents")]

    // Puri HTTP request ki maximum size 6 MB set karte hain.
    [RequestSizeLimit(6 * 1024 * 1024)]
    public Task<IActionResult> UploadDocument(
        int vehicleId,
        [FromForm] VehicleDocumentUploadDto input,
        CancellationToken ct)
    {
        return Managed(async id =>
        {
            // FromForm is liye use kiya hai kyun ke frontend
            // image file ke sath additional form data bhi send karega.

            // Service image ko storage mein save karegi,
            // document record create karegi aur verification check karegi.

            var documentId = await _vehicleService.UploadDocumentAsync(
                id,
                vehicleId,
                input,
                ct
            );

            // Successfully uploaded document ki ID return karte hain.
            return Ok(new
            {
                documentId = documentId
            });
        });
    }


    // =========================================================
    // COMMON AUTHENTICATION AND EXCEPTION HANDLER
    // =========================================================

    private async Task<IActionResult> Managed(
        Func<int, Task<IActionResult>> action)
    {
        // Step 1: Logged-in user ke claims se "sub" claim retrieve karte hain.
        // HumRah mein "sub" logged-in user ki ID represent karta hai.

        // TryParse check karta hai ke retrieved value valid integer hai.
        // Agar ID invalid, missing, zero ya negative hai
        // to HTTP 401 Unauthorized return hoga.

        if (!int.TryParse(User.FindFirst("sub")?.Value, out int id) ||
            id <= 0)
        {
            return Unauthorized();
        }


        try
        {
            // Step 2: Received function ko logged-in user ki ID
            // pass karke execute karte hain.

            // Ye function Register, ChangeState, Documents
            // ya UploadDocument ka operation ho sakta hai.

            return await action(id);
        }


        // =====================================================
        // HANDLE BUSINESS LOGIC EXCEPTIONS
        // =====================================================

        catch (
            fyp_Humrah.Services.RideManagement.DriverRide
                .RideOperationException ex)
        {
            // Agar service business rules ki wajah se exception throw kare
            // to exception ka status code aur message frontend ko return hoga.

            // Example:
            // 400 - Invalid vehicle details
            // 404 - Vehicle not found
            // 409 - Registration already exists
            // 503 - Vehicle management disabled

            return StatusCode(ex.StatusCode, new
            {
                message = ex.Message
            });
        }


        // =====================================================
        // HANDLE CONCURRENT UPDATE CONFLICT
        // =====================================================

        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException)
        {
            // Agar kisi doosri request ne same vehicle ka data
            // update kar diya hai to concurrency exception aa sakti hai.

            // Frontend ko HTTP 409 Conflict return karte hain
            // taake user latest vehicle data refresh kar sake.

            return Conflict(new
            {
                message = "Vehicle changed. Refresh first."
            });
        }


        // =====================================================
        // HANDLE DUPLICATE DATABASE RECORD
        // =====================================================

        catch (Microsoft.EntityFrameworkCore.DbUpdateException ex)
            when (
                fyp_Humrah.Services.Common.Messaging
                    .MessageIdempotencyPolicy.SqlErrorNumber(ex)
                    is 2601 or 2627)
        {
            // SQL Server ke error codes 2601 aur 2627
            // duplicate unique index ya unique constraint
            // violation ko represent karte hain.

            // Agar duplicate registration ya document ki wajah se
            // database constraint violate ho to HTTP 409 return hoga.

            return Conflict(new
            {
                message = "Vehicle registration or document already exists."
            });
        }
    }
}

