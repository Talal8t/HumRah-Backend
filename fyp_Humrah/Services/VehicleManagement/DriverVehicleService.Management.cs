using System.Data;
using fyp_Humrah.DTOs.Vehicle;
using fyp_Humrah.DTOs.DriverDocuments;
using fyp_Humrah.Infrastructure;
using fyp_Humrah.Models;
using fyp_Humrah.Services.RideManagement.DriverRide;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Services.VehicleManagement;

public partial class DriverVehicleService
{
    // =========================================================
    // REQUIRED VEHICLE DOCUMENT TYPES
    // =========================================================

    // Vehicle verification ke liye ye 4 types ke documents
    // database mein Approved status ke sath available hone chahiye.
    private static readonly string[] VehicleTypes =
    [
        "VEHICLE_REGISTRATION",
        "VEHICLE_FRONT",
        "VEHICLE_REAR",
        "VEHICLE_SIDE"
    ];


    // =========================================================
    // VEHICLE MANAGEMENT HELPER METHODS
    // =========================================================

    private void RequireEnabled()
    {
        // Check karte hain ke vehicle management feature enabled hai ya nahi.
        // Agar feature enabled nahi hai to operation perform nahi hoga.
        if (!_db.VehicleManagementEnabled)
        {
            throw new RideOperationException(
                503,
                "Vehicle management awaits approved schema activation."
            );
        }
    }


    private async Task OwnAccountAsync(int userId)
    {
        // Database write operations ko coordinate karne ke liye
        // pehle write coordinator acquire karte hain.
        await HumrahWriteCoordinator.AcquireResourcesAsync(_db,
            [(HumrahWriteCoordinator.ResourceKind.User, userId)]);

        // Specific user account par write lock lagate hain.
        // Iska maqsad concurrent updates ke darmiyan conflict ko rokna hai.
        if (!await AccountWriteLock.AcquireAsync(_db, userId))
        {
            throw new RideOperationException(
                404,
                "Account not found."
            );
        }
    }


    private Task<Vehicle?> OwnedAsync(int userId, int id)
    {
        // Sirf woh vehicle retrieve karte hain jo given user ki ho.
        // User kisi doosre driver ki vehicle access nahi kar sakta.
        // Agar vehicle nahi milti to null return hoga.
        return _db.Vehicles.SingleOrDefaultAsync(
            v => v.UserId == userId &&
                 v.VehicleId == id
        );
    }


    private async Task NotInUseAsync(int id)
    {
        // Check karte hain ke vehicle kisi unfinished ride mein
        // use ho rahi hai ya nahi.
        // Completed aur Cancelled rides ko ignore kiya jata hai.
        if (await _db.RideShares.AnyAsync(
            r => r.VehicleId == id &&
                 r.RideStatus != "Completed" &&
                 r.RideStatus != "Cancelled"))
        {
            // Agar unfinished ride exist karti hai to vehicle mein
            // related operation perform karne ki ijazat nahi hogi.
            throw new RideOperationException(
                409,
                "Finish or cancel this vehicle's unfinished rides first."
            );
        }
    }


    // =========================================================
    // VEHICLE ENTITY TO DTO MAPPING
    // =========================================================

    private static VehicleDto MapVehicle(Vehicle v)
    {
        // Database ki Vehicle entity ko VehicleDto mein convert karte hain.
        // Ye DTO frontend ko vehicle ka data return karne ke liye use hoga.
        return new VehicleDto
        {
            VehicleId = v.VehicleId,
            Make = v.Make,
            Model = v.Model,
            Color = v.Color,
            ModelYear = v.ModelYear,

            PassengerCapacity = v.PassengerCapacity,
            RegistrationNumber = v.RegistrationNumber,
            RegistrationAuthority = v.RegistrationAuthority,

            // Agar IsVerified null ya false hai to false return hoga.
            IsVerified = v.IsVerified == true,

            VehicleType = v.VehicleType,
            IsActive = v.IsActive,
            DeletedAt = v.DeletedAt,

            // RowVersion concurrent updates detect karne ke liye use hota hai.
            RowVersion = v.RowVersion
        };
    }


