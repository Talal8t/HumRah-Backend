using fyp_Humrah.DTOs.Vehicle;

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
            Make = request.Make,
            Model = request.Model,
            ModelYear = checked((short)request.ModelYear),
            Color = request.Color,
            RegistrationNumber = request.RegistrationNumber.Trim().ToUpperInvariant(),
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
            request.PassengerCapacity.Value <= 0)
        {
            throw new ArgumentException(
                "Passenger capacity must be greater than zero.");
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


        if (request.LicenseExpiryDate is null ||
            request.LicenseExpiryDate.Value.Date < DateTime.UtcNow.Date)
        {
            throw new ArgumentException(
                "Driving license has expired.");
        }


        // 2. Check user eligibility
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

            await EnsureUniqueRegistrationAsync(request.RegistrationNumber, cancellationToken);

            // 5. Add vehicle
            var vehicle = BuildVehicle(userId, request);

            vehicle.IsVerified = true;

            _db.Vehicles.Add(vehicle);

            // 6. Add all eight document records
            foreach (var item in savedFiles)
            {
                string type = item.Key;
                string fileName = item.Value;

                var document = new DriverDocument
                {
                    UserId = userId,
                    DocumentType = type,
                    DocumentPath = fileName,

                    DocumentNumber = type switch
                    {
                        "CNIC_FRONT" or "CNIC_BACK"
                            => request.CnicNumber,

                        "LICENSE"
                            => request.LicenseNumber,

                        "VEHICLE_REGISTRATION" or "VEHICLE_FRONT" or "VEHICLE_REAR" or "VEHICLE_SIDE"
                            => request.RegistrationNumber.Trim().ToUpperInvariant(),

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



    public async Task<int> AddVehicleAsync(int userId, AddVehicleDto request, CancellationToken token)
    {
        if (request.ModelYear is not { } year || year < 1980 || year > DateTime.UtcNow.Year + 1 ||
            request.PassengerCapacity is not (>= 1 and <= 20))
            throw new ArgumentException("Invalid model year or passenger capacity.");

        if (!await IsVerifiedDriverAsync(userId, token))
            throw new InvalidOperationException("Complete driver verification before adding a vehicle.");
        await EnsureUniqueRegistrationAsync(request.RegistrationNumber, token);

        var registration = request.RegistrationNumber.Trim().ToUpperInvariant();
        var photos = new (string Type, IFormFile File)[]
        {
            ("VEHICLE_REGISTRATION", request.VehicleRegistrationDocument),
            ("VEHICLE_FRONT", request.VehicleFrontPhoto),
            ("VEHICLE_REAR", request.VehicleRearPhoto),
            ("VEHICLE_SIDE", request.VehicleSidePhoto)
        };
        var documents = new List<DriverDocument>();

        try
        {
            foreach (var (type, file) in photos)
            {
                documents.Add(new DriverDocument
                {
                    UserId = userId,
                    DocumentType = type,
                    DocumentPath = await _fileStorage.SaveImageAsync(file, token),
                    DocumentNumber = registration,
                    VerificationStatus = "Approved",
                    UploadedAt = DateTime.UtcNow
                });
            }

            // Dobara check karo taa ke do concurrent requests duplicate row na bana dein.
            await using var transaction = await _db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable, token);
            if (!await IsVerifiedDriverAsync(userId, token))
                throw new InvalidOperationException("Complete driver verification before adding a vehicle.");
            await EnsureUniqueRegistrationAsync(registration, token);

            var vehicle = new Vehicle
            {
                UserId = userId, Make = request.Make.Trim(), Model = request.Model.Trim(),
                ModelYear = year, Color = request.Color.Trim(),
                RegistrationNumber = registration,
                RegistrationAuthority = request.RegistrationAuthority.Trim().ToUpperInvariant(),
                PassengerCapacity = request.PassengerCapacity,
                IsVerified = true
            };
            _db.Vehicles.Add(vehicle);
            _db.DriverDocuments.AddRange(documents);
            await _db.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
            return vehicle.VehicleId;
        }
        catch
        {
            foreach (var document in documents)
                await _fileStorage.DeleteAsync(document.DocumentPath!);
            throw;
        }
    }

    private Task<bool> IsVerifiedDriverAsync(int userId, CancellationToken token) =>
        _db.Users.AnyAsync(user => user.UserId == userId && user.DriverVerified == true, token);

    private async Task EnsureUniqueRegistrationAsync(string registration, CancellationToken token)
    {
        var key = registration.Trim().ToUpperInvariant().Replace(" ", "").Replace("-", "");
        if (key.Length < 4)
            throw new ArgumentException("Enter a valid vehicle registration number.");

        if (await _db.Vehicles.AnyAsync(vehicle => vehicle.RegistrationNumber != null &&
            vehicle.RegistrationNumber.ToUpper().Replace(" ", "").Replace("-", "") == key, token))
            throw new InvalidOperationException("Vehicle registration already exists.");
    }

}