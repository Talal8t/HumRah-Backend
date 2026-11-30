
using fyp_Humrah.Data;
using fyp_Humrah.DTOs.DriverVerification;
using fyp_Humrah.Models;
using fyp_Humrah.Services.FileStorage;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Services.Verification.DriverVerification;

public class DriverVerificationService: IDriverVerificationService
{

    private readonly IPrivateFileStorageService _fileStorage;

    private readonly customDbContext _db;

    public DriverVerificationService(customDbContext db, IPrivateFileStorageService fileStorage)
    {
        _fileStorage = fileStorage;
        _db = db;
    }

    private Vehicle BuildVehicle(
        int userId,
        DriverVerificationRequestDto request)
    {
        var vehicle = new Vehicle
        {
            UserId = userId,
            VehicleType = request.VehicleType,
            Make = request.Make,
            Model = request.Model,
            ModelYear = checked((short)request.ModelYear),
            Color = request.Color,
            RegistrationNumber = request.RegistrationNumber,
            PassengerCapacity = request.PassengerCapacity,
            IsVerified = false,
            RegistrationAuthority = request.RegistrationAuthority?.Trim().ToUpperInvariant(),
        };

        return vehicle;
    }



    public async Task<bool> CanSubmitAsync(int userId)
    {
        var user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserId == userId);

        if (user == null || user.DriverVerified == true)
            return false;

        bool alreadySubmitted = await _db.DriverDocuments
            .AsNoTracking()
            .AnyAsync(d =>
                d.UserId == userId &&
                (d.VerificationStatus == "Pending" ||
                 d.VerificationStatus == "Approved"));