    // =========================================================
    // GET ALL MANAGED VEHICLES
    // =========================================================

    private async Task<List<VehicleDto>> GetManagedVehiclesAsync(
        int userId,
        bool includeRemoved = false)
    {
        // Specific user ki vehicles retrieve karne ke liye query banate hain.
        // AsNoTracking is liye use kiya hai kyun ke data sirf read karna hai.
        var query = _db.Vehicles
            .AsNoTracking()
            .Where(v => v.UserId == userId);

        // Default tor par removed vehicles response mein include nahi hongi.
        if (!includeRemoved)
        {
            query = query.Where(v => v.DeletedAt == null);
        }

        // Vehicles ko ID ke mutabiq sort karke database se retrieve karte hain.
        // Phir har Vehicle entity ko VehicleDto mein convert karte hain.
        return (await query
            .OrderBy(v => v.VehicleId)
            .ToListAsync())
            .Select(MapVehicle)
            .ToList();
    }


    // =========================================================
    // REGISTER A NEW VEHICLE / RE-REGISTER REMOVED VEHICLE
    // =========================================================

    public async Task<VehicleDto> RegisterAsync(
        int userId,
        RegisterVehicleDto input)
    {
        // Step 1: Check karte hain ke vehicle management enabled hai.
        RequireEnabled();


        // Step 2: Vehicle ki basic information validate karte hain.
        // Vehicle type aur passenger capacity valid honi chahiye.
        // Make, Model aur Color empty nahi hone chahiye.
        // Model year 1980 se current year + 1 tak hona chahiye.
        if (!VehicleEligibility.ValidTypeAndCapacity(
                input.VehicleType,
                input.PassengerCapacity) ||

            string.IsNullOrWhiteSpace(input.Make) ||
            string.IsNullOrWhiteSpace(input.Model) ||
            string.IsNullOrWhiteSpace(input.Color) ||

            !input.ModelYear.HasValue ||
            input.ModelYear < 1980 ||
            input.ModelYear > DateTime.UtcNow.Year + 1)
        {
            throw new RideOperationException(
                400,
                "Invalid vehicle type, capacity or details."
            );
        }


        // Step 3: Registration number ko standard format mein convert karte hain.
        // Is se registration numbers ko consistent format mein compare
        // karna mumkin hota hai.
        string number = VehicleEligibility.NormalizeRegistration(
            input.RegistrationNumber
        );


        // Step 4: Registration number ki length validate karte hain.
        // Normalized number empty ya 30 characters se bara nahi hona chahiye.
        // Original trimmed registration number bhi maximum 30 characters ka hai.
        if (number.Length == 0 ||
            number.Length > 30 ||
            input.RegistrationNumber.Trim().Length > 30)
        {
            throw new RideOperationException(
                400,
                "Invalid registration number."
            );
        }


        // Step 5: Database transaction start karte hain.
        // Serializable isolation concurrent registration operations
        // ke darmiyan conflicts ko control karne mein madad karta hai.
        await using var tx = await _db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable
        );


        // Step 6: User account par write lock acquire karte hain.
        await OwnAccountAsync(userId);


        // Step 7: Check karte hain ke registration number pehle se exist karta hai.
        // SQL computed-column normalization se milti hui comparison karte hain.
        // Unique index database level par final protection provide karta hai.
        var existing = await _db.Vehicles.SingleOrDefaultAsync(
            v => v.RegistrationNumber != null &&

                 v.RegistrationNumber
                    .Trim()
                    .Replace("-", "")
                    .Replace(" ", "")
                    .ToUpper() == number
        );


        // Vehicle variable mein ya to existing vehicle assign hogi
        // ya phir new vehicle create hogi.
        Vehicle vehicle;


