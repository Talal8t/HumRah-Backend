
using fyp_Humrah.Data;
using fyp_Humrah.DTOs.Vehicle;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Services.VehicleManagement;

public partial class DriverVehicleService : IDriverVehicleService
{
    // Hamara existing EF Core DbContext
    private readonly customDbContext _db;

    private readonly fyp_Humrah.Services.FileStorage.IPrivateFileStorageService? _storage;
    public DriverVehicleService(customDbContext db, fyp_Humrah.Services.FileStorage.IPrivateFileStorageService? storage=null)
    {
        _db = db;
        _storage = storage;
    }

    // ==========================================
    // 1. GET ALL MY VEHICLES
    // ==========================================

    public async Task<List<VehicleDto>> GetMyVehiclesAsync(
        int userId)
    {
        if(_db.VehicleManagementEnabled) return await GetManagedVehiclesAsync(userId);
        // Sirf logged-in user ki vehicles return karo
        return await _db.Vehicles
            .AsNoTracking()
            .Where(v => v.UserId == userId)
            .OrderBy(v => v.VehicleId)
            .Select(v => new VehicleDto
            {
                VehicleId = v.VehicleId,
                Make = v.Make,
                Model = v.Model,
                ModelYear = v.ModelYear,
                Color = v.Color,
                RegistrationNumber = v.RegistrationNumber,
                RegistrationAuthority = v.RegistrationAuthority,
                PassengerCapacity = v.PassengerCapacity,
                IsVerified = v.IsVerified == true
            })
            .ToListAsync();
    }

    // ==========================================
    // 2. GET SPECIFIC VEHICLE
    // ==========================================

    public async Task<VehicleDto?> GetVehicleByIdAsync(
        int userId,
        int vehicleId)
    {
        if(_db.VehicleManagementEnabled) return (await GetManagedVehiclesAsync(userId,true)).SingleOrDefault(v=>v.VehicleId==vehicleId);
        // UserId aur VehicleId dono match honi chahiye
        return await _db.Vehicles
            .AsNoTracking()
            .Where(v =>
                v.VehicleId == vehicleId &&
                v.UserId == userId)
            .Select(v => new VehicleDto
            {
                VehicleId = v.VehicleId,
                Make = v.Make,
                Model = v.Model,
                ModelYear = v.ModelYear,
                Color = v.Color,
                RegistrationNumber = v.RegistrationNumber,
                RegistrationAuthority = v.RegistrationAuthority,
                PassengerCapacity = v.PassengerCapacity,
                IsVerified = v.IsVerified == true
            })
            .FirstOrDefaultAsync();
    }

    // ==========================================
    // 3. UPDATE VEHICLE
    // ==========================================

    public async Task<VehicleUpdateResult> UpdateVehicleAsync(
        int userId,
        int vehicleId,
        UpdateVehicleDto request)
    {
        if(_db.VehicleManagementEnabled) return await EditManagedVehicleAsync(userId,vehicleId,request);
        await using var legacyTransaction=await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireResourcesAsync(_db,
            [(fyp_Humrah.Infrastructure.HumrahWriteCoordinator.ResourceKind.User, userId)]);
        // Step 1: Vehicle find karo
        // Sirf current user ki vehicle edit ho sakti hai
        var vehicle = await _db.Vehicles
            .FirstOrDefaultAsync(v =>
                v.VehicleId == vehicleId &&
                v.UserId == userId);

        if (vehicle == null)
            return VehicleUpdateResult.NotFound;

        // Step 2: Vehicle kisi ride mein use hui hai?
        bool hasRideHistory = await _db.RideShares
            .AsNoTracking()
            .AnyAsync(r =>
                r.VehicleId == vehicleId);

        // Filhal kisi bhi associated ride par edit block
        if (hasRideHistory)
            return VehicleUpdateResult.InUse;

        // Step 3: Vehicle details validate karo
        if (string.IsNullOrWhiteSpace(request.Make) ||
            string.IsNullOrWhiteSpace(request.Model) ||
            string.IsNullOrWhiteSpace(request.Color) ||
            !request.ModelYear.HasValue ||
            !request.PassengerCapacity.HasValue ||
            request.ModelYear.Value < 1980 ||
            request.ModelYear.Value > DateTime.UtcNow.Year + 1 ||
            request.PassengerCapacity.Value < 1 ||
            request.PassengerCapacity.Value > 20)
        {
            return VehicleUpdateResult.InvalidDetails;
        }

        // Step 4: Vehicle information update karo
        vehicle.Make = request.Make.Trim();
        vehicle.Model = request.Model.Trim();
        vehicle.ModelYear = request.ModelYear.Value;
        vehicle.Color = request.Color.Trim();
        vehicle.PassengerCapacity = request.PassengerCapacity.Value;

        // Registration aur verification fields unchanged
        // vehicle.IsVerified ko modify nahi karna

        // Step 5: EF Core se database update karo
        await _db.SaveChangesAsync();

        await legacyTransaction.CommitAsync();
        return VehicleUpdateResult.Updated;
    }
}