        return !alreadySubmitted;
    }


    private async Task<Dictionary<string, string>> SaveAllImagesAsync(DriverVerificationRequestDto request,CancellationToken cancellationToken)
    {
        var savedFiles = new Dictionary<string, string>();

        try
        {
            savedFiles["CNIC_FRONT"] =
                await _fileStorage.SaveImageAsync(
                    request.CnicFront, cancellationToken);

            savedFiles["CNIC_BACK"] =
                await _fileStorage.SaveImageAsync(
                    request.CnicBack, cancellationToken);

            savedFiles["IDENTITY_PHOTO"] =
                await _fileStorage.SaveImageAsync(
                    request.IdentityPhoto, cancellationToken);

            savedFiles["LICENSE"] =
                await _fileStorage.SaveImageAsync(
                    request.DrivingLicenseImage, cancellationToken);

            savedFiles["VEHICLE_REGISTRATION"] =
                await _fileStorage.SaveImageAsync(
                    request.VehicleRegistrationDocument, cancellationToken);

            savedFiles["VEHICLE_FRONT"] =
                await _fileStorage.SaveImageAsync(
                    request.VehicleFrontPhoto, cancellationToken);

            savedFiles["VEHICLE_REAR"] =
                await _fileStorage.SaveImageAsync(
                    request.VehicleRearPhoto, cancellationToken);

            savedFiles["VEHICLE_SIDE"] =
                await _fileStorage.SaveImageAsync(
                    request.VehicleSidePhoto, cancellationToken);

            return savedFiles;
        }
        catch
        {
            foreach (string fileName in savedFiles.Values)
            {
                await _fileStorage.DeleteAsync(fileName);
            }

            throw;
        }
    }


    public async Task<DriverVerificationStatusDto?> GetStatusAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(
                u => u.UserId == userId,
                cancellationToken);

        if (user == null)
            return null;

        bool verified = user.DriverVerified == true;

        bool canSubmit = await CanSubmitAsync(userId);

        return new DriverVerificationStatusDto
        {
            DriverVerified = verified,
            CanSubmit = canSubmit
        };
    }


    public async Task<int> SubmitDriverVerificationAsync(
        int userId,
        DriverVerificationRequestDto request,
        CancellationToken cancellationToken = default)
    {
        // 1. Basic validation
        ArgumentNullException.ThrowIfNull(request);

        if (userId <= 0)
            throw new ArgumentException("Invalid user.");


        if (request.PassengerCapacity is null ||
            request.PassengerCapacity.Value is < 1 or > 20)
        {
            throw new ArgumentException(
                "Passenger capacity must be between 1 and 20.");
        }

        if (request.ModelYear is null ||
            request.ModelYear.Value < 1980 ||
            request.ModelYear.Value > DateTime.UtcNow.Year + 1)
        {
            throw new ArgumentException(
                "Invalid vehicle model year.");
        }
;

        if (string.IsNullOrWhiteSpace(request.RegistrationAuthority) ||
            string.IsNullOrWhiteSpace(request.RegistrationNumber) ||
            string.IsNullOrWhiteSpace(request.CnicNumber) ||
            string.IsNullOrWhiteSpace(request.LicenseNumber))
            throw new ArgumentException("Required verification details are missing.");


        if (string.IsNullOrWhiteSpace(request.RegistrationNumber.Replace("-", "").Replace(" ", "")))
            throw new ArgumentException("Invalid vehicle registration number.");

        if (request.LicenseExpiryDate is null ||
            request.LicenseExpiryDate.Value.Date < DateTime.UtcNow.Date)
        {
            throw new ArgumentException(
                "Driving license has expired.");
        }


        // 2. Check user eligibility
        if(_db.VehicleManagementEnabled && !fyp_Humrah.Services.VehicleManagement.VehicleEligibility.ValidTypeAndCapacity(request.VehicleType,request.PassengerCapacity))
            throw new fyp_Humrah.Services.RideManagement.DriverRide.RideOperationException(400,"Explicit Car/Motorcycle type and valid passenger capacity required.");
        if (!await CanSubmitAsync(userId))
            throw new InvalidOperationException(
                "Driver cannot submit verification.");

        // 3. Save all eight images
        var savedFiles = await SaveAllImagesAsync(
            request, cancellationToken);

        try
        {
            // 4. Start EF Core transaction
            await using var transaction =
                await _db.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable,
                    cancellationToken);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireResourcesAsync(_db,
            [(fyp_Humrah.Infrastructure.HumrahWriteCoordinator.ResourceKind.User, userId)], cancellationToken);

            // Recheck inside transaction
            var user = await _db.Users
                .FirstOrDefaultAsync(
                    u => u.UserId == userId,
                    cancellationToken);

            if (user == null || user.DriverVerified == true)
                throw new InvalidOperationException(
                    "Driver is not eligible.");

            bool existingDocuments = await _db.DriverDocuments
                .AnyAsync(d =>
                    d.UserId == userId &&
                    (d.VerificationStatus == "Pending" ||
                     d.VerificationStatus == "Approved"),
                    cancellationToken);

            if (existingDocuments)
                throw new InvalidOperationException(
                    "Verification already exists.");

            // 5. Add vehicle
            var vehicle = BuildVehicle(userId, request);

            vehicle.IsVerified = true;

            _db.Vehicles.Add(vehicle);
            if(_db.VehicleManagementEnabled) await _db.SaveChangesAsync(cancellationToken);

            // 6. Add all eight document records
            foreach (var item in savedFiles)
            {
                string type = item.Key;
                string fileName = item.Value;

                var document = new DriverDocument
                {
                    UserId = userId,
                    DocumentType = type,
                    VehicleId = _db.VehicleManagementEnabled && type.StartsWith("VEHICLE_",StringComparison.Ordinal) ? vehicle.VehicleId : null,
                    DocumentPath = fileName,

                    DocumentNumber = type switch
                    {
                        "CNIC_FRONT" or "CNIC_BACK"
                            => request.CnicNumber,

                        "LICENSE"
                            => request.LicenseNumber,

                        "VEHICLE_REGISTRATION"
                            => request.RegistrationNumber,

                        _ => null
                    },


                    ExpiryDate = type == "LICENSE" && request.LicenseExpiryDate.HasValue
                    ? DateOnly.FromDateTime(request.LicenseExpiryDate.Value): null,


                    VerificationStatus = "Approved",
                    UploadedAt = DateTime.UtcNow
                };

                _db.DriverDocuments.Add(document);
            }

            // 7. Update user
            user.DriverVerified = true;

            // 8. Save all database changes
            await _db.SaveChangesAsync(cancellationToken);

            // 9. Commit transaction
            await transaction.CommitAsync(cancellationToken);

            return vehicle.VehicleId;
        }
        catch
        {
            // Transaction is rolled back on disposal
            // if it was not committed.

            // Remove files on database failure
            foreach (string fileName in savedFiles.Values)
            {
                try
                {
                    await _fileStorage.DeleteAsync(fileName);
                }
                catch
                {
                    // Log cleanup failures in production.
                }
            }

            throw;
        }
    }


}