        if (existing != null)
        {
            // Step 8: Agar vehicle pehle se exist karti hai to check
            // karte hain ke woh isi user ki removed vehicle hai.

            // Kisi doosre user ki vehicle register nahi kar sakte.
            // Pehle se registered non-removed vehicle bhi register nahi hogi.
            if (existing.UserId != userId ||
                existing.DeletedAt == null)
            {
                throw new RideOperationException(
                    409,
                    "Registration number is already registered."
                );
            }


            // RowVersion check karta hai ke frontend ke paas
            // existing vehicle ka latest version available hai.
            if (input.RowVersion == null ||
                !existing.RowVersion.SequenceEqual(input.RowVersion))
            {
                throw new RideOperationException(
                    409,
                    "Refresh the removed vehicle before re-registration."
                );
            }


            // Check karte hain ke vehicle kisi unfinished ride mein use na ho.
            await NotInUseAsync(existing.VehicleId);


            // Existing removed vehicle ko dobara register karte hain.
            vehicle = existing;

            vehicle.DeletedAt = null;
            vehicle.DeactivatedAt = null;
            vehicle.IsActive = true;

            // Re-registration ke baad vehicle verification reset hogi.
            // Vehicle ke documents ko dobara check karna zaroori hai.
            vehicle.IsVerified = false;
        }
        else
        {
            // Step 9: Agar registration number exist nahi karta
            // to ek new vehicle object create karte hain.
            vehicle = new Vehicle
            {
                UserId = userId,
                RegistrationNumber = input.RegistrationNumber.Trim(),

                IsActive = true,
                IsVerified = false
            };

            // New vehicle ko Entity Framework ke change tracker mein add karte hain.
            // Actual database insert SaveChangesAsync par hoga.
            _db.Vehicles.Add(vehicle);
        }


        // Step 10: Input DTO se vehicle ki details assign karte hain.
        // Trim extra starting aur ending spaces remove karta hai.
        vehicle.VehicleType = input.VehicleType;
        vehicle.Make = input.Make.Trim();
        vehicle.Model = input.Model.Trim();
        vehicle.Color = input.Color.Trim();

        vehicle.ModelYear = input.ModelYear;
        vehicle.PassengerCapacity = input.PassengerCapacity;

        // Agar RegistrationAuthority null hai to null hi assign hoga.
        vehicle.RegistrationAuthority = input.RegistrationAuthority?.Trim();


        // Step 11: Vehicle ki changes database mein save karte hain.
        await _db.SaveChangesAsync();


        // Step 12: Vehicle ki updated situation ke mutabiq
        // driver ka verification status dobara calculate karte hain.
        await RecalculateDriverAsync(userId);


        // Driver verification ki changes database mein save karte hain.
        await _db.SaveChangesAsync();


        // Step 13: Transaction commit karte hain.
        // Is point par transaction ki database changes permanent ho jati hain.
        await tx.CommitAsync();


        // Step 14: Vehicle entity ko DTO mein convert karke return karte hain.
        return MapVehicle(vehicle);
    }


    // =========================================================
    // CHANGE VEHICLE STATE
    // =========================================================

    public async Task<VehicleDto> ChangeStateAsync(
        int userId,
        int vehicleId,
        string action,
        byte[] rowVersion)
    {
        // Check karte hain ke vehicle management feature enabled hai.
        RequireEnabled();


        // Database transaction start karte hain.
        await using var tx = await _db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable
        );


        // User account par write lock acquire karte hain.
        await OwnAccountAsync(userId);


        // Check karte hain ke vehicle given user ki hai.
        // Agar vehicle nahi milti to 404 error return hoga.
        var vehicle = await OwnedAsync(userId, vehicleId)
            ?? throw new RideOperationException(
                404,
                "Vehicle not found."
            );


        // Check karte hain ke requested action pehle se apply hai ya nahi.
        // Is se same action ko repeatedly perform karne ki zaroorat nahi parti.
        bool already =
            (action == "deactivate" &&
             !vehicle.IsActive &&
             vehicle.DeletedAt == null) ||

            (action == "remove" &&
             vehicle.DeletedAt != null) ||

            (action == "reactivate" &&
             vehicle.IsActive &&
             vehicle.DeletedAt == null);


        // Agar requested state pehle se exist karti hai
        // to existing vehicle return kar dete hain.
        if (already)
        {
            await tx.CommitAsync();

            return MapVehicle(vehicle);
        }


        // RowVersion validate karte hain.
        // Agar kisi doosri request ne vehicle update kar di hai
        // to user ko latest data refresh karna hoga.
        if (rowVersion.Length != 8 ||
            !vehicle.RowVersion.SequenceEqual(rowVersion))
        {
            throw new RideOperationException(
                409,
                "Vehicle changed. Refresh first."
            );
        }


        // Unfinished rides hone ki surat mein state change nahi hogi.
        await NotInUseAsync(vehicleId);


        // Current UTC date aur time retrieve karte hain.
        var now = DateTime.UtcNow;


        // Requested action ke mutabiq vehicle ka state change karte hain.
        switch (action)
        {
            case "deactivate":

                // Vehicle temporarily inactive ho jayegi.
                // Database se vehicle delete nahi hogi.
                vehicle.IsActive = false;
                vehicle.DeactivatedAt = now;

                break;


            case "remove":

                // Vehicle ko inactive karte hain.
                vehicle.IsActive = false;

                // Agar pehle se deactivation date available hai
                // to usay preserve karte hain.
                vehicle.DeactivatedAt ??= now;

                // Soft delete ke liye DeletedAt mein current time save karte hain.
                vehicle.DeletedAt = now;

                break;


            case "reactivate":

                // Vehicle ko dobara active karte hain.
                vehicle.IsActive = true;

                // Deactivation aur removal timestamps clear karte hain.
                vehicle.DeactivatedAt = null;
                vehicle.DeletedAt = null;

                break;


            case "reverify":

                // Sirf active aur non-removed vehicle ko reverify kar sakte hain.
                if (!vehicle.IsActive ||
                    vehicle.DeletedAt != null)
                {
                    throw new RideOperationException(
                        409,
                        "Reactivate the vehicle first."
                    );
                }


                // Agar vehicle ka explicit type available hai
                // to required documents check karte hain.
                if (vehicle.VehicleType != null)
                {
                    // Agar required Approved documents missing hain
                    // to reverification allow nahi hogi.
                    if (!await HasVehicleDocumentsAsync(vehicleId))
                    {
                        throw new RideOperationException(
                            409,
                            "Complete vehicle documents before reverification."
                        );
                    }

                    // Required Approved documents available hain.
                    // Vehicle ko verified mark kar dete hain.
                    vehicle.IsVerified = true;
                }

                break;


            default:

                // Agar frontend unsupported action send karta hai
                // to 400 error throw karte hain.
                throw new RideOperationException(
                    400,
                    "Unsupported vehicle action."
                );
        }


        // Deactivate aur remove operations vehicle ki verification
        // history ko erase nahi karte.
        // Active eligibility alag se check hoti hai.

        // Vehicle ki updated state save karte hain.
        await _db.SaveChangesAsync();


        // Driver ka verification status dobara calculate karte hain.
        await RecalculateDriverAsync(userId);


        // Driver verification ki changes save karte hain.
        await _db.SaveChangesAsync();


        // Transaction complete karte hain.
        await tx.CommitAsync();


        // Updated vehicle DTO return karte hain.
        return MapVehicle(vehicle);
    }


    // =========================================================
    // EDIT AN EXISTING VEHICLE
    // =========================================================

    private async Task<VehicleUpdateResult> EditManagedVehicleAsync(
        int userId,
        int vehicleId,
        UpdateVehicleDto input)
    {
        // Serializable transaction start karte hain.
        await using var tx = await _db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable
        );


        // User account par write lock acquire karte hain.
        await OwnAccountAsync(userId);


        // User ki specific vehicle retrieve karte hain.
        var vehicle = await OwnedAsync(userId, vehicleId);


        // Agar vehicle exist nahi karti ya removed hai
        // to NotFound result return karte hain.
        if (vehicle == null ||
            vehicle.DeletedAt != null)
        {
            return VehicleUpdateResult.NotFound;
        }


        // Frontend se received RowVersion ko validate karte hain.
        // Is se purane data ke through update hone ka conflict detect hota hai.
        if (input.RowVersion == null ||
            input.RowVersion.Length != 8 ||
            !vehicle.RowVersion.SequenceEqual(input.RowVersion))
        {
            throw new RideOperationException(
                409,
                "Vehicle changed. Refresh first."
            );
        }


        // Vehicle kisi unfinished ride mein use nahi honi chahiye.
        await NotInUseAsync(vehicleId);


        // Vehicle ki updated details validate karte hain.
        // Vehicle type input mein nahi hai to existing type use hoga.
        // Agar dono null hain to validation ke liye "Car" use hoga.
        if (!VehicleEligibility.ValidTypeAndCapacity(
                input.VehicleType ?? vehicle.VehicleType ?? "Car",
                input.PassengerCapacity) ||

            string.IsNullOrWhiteSpace(input.Make) ||
            string.IsNullOrWhiteSpace(input.Model) ||
            string.IsNullOrWhiteSpace(input.Color) ||

            !input.ModelYear.HasValue ||
            input.ModelYear < 1980 ||
            input.ModelYear > DateTime.UtcNow.Year + 1)
        {
            return VehicleUpdateResult.InvalidDetails;
        }


        // Check karte hain ke vehicle ki important identity details
        // mein koi change hua hai ya nahi.
        bool identityChanged =
            (input.VehicleType != null &&
             input.VehicleType != vehicle.VehicleType) ||

            vehicle.Make != input.Make.Trim() ||
            vehicle.Model != input.Model.Trim() ||
            vehicle.ModelYear != input.ModelYear ||
            vehicle.PassengerCapacity != input.PassengerCapacity;


        // Vehicle type sirf tab update karte hain
        // jab frontend se new vehicle type receive hui ho.
        if (input.VehicleType != null)
        {
            vehicle.VehicleType = input.VehicleType;
        }


        // Vehicle ki updated details assign karte hain.
        vehicle.Make = input.Make.Trim();
        vehicle.Model = input.Model.Trim();
        vehicle.ModelYear = input.ModelYear;
        vehicle.Color = input.Color.Trim();
        vehicle.PassengerCapacity = input.PassengerCapacity;


        // Agar vehicle ki important identity change hui hai
        // to verification reset kar dete hain.
        // Sirf color change hone se verification reset nahi hoti.
        if (identityChanged)
        {
            vehicle.IsVerified = false;
        }


        // Vehicle ki changes database mein save karte hain.
        await _db.SaveChangesAsync();


        // Driver verification status dobara calculate karte hain.
        await RecalculateDriverAsync(userId);


        // Driver ki updated verification save karte hain.
        await _db.SaveChangesAsync();


        // Transaction commit karte hain.
        await tx.CommitAsync();


        // Successful update result return karte hain.
        return VehicleUpdateResult.Updated;
    }


    // =========================================================
    // CHECK REQUIRED VEHICLE DOCUMENTS
    // =========================================================

    private async Task<bool> HasVehicleDocumentsAsync(int id)
    {
        // Specific vehicle ke sirf Approved documents retrieve karte hain.
        var types = await _db.DriverDocuments
            .Where(d =>
                d.VehicleId == id &&
                d.VerificationStatus == "Approved"
            )
            .Select(d => d.DocumentType)
            .Distinct()
            .ToListAsync();


        // All() check karta hai ke har required document type
        // retrieved document types mein available hai ya nahi.
        //
        // Agar saare 4 required types available hain to true.
        // Agar koi bhi required type missing hai to false.
        return VehicleTypes.All(t => types.Contains(t));
    }


    // =========================================================
    // RECALCULATE DRIVER VERIFICATION
    // =========================================================

    private async Task RecalculateDriverAsync(int userId)
    {
        // Database se specific user retrieve karte hain.
        var user = await _db.Users.SingleAsync(
            u => u.UserId == userId
        );


        // Driver ke personal Approved documents retrieve karte hain.
        // VehicleId null ka matlab hai ke document kisi vehicle
        // ke bajaye driver ki personal identity se related hai.
        var documents = await _db.DriverDocuments
            .Where(d =>
                d.UserId == userId &&
                d.VerificationStatus == "Approved" &&
                d.VehicleId == null
            )
            .ToListAsync();


        // UTC time mein 5 hours add karke Pakistan ki current date lete hain.
        // DateOnly sirf date rakhta hai, time nahi.
        var today = DateOnly.FromDateTime(
            DateTime.UtcNow.AddHours(5)
        );


        // Driver verification ke liye 4 personal document types required hain.
        // Har required type ka kam az kam ek Approved document hona chahiye.
        // Document ki expiry date null ya current date se aage honi chahiye.
        // Current date ki expiry bhi valid consider hogi.
        bool personal = new[]
        {
            "CNIC_FRONT",
            "CNIC_BACK",
            "IDENTITY_PHOTO",
            "LICENSE"
        }
        .All(t => documents.Any(
            d => d.DocumentType == t &&

                 (!d.ExpiryDate.HasValue ||
                  d.ExpiryDate >= today)
        ));


        // Driver tab verified hoga jab:
        // 1. Saare required personal documents valid hon.
        // 2. Kam az kam ek eligible aur verified vehicle available ho.
        user.DriverVerified =
            personal &&

            await VehicleEligibility.Query(_db)
                .AnyAsync(v =>
                    v.UserId == userId &&
                    v.IsVerified == true
                );


        // Yahan SaveChangesAsync nahi hai.
        // Calling method driver verification ki changes save karega.
    }


    // =========================================================
    // GET VEHICLE DOCUMENTS
    // =========================================================

    public async Task<List<DriverDocumentDto>> GetVehicleDocumentsAsync(
        int userId,
        int vehicleId)
    {
        // Vehicle management feature enabled hona chahiye.
        RequireEnabled();


        // Check karte hain ke requested vehicle isi user ki hai.
        // Kisi doosre user ki vehicle ke documents access nahi kar sakte.
        if (await OwnedAsync(userId, vehicleId) == null)
        {
            throw new RideOperationException(
                404,
                "Vehicle not found."
            );
        }


        // Specific user aur vehicle ke documents database se retrieve karte hain.
        // AsNoTracking use karte hain kyun ke sirf data read karna hai.
        // Documents ko descending ID ke mutabiq sort karte hain.
        var documents = await _db.DriverDocuments
            .AsNoTracking()
            .Where(d =>
                d.UserId == userId &&
                d.VehicleId == vehicleId
            )
            .OrderByDescending(d => d.DocumentId)
            .ToListAsync();


        // Database entities ko DriverDocumentDto mein convert karte hain.
        // Frontend ko actual storage path ke bajaye API endpoint return hota hai.
        return documents.Select(d => new DriverDocumentDto
        {
            DocumentId = d.DocumentId,
            VehicleId = d.VehicleId,
            DocumentType = d.DocumentType,
            VerificationStatus = d.VerificationStatus,
            ExpiryDate = d.ExpiryDate,
            UploadedAt = d.UploadedAt,

            // Frontend is API endpoint se document file request kar sakta hai.
            FileUrl = $"/api/driver/documents/{d.DocumentId}/file"

        }).ToList();
    }


    // =========================================================
    // UPLOAD VEHICLE DOCUMENT
    // =========================================================

    public async Task<int> UploadDocumentAsync(
        int userId,
        int vehicleId,
        VehicleDocumentUploadDto input,
        CancellationToken ct = default)
    {
        // Step 1: Check karte hain ke vehicle management enabled hai.
        RequireEnabled();


        // Step 2: Check karte hain ke received document type supported hai.
        if (!VehicleTypes.Contains(input.DocumentType))
        {
            throw new RideOperationException(
                400,
                "Unsupported vehicle document type."
            );
        }


        // Step 3: Agar registration document upload ho raha hai
        // to document number provide karna mandatory hai.
        if (input.DocumentType == "VEHICLE_REGISTRATION" &&
            string.IsNullOrWhiteSpace(input.DocumentNumber))
        {
            throw new RideOperationException(
                400,
                "Registration document number required."
            );
        }


        // Step 4: File save karne se pehle check karte hain
        // ke given vehicle isi user ki hai.
        if (!await _db.Vehicles
            .AsNoTracking()
            .AnyAsync(v =>
                v.UserId == userId &&
                v.VehicleId == vehicleId))
        {
            throw new RideOperationException(
                404,
                "Vehicle not found."
            );
        }


        // Step 5: Received image ko storage service ke through save karte hain.
        // stored variable mein saved file ka path ya storage reference aata hai.
        // CancellationToken operation cancel karne mein use ho sakta hai.
        string stored = await _storage!.SaveImageAsync(
            input.File,
            ct
        );


        // Ye flag batata hai ke database transaction successfully
        // commit hui hai ya nahi.
        bool committed = false;


        try
        {
            // Step 6: Database transaction start karte hain.
            await using var tx = await _db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                ct
            );


            // User account par write lock acquire karte hain.
            await OwnAccountAsync(userId);


            // Step 7: Transaction ke andar vehicle ko dobara retrieve karte hain.
            // Is se ensure hota hai ke vehicle ab bhi user ki hai.
            var vehicle = await OwnedAsync(userId, vehicleId)
                ?? throw new RideOperationException(
                    404,
                    "Vehicle not found."
                );


            // Step 8: Removed vehicle ya missing vehicle type ke liye
            // document upload allow nahi hoga.
            if (vehicle.DeletedAt != null ||
                vehicle.VehicleType == null)
            {
                throw new RideOperationException(
                    409,
                    "A current vehicle with an explicit type is required."
                );
            }


            // Step 9: Check karte hain ke vehicle kisi unfinished ride
            // mein use nahi ho rahi.
            await NotInUseAsync(vehicleId);


            // Step 10: Agar registration document upload ho raha hai
            // to uska registration number vehicle ke registered number
            // ke sath match karna chahiye.
            if (input.DocumentType == "VEHICLE_REGISTRATION" &&

                VehicleEligibility.NormalizeRegistration(
                    input.DocumentNumber!
                ) !=

                VehicleEligibility.NormalizeRegistration(
                    vehicle.RegistrationNumber!
                ))
            {
                throw new RideOperationException(
                    400,
                    "Document registration number differs from this vehicle."
                );
            }


            // Step 11: DriverDocument entity create karte hain.
            //
            // HumRah ki existing offline FYP policy ke mutabiq
            // validated private image submission ko Approved mark kiya jata hai.
            //
            // Iska matlab government ya NADRA verification nahi hai.
            var document = new DriverDocument
            {
                UserId = userId,
                VehicleId = vehicleId,

                DocumentType = input.DocumentType,
                DocumentNumber = input.DocumentNumber?.Trim(),

                DocumentPath = stored,
                UploadedAt = DateTime.UtcNow,

                VerificationStatus = "Approved"
            };


            // Step 12: Document entity ko database context mein add karte hain.
            _db.DriverDocuments.Add(document);


            // Document record database mein save karte hain.
            await _db.SaveChangesAsync(ct);


            // Step 13: Check karte hain ke vehicle ke saare required
            // Approved documents available hain ya nahi.
            vehicle.IsVerified = await HasVehicleDocumentsAsync(vehicleId);


            // Vehicle verification status save karte hain.
            await _db.SaveChangesAsync(ct);


            // Step 14: Driver ka overall verification status
            // dobara calculate karte hain.
            await RecalculateDriverAsync(userId);


            // Driver verification ki changes save karte hain.
            await _db.SaveChangesAsync(ct);


            // Step 15: Transaction successfully commit karte hain.
            await tx.CommitAsync(ct);


            // Flag true karte hain taake finally block saved file delete na kare.
            committed = true;


            // Step 16: Newly uploaded document ki ID return karte hain.
            return document.DocumentId;
        }
        finally
        {
            // Finally block success aur failure dono surat mein execute hota hai.
            //
            // Agar transaction successfully commit nahi hui
            // to storage mein save ki gayi image delete kar dete hain.
            //
            // Iska maqsad storage mein orphan files ko rehne se rokna hai.
            if (!committed)
            {
                await _storage.DeleteAsync(stored);
            }
        }
    }
}