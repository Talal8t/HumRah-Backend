using fyp_humrah.BusinessLogic.Authentication;
using fyp_Humrah.Data;
using fyp_Humrah.Infrastructure;
using fyp_Humrah.DTOs.Profile;
using fyp_Humrah.Models;
using fyp_Humrah.Models.Identity;
using fyp_Humrah.Services.FileStorage;
using fyp_Humrah.Services.UserManagement.Profile;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Services.UserManagement.Profile;

public class ProfileService : IProfileService
{

    private readonly UserManager<HumrahIdentityUser> _userManager;

    private readonly customDbContext _customDbContext;
    private readonly IPrivateFileStorageService _fileStorage;
    private readonly fyp_Humrah.Services.Authentication.Sessions.AuthSessionService? _sessions;

    public ProfileService(customDbContext customDbContext, UserManager<HumrahIdentityUser> userManger, IPrivateFileStorageService privateFileStorageService, fyp_Humrah.Services.Authentication.Sessions.AuthSessionService? sessions = null)
    {
        _customDbContext = customDbContext;
        _userManager = userManger;
        _fileStorage = privateFileStorageService;
        _sessions = sessions;
    }



    public async Task<MyProfileDto?> GetMyProfileAsync(int userId)
    {
        // 1. Get user
        var user = await _customDbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserId == userId);

        if (user == null)
            return null;

        // 2. Count active emergency contacts
        int contactCount = await _customDbContext.EmergencyContacts
            .AsNoTracking()
            .CountAsync(c =>
                c.UserId == userId &&
                c.IsActive == true &&
                c.ContactName != null &&
                c.PhoneNumber != null);

        // 3. Calculate missing profile fields
        var missing = new List<string>();

        if (string.IsNullOrWhiteSpace(user.FullName))
            missing.Add("fullName");

        if (string.IsNullOrWhiteSpace(user.Email))
            missing.Add("email");

        if (string.IsNullOrWhiteSpace(user.PhoneNumber))
            missing.Add("phoneNumber");

        if (string.IsNullOrWhiteSpace(user.Gender))
            missing.Add("gender");

        if (contactCount == 0)
            missing.Add("emergencyContacts");

        // 4. Calculate completion
        int percentage = (5 - missing.Count) * 20;


        // 1. Check current mode
        bool isDriverMode = string.Equals(
            user.CurrentMode,
            "Driver",
            StringComparison.OrdinalIgnoreCase);

        // 2. Driver verification status
        bool driverVerified = user.DriverVerified == true;

        // 3. Check verified vehicle
        bool hasVerifiedVehicle = false;

        if (isDriverMode)
        {
            hasVerifiedVehicle = await fyp_Humrah.Services.VehicleManagement.VehicleEligibility.Query(_customDbContext)
                .AsNoTracking()
                .AnyAsync(v =>
                    v.UserId == userId &&
                    v.IsVerified == true);
        }

        // 4. Check emergency contact
        bool hasEmergencyContact = contactCount >= 1;

        // 5. Calculate eligibility
        bool canPublishRide =
            isDriverMode &&
            driverVerified &&
            hasVerifiedVehicle &&
            hasEmergencyContact;

        // 6. Missing requirements list
        var missingRequirements = new List<string>();

        if (isDriverMode)
        {
            if (!driverVerified)
                missingRequirements.Add("DriverVerification");

            if (!hasVerifiedVehicle)
                missingRequirements.Add("VerifiedVehicle");

            if (!hasEmergencyContact)
                missingRequirements.Add("EmergencyContact");
        }

        // 7. Prepare Driver Eligibility DTO
        DriverEligibilityDto? eligibility = null;

        if (isDriverMode)
        {
            eligibility = new DriverEligibilityDto
            {
                DriverVerified = driverVerified,

                HasVerifiedVehicle = hasVerifiedVehicle,

                CanPublishRide = canPublishRide,

                Status = driverVerified
                    ? "Verified"
                    : "VerificationRequired",

                MissingRequirements = missingRequirements
            };
        }


        // 5. Return DTO
        return new MyProfileDto
        {
            UserId = user.UserId,
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            Gender = user.Gender,
            CurrentMode = user.CurrentMode,
            DriverVerified = user.DriverVerified == true,
            CreatedAt = user.CreatedAt,
            ProfileImageUrl = user.ProfileImageUrl,

            EmailVerified = user.EmailConfirmed == true,
            PhoneVerified = user.PhoneNumberConfirmed == true,

            EmergencyContactCount = contactCount,

            DriverEligibility = eligibility,


            ProfileCompletion = new ProfileCompletionDto
            {
                Percentage = percentage,
                MissingFields = missing
            }
        };
    }



    public Task<string?> GetModeAsync(int userId) =>
        _customDbContext.Users.AsNoTracking()
            .Where(user => user.UserId == userId)
            .Select(user => user.CurrentMode)
            .SingleOrDefaultAsync();

    public async Task<ModeChangeResult> ChangeModeAsync(int userId, string mode)
    {
        var selected = mode.Trim().ToUpperInvariant() switch
        {
            "RIDER" => "Rider",
            "DRIVER" => "Driver",
            _ => null
        };
        if (selected == null)
            return ModeChangeResult.InvalidMode;

        await using var transaction = await _customDbContext.Database.BeginTransactionAsync();
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireResourcesAsync(_customDbContext,
            [(fyp_Humrah.Infrastructure.HumrahWriteCoordinator.ResourceKind.User, userId)]);
        if (!await LockProfileOwnerAsync(userId))
            return ModeChangeResult.UserNotFound;

        var user = await _customDbContext.Users.SingleAsync(row => row.UserId == userId);
        // Dobara wahi mode select karna active ride mein bhi safe hai.
        if (string.Equals(user.CurrentMode, selected, StringComparison.OrdinalIgnoreCase))
            return ModeChangeResult.Updated;

        var startedRides = _customDbContext.RideShares.Where(ride => ride.RideStatus == "InProgress");
        bool driving = await startedRides.AnyAsync(ride => ride.DriverUserId == userId);
        bool travelling = await _customDbContext.RideBookings.AnyAsync(booking =>
            booking.RiderUserId == userId &&
            (booking.BookingStatus == "Confirmed" || booking.BookingStatus == "Arrived" ||
                booking.BookingStatus == "PickedUp") &&
            startedRides.Any(ride => ride.RideShareId == booking.RideShareId));

        if (driving || travelling)
            return ModeChangeResult.ActiveJourney;

        // Sirf account ka mode badalta hai. Commitments aur verification waise hi rehte hain.
        user.CurrentMode = selected;
        await _customDbContext.SaveChangesAsync();
        await transaction.CommitAsync();
        return ModeChangeResult.Updated;
    }

    public async Task<bool> UpdatePersonalInfoAsync(
        int userId,
        UpdatePersonalInfoDto request)
    {
        var user = await _customDbContext.Users
            .FirstOrDefaultAsync(u => u.UserId == userId);

        if (user == null)
            return false;

        user.FullName = request.FullName.Trim();

        user.Gender = string.IsNullOrWhiteSpace(request.Gender)
            ? null
            : request.Gender.Trim();

        await _customDbContext.SaveChangesAsync();

        return true;
    }

    public async Task<List<EmergencyContactDto>> GetEmergencyContactsAsync(int userId)
    {
        return await _customDbContext.EmergencyContacts
            .AsNoTracking()
            .Where(c =>
                c.UserId == userId &&
                c.IsActive == true)
            .OrderByDescending(c => c.IsPrimary)
            .ThenBy(c => c.ContactId)
            .Select(c => new EmergencyContactDto
            {
                ContactId = c.ContactId,
                ContactName = c.ContactName,
                PhoneNumber = c.PhoneNumber,
                Relationship = c.Relationship,
                IsPrimary = c.IsPrimary
            })
            .ToListAsync();
    }

    public async Task<AddEmergencyContactResult>
        AddEmergencyContactAsync(
            int userId,
            AddEmergencyContactDto request)
    {
        await using var transaction = await _customDbContext.Database.BeginTransactionAsync();
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireResourcesAsync(_customDbContext,
            [(fyp_Humrah.Infrastructure.HumrahWriteCoordinator.ResourceKind.User, userId)]);
        // Check logged-in user
        bool userExists = await LockProfileOwnerAsync(userId);

        if (!userExists)
            return new(null, "UserNotFound");

        string phone = SignupBusinessLogic.NormalizePhone(request.PhoneNumber)!;
        var activePhones = await _customDbContext.EmergencyContacts
            .Where(c => c.UserId == userId && c.IsActive == true)
            .Select(c => c.PhoneNumber)
            .ToListAsync();

        if (activePhones.Count >= SignupBusinessLogic.MaximumEmergencyContacts)
            return new(null, "ContactLimitReached");

        // Purane numbers ko isi normalizer se compare karo. Unhein rewrite nahi karna.
        if (activePhones.Any(existing => SignupBusinessLogic.NormalizePhone(existing) == phone))
            return new(null, "DuplicatePhone");

        // Check whether this is the first contact
        bool hasActiveContact = activePhones.Count != 0;

        var contact = new EmergencyContact
        {
            UserId = userId,
            ContactName = request.ContactName.Trim(),
            PhoneNumber = phone,
            Relationship = request.Relationship.Trim(),
            IsPrimary = !hasActiveContact,
            IsActive = true
        };

        _customDbContext.EmergencyContacts.Add(contact);

        await _customDbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        return new(contact.ContactId);
    }

    public async Task<ContactChangeResult> UpdateEmergencyContactAsync(int userId, int contactId, AddEmergencyContactDto request)
    {
        await using var transaction = await _customDbContext.Database.BeginTransactionAsync();
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireResourcesAsync(_customDbContext,
            [(fyp_Humrah.Infrastructure.HumrahWriteCoordinator.ResourceKind.User, userId)]);
        if (!await LockProfileOwnerAsync(userId))
            return ContactChangeResult.NotFound;

        // 1. Find contact belonging to logged-in user
        var contact = await _customDbContext.EmergencyContacts
            .FirstOrDefaultAsync(c =>
                c.ContactId == contactId &&
                c.UserId == userId &&
                c.IsActive == true);

        if (contact == null)
            return ContactChangeResult.NotFound;

        string phone = SignupBusinessLogic.NormalizePhone(request.PhoneNumber)!;

        // 2. Check duplicate phone
        var otherPhones = await _customDbContext.EmergencyContacts
            .Where(c => c.UserId == userId && c.ContactId != contactId && c.IsActive == true)
            .Select(c => c.PhoneNumber)
            .ToListAsync();

        if (otherPhones.Any(existing => SignupBusinessLogic.NormalizePhone(existing) == phone))
            return ContactChangeResult.DuplicatePhone;

        // 3. Update details
        contact.ContactName = request.ContactName.Trim();
        contact.PhoneNumber = phone;
        contact.Relationship = request.Relationship.Trim();

        // 4. Save changes
        await _customDbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        return ContactChangeResult.Success;
    }

    public async Task<ContactChangeResult> DeleteEmergencyContactAsync(int userId, int contactId)
    {
        await using var transaction = await _customDbContext.Database.BeginTransactionAsync();
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireResourcesAsync(_customDbContext,
            [(fyp_Humrah.Infrastructure.HumrahWriteCoordinator.ResourceKind.User, userId)]);
        if (!await LockProfileOwnerAsync(userId))
            return ContactChangeResult.NotFound;

        // 1. Get current user's active contacts
        var contacts = await _customDbContext.EmergencyContacts
            .Where(c =>
                c.UserId == userId &&
                c.IsActive == true)
            .OrderBy(c => c.ContactId)
            .ToListAsync();

        // 2. Find contact to remove
        var contact = contacts.FirstOrDefault(
            c => c.ContactId == contactId);

        if (contact == null)
            return ContactChangeResult.NotFound;

        // 3. Protect last emergency contact
        if (contacts.Count <= 1)
            return ContactChangeResult.LastContact;

        // 4. Soft delete
        contact.IsActive = false;
        contact.IsPrimary = false;

        // 5. Keep exactly one primary
        var remaining = contacts
            .Where(c => c.ContactId != contactId)
            .ToList();

        var primary = remaining
            .FirstOrDefault(c => c.IsPrimary == true)
            ?? remaining[0];

        foreach (var item in remaining)
        {
            item.IsPrimary =
                item.ContactId == primary.ContactId;
        }

        // 6. Save
        await _customDbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        return ContactChangeResult.Success;
    }


    public async Task<ContactChangeResult> SetPrimaryEmergencyContactAsync(int userId, int contactId)
    {
        await using var transaction = await _customDbContext.Database.BeginTransactionAsync();
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireResourcesAsync(_customDbContext,
            [(fyp_Humrah.Infrastructure.HumrahWriteCoordinator.ResourceKind.User, userId)]);
        if (!await LockProfileOwnerAsync(userId))
            return ContactChangeResult.NotFound;

        // 1. Get all active contacts
        var contacts = await _customDbContext.EmergencyContacts
            .Where(c =>
                c.UserId == userId &&
                c.IsActive == true)
            .ToListAsync();

        // 2. Check ownership and existence
        if (!contacts.Any(c => c.ContactId == contactId))
            return ContactChangeResult.NotFound;

        // 3. Set selected contact primary
        foreach (var contact in contacts)
        {
            contact.IsPrimary =
                contact.ContactId == contactId;
        }

        // 4. Save
        await _customDbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        return ContactChangeResult.Success;
    }

    private async Task<bool> LockProfileOwnerAsync(int userId)
    {
        // Aik user ki profile writes ko SQL transaction ke andar bari bari chalao.
        // Contact aur preference checks lock ke baad hi karni hain.
        return await AccountWriteLock.AcquireAsync(_customDbContext, userId);
    }

    public async Task<EmailUpdateResult> UpdateEmailAsync(
        int userId,
        UpdateEmailDto request)
    {
        // 1. Logged-in user find karo
        var user = await _userManager.FindByIdAsync(
            userId.ToString());

        if (user == null)
            return EmailUpdateResult.UserNotFound;

        // 2. Current password verify karo
        bool passwordValid = await _userManager
            .CheckPasswordAsync(user, request.CurrentPassword);

        if (!passwordValid)
            return EmailUpdateResult.WrongPassword;

        // 3. New email clean karo
        string newEmail = request.NewEmail.Trim();

        // 4. Same email reject karo
        if (string.Equals(
            user.Email,
            newEmail,
            StringComparison.OrdinalIgnoreCase))
        {
            return EmailUpdateResult.SameEmail;
        }

        // 5. Normalized email generate karo
        string? normalizedEmail =
            _userManager.NormalizeEmail(newEmail);

        // 6. Duplicate email check karo
        bool emailExists = await _customDbContext.Users
            .AsNoTracking()
            .AnyAsync(u =>
                u.UserId != userId &&
                u.NormalizedEmail == normalizedEmail);

        if (emailExists)
            return EmailUpdateResult.EmailAlreadyUsed;

        // 7. New email set karo
        user.Email = newEmail;

        // 8. FYP demo: hardcoded verification
        user.EmailConfirmed = true;

        // 9. Security stamp change karo
        user.SecurityStamp = Guid.NewGuid().ToString("N");

        // 10. Identity ke through database update karo
        // NormalizedEmail automatically update hoga
        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                Console.WriteLine(
                    $"Email Update Error: {error.Code} - {error.Description}");
            }

            if (result.Errors.Any(e =>
                e.Code == "DuplicateEmail"))
            {
                return EmailUpdateResult.EmailAlreadyUsed;
            }

            return EmailUpdateResult.UpdateFailed;
        }

        // 11. Database se verification status confirm karo
        bool savedVerified = await _customDbContext.Users
            .AsNoTracking()
            .Where(u => u.UserId == userId)
            .Select(u => u.EmailConfirmed)
            .FirstOrDefaultAsync();

        if (!savedVerified)
            return EmailUpdateResult.UpdateFailed;

        return EmailUpdateResult.Updated;
    }





    public async Task<PhoneUpdateResult> UpdatePhoneNumberAsync(
        int userId,
        UpdatePhoneNumberDto request)
    {
        // 1. Logged-in user find karo
        var user = await _userManager.FindByIdAsync(
            userId.ToString());

        if (user == null)
            return PhoneUpdateResult.UserNotFound;

        // 2. Current password verify karo
        bool passwordValid = await _userManager
            .CheckPasswordAsync(user, request.CurrentPassword);

        if (!passwordValid)
            return PhoneUpdateResult.WrongPassword;

        // 3. New phone clean karo
        string localPhone = request.NewPhoneNumber.Trim();
        string newPhone = SignupBusinessLogic.NormalizePhone(localPhone)!;

        // 4. Same phone reject karo
        if (SignupBusinessLogic.NormalizePhone(user.PhoneNumber) == newPhone)
            return PhoneUpdateResult.SamePhone;

        // 5. Duplicate phone check karo
        bool phoneExists = await _customDbContext.Users
            .AsNoTracking()
            .AnyAsync(u =>
                u.UserId != userId &&
                (u.PhoneNumber == newPhone || u.PhoneNumber == localPhone));

        if (phoneExists)
            return PhoneUpdateResult.PhoneAlreadyUsed;

        // 6. New phone assign karo
        user.PhoneNumber = newPhone;

        // 7. FYP demo: hardcoded verified
        user.PhoneNumberConfirmed = true;

        // 8. Security stamp change karo
        user.SecurityStamp = Guid.NewGuid().ToString("N");

        // 9. Phone aur verification ek saath update karo
        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                Console.WriteLine(
                    $"Phone Update Error: {error.Code} - {error.Description}");
            }

            return PhoneUpdateResult.UpdateFailed;
        }

        // 10. Database se verification confirm karo
        bool savedVerified = await _customDbContext.Users
            .AsNoTracking()
            .Where(u => u.UserId == userId)
            .Select(u => u.PhoneNumberConfirmed)
            .FirstOrDefaultAsync();

        if (!savedVerified)
            return PhoneUpdateResult.UpdateFailed;

        return PhoneUpdateResult.Updated;
    }


    public async Task<EmailUpdateResult> AddEmailAsync(
        int userId,
        UpdateEmailDto request)
    {
        // 1. Logged-in user find karo
        var user = await _userManager.FindByIdAsync(
            userId.ToString());

        if (user == null)
            return EmailUpdateResult.UserNotFound;

        // 2. Email already present ho to Add allow nahi
        if (!string.IsNullOrWhiteSpace(user.Email))
            return EmailUpdateResult.EmailAlreadyPresent;

        // 3. Current password verify karo
        bool passwordValid = await _userManager
            .CheckPasswordAsync(user, request.CurrentPassword);

        if (!passwordValid)
            return EmailUpdateResult.WrongPassword;

        // 4. Email clean karo
        string email = request.NewEmail.Trim();

        // 5. Normalized email generate karo
        string? normalizedEmail =
            _userManager.NormalizeEmail(email);

        // 6. Duplicate email check karo
        bool emailExists = await _customDbContext.Users
            .AsNoTracking()
            .AnyAsync(u =>
                u.UserId != userId &&
                u.NormalizedEmail == normalizedEmail);

        if (emailExists)
            return EmailUpdateResult.EmailAlreadyUsed;

        // 7. New email assign karo
        user.Email = email;

        // 8. FYP demo: automatically verified
        user.EmailConfirmed = true;

        // 9. Security stamp update karo
        user.SecurityStamp = Guid.NewGuid().ToString("N");

        // 10. Email aur verification ek saath save karo
        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                Console.WriteLine(
                    $"Add Email Error: {error.Code} - {error.Description}");
            }

            if (result.Errors.Any(e =>
                e.Code == "DuplicateEmail"))
            {
                return EmailUpdateResult.EmailAlreadyUsed;
            }

            return EmailUpdateResult.UpdateFailed;
        }

        // 11. Confirm karo ke DB mein verified save hua
        bool savedVerified = await _customDbContext.Users
            .AsNoTracking()
            .Where(u => u.UserId == userId)
            .Select(u => u.EmailConfirmed)
            .FirstOrDefaultAsync();

        if (!savedVerified)
            return EmailUpdateResult.UpdateFailed;

        return EmailUpdateResult.Updated;
    }



    public async Task<PhoneUpdateResult> AddPhoneNumberAsync(
        int userId,
        UpdatePhoneNumberDto request)
    {
        // 1. Logged-in user find karo
        var user = await _userManager.FindByIdAsync(
            userId.ToString());

        if (user == null)
            return PhoneUpdateResult.UserNotFound;

        // 2. Phone already present ho to Add reject karo
        if (!string.IsNullOrWhiteSpace(user.PhoneNumber))
            return PhoneUpdateResult.PhoneAlreadyPresent;

        // 3. Current password verify karo
        bool passwordValid = await _userManager
            .CheckPasswordAsync(user, request.CurrentPassword);

        if (!passwordValid)
            return PhoneUpdateResult.WrongPassword;

        // 4. New phone clean karo
        string localPhone = request.NewPhoneNumber.Trim();
        string phone = SignupBusinessLogic.NormalizePhone(localPhone)!;

        // 5. Duplicate phone check karo
        bool phoneExists = await _customDbContext.Users
            .AsNoTracking()
            .AnyAsync(u =>
                u.UserId != userId &&
                (u.PhoneNumber == phone || u.PhoneNumber == localPhone));

        if (phoneExists)
            return PhoneUpdateResult.PhoneAlreadyUsed;

        // 6. New phone assign karo
        user.PhoneNumber = phone;

        // 7. FYP demo: automatically verified
        user.PhoneNumberConfirmed = true;

        // 8. Security stamp update karo
        user.SecurityStamp = Guid.NewGuid().ToString("N");

        // 9. Phone aur verification ek saath save karo
        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                Console.WriteLine(
                    $"Add Phone Error: {error.Code} - {error.Description}");
            }

            return PhoneUpdateResult.UpdateFailed;
        }

        // 10. SQL Server se verification status check karo
        bool savedVerified = await _customDbContext.Users
            .AsNoTracking()
            .Where(u => u.UserId == userId)
            .Select(u => u.PhoneNumberConfirmed)
            .FirstOrDefaultAsync();

        if (!savedVerified)
            return PhoneUpdateResult.UpdateFailed;

        return PhoneUpdateResult.Updated;
    }

    public async Task<PasswordChangeResult> ChangePasswordAsync(int userId, ChangePasswordDto request)
    {
        // 1. Logged-in user database se find karo
        var user = await _userManager.FindByIdAsync(
            userId.ToString());

        if (user == null)
            return PasswordChangeResult.UserNotFound;

        // 2. Identity se password change karo
        // Ye current password aur new password policy
        // dono ko automatically validate karta hai
        var result = _sessions?.Enabled == true
            ? await _sessions.ChangePasswordAsync(userId, request.CurrentPassword, request.NewPassword)
            : await _userManager.ChangePasswordAsync(
            user,
            request.CurrentPassword,
            request.NewPassword);

        // 3. Agar password successfully change ho gaya
        if (result.Succeeded)
            return PasswordChangeResult.Success;

        // 4. Check karo current password galat hai?
        if (result.Errors.Any(e =>
            e.Code == "PasswordMismatch"))
        {
            return PasswordChangeResult.WrongCurrentPassword;
        }

        // 5. Check karo new password policy follow karta hai?
        if (result.Errors.Any(e =>
            e.Code.StartsWith("Password",
                StringComparison.Ordinal)))
        {
            return PasswordChangeResult.WeakPassword;
        }

        // 6. Other Identity failure
        return PasswordChangeResult.UpdateFailed;
    }

    public async Task<ProfilePhotoUploadResult> UploadProfilePhotoAsync(
        int userId,
        IFormFile? image)
    {
        // Step 1: File empty ya missing na ho
        if (image == null || image.Length < 8)
            return ProfilePhotoUploadResult.InvalidFile;

        // Step 2: Profile image maximum 2 MB
        if (image.Length > 2 * 1024 * 1024)
            return ProfilePhotoUploadResult.FileTooLarge;

        // Step 3: Logged-in user retrieve karo
        var user = await _customDbContext.Users
            .FirstOrDefaultAsync(u => u.UserId == userId);

        if (user == null)
            return ProfilePhotoUploadResult.UserNotFound;

        // Step 4: Purani photo ka filename save karo
        string? oldPhoto = user.ProfileImageUrl;

        string newPhoto;

        // Step 5: Existing storage service se image save karo
        try
        {
            newPhoto = await _fileStorage
                .SaveProfilePhotoAsync(image);
        }
        catch (ArgumentException)
        {
            return ProfilePhotoUploadResult.InvalidFile;
        }

        // Step 6: Database mein new filename assign karo
        user.ProfileImageUrl = newPhoto;

        try
        {
            await _customDbContext.SaveChangesAsync();
        }
        catch
        {
            // Database fail ho to new image cleanup karo
            try
            {
                await _fileStorage.DeleteProfilePhotoAsync(newPhoto);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }

            throw;
        }

        // Step 7: Database successful hone ke baad
        // purani image delete karo
        if (!string.IsNullOrWhiteSpace(oldPhoto)
            && oldPhoto != newPhoto)
        {
            try
            {
                await _fileStorage.DeleteProfilePhotoAsync(oldPhoto);
            }
            catch (ArgumentException) { }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        return ProfilePhotoUploadResult.Success;
    }

    public async Task<ProfilePhotoFile?> GetProfilePhotoAsync(
        int userId)
    {
        // Step 1: User ka stored filename retrieve karo
        string? fileName = await _customDbContext.Users
            .AsNoTracking()
            .Where(u => u.UserId == userId)
            .Select(u => u.ProfileImageUrl)
            .FirstOrDefaultAsync();

        // Step 2: User ne photo upload nahi ki
        if (string.IsNullOrWhiteSpace(fileName))
            return null;

        // Step 3: Private storage se image read karo
        var photo = await _fileStorage
            .ReadProfilePhotoAsync(fileName);

        if (photo == null)
            return null;

        // Step 4: Bytes aur content type return karo
        return new ProfilePhotoFile(
            photo.Value.Content,
            photo.Value.ContentType);
    }


    public async Task<List<RiderPreferenceDto>>
        GetRiderPreferencesAsync(int userId)
    {
        // 1. Allowed Rider preference codes lo
        var allowedCodes = RiderPreferenceCatalog.AllowedCodes;

        // 2. Master Preference table se definitions lo
        var options = await _customDbContext.Preferences
            .AsNoTracking()
            .Where(p =>
                p.CreatedByUserId == null &&
                p.PreferenceCode != null &&
                allowedCodes.Contains(p.PreferenceCode))
            .OrderBy(p => p.PreferenceId)
            .ToListAsync();

        // 3. Allowed preference IDs lo
        var optionIds = options
            .Select(p => p.PreferenceId)
            .ToList();

        // 4. Sirf logged-in user ki Rider selections lo
        var saved = await _customDbContext.UserPreferences
            .AsNoTracking()
            .Where(up =>
                up.UserId == userId &&
                optionIds.Contains(up.PreferenceId))
            .ToListAsync();

        // 5. Saved values ko lookup mein convert karo
        var savedLookup = saved.ToDictionary(
            up => up.PreferenceId);

        // 6. Available options aur saved values combine karo
        var result = options.Select(option =>
        {
            savedLookup.TryGetValue(
                option.PreferenceId,
                out var selected);

            return new RiderPreferenceDto
            {
                PreferenceId = option.PreferenceId,
                PreferenceCode = option.PreferenceCode,
                PreferenceName = option.PreferenceName,
                ValueType = option.ValueType,
                BooleanValue = selected?.BooleanValue,
                NumberValue = selected?.NumberValue
            };
        }).ToList();

        return result;
    }



    public async Task<RiderPreferenceResult>
        SaveRiderPreferencesAsync(
            int userId,
            SaveRiderPreferencesDto request)
    {
        // 1. Request list missing na ho
        if (request.Preferences == null)
            return RiderPreferenceResult.InvalidPreference;

        // 2. Database mein user exist karta hai?
        await using var transaction = await _customDbContext.Database.BeginTransactionAsync();
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireResourcesAsync(_customDbContext,
            [(fyp_Humrah.Infrastructure.HumrahWriteCoordinator.ResourceKind.User, userId)]);
        bool userExists = await LockProfileOwnerAsync(userId);

        if (!userExists)
            return RiderPreferenceResult.UserNotFound;

        // 3. Allowed Rider codes retrieve karo
        var allowedCodes = RiderPreferenceCatalog.AllowedCodes;

        // 4. Master table se matching definitions lo
        var definitions = await _customDbContext.Preferences
            .AsNoTracking()
            .Where(p =>
                p.CreatedByUserId == null &&
                p.PreferenceCode != null &&
                allowedCodes.Contains(p.PreferenceCode))
            .ToListAsync();

        // 5. Definitions ko ID ke through lookup karo
        var allowed = definitions.ToDictionary(
            p => p.PreferenceId);

        // 6. Same preference ID dobara na aaye
        bool hasDuplicates = request.Preferences
            .GroupBy(p => p.PreferenceId)
            .Any(g => g.Count() > 1);

        if (hasDuplicates)
            return RiderPreferenceResult.InvalidPreference;

        // 7. Har submitted preference validate karo
        foreach (var item in request.Preferences)
        {
            // Preference master table mein allowed honi chahiye
            if (!allowed.TryGetValue(
                item.PreferenceId,
                out var definition))
            {
                return RiderPreferenceResult.InvalidPreference;
            }

            string valueType =
                definition.ValueType?.Trim() ?? "";

            // Boolean preference ka sirf BooleanValue hona chahiye
            if (valueType.Equals(
                "Boolean",
                StringComparison.OrdinalIgnoreCase))
            {
                if (!item.BooleanValue.HasValue ||
                    item.NumberValue.HasValue)
                {
                    return RiderPreferenceResult.InvalidPreference;
                }
            }
            // Numeric preference ka sirf NumberValue hona chahiye
            else if (valueType.Equals(
                "Number",
                StringComparison.OrdinalIgnoreCase))
            {
                if (!item.NumberValue.HasValue ||
                    item.BooleanValue.HasValue ||
                    item.NumberValue.Value < 0)
                {
                    return RiderPreferenceResult.InvalidPreference;
                }
            }
            else
            {
                // Unsupported ValueType reject karo
                return RiderPreferenceResult.InvalidPreference;
            }
        }

        // 8. Sirf Rider scope ki existing entries lo
        var riderIds = allowed.Keys.ToList();

        var existing = await _customDbContext.UserPreferences
            .Where(up =>
                up.UserId == userId &&
                riderIds.Contains(up.PreferenceId))
            .ToListAsync();

        // 9. Request ki values dictionary mein rakho
        var requested = request.Preferences.ToDictionary(
            p => p.PreferenceId);

        // 10. Existing selections update ya remove karo
        foreach (var row in existing)
        {
            if (requested.TryGetValue(
                row.PreferenceId, out var value))
            {
                row.BooleanValue = value.BooleanValue;
                row.NumberValue = value.NumberValue;
            }
            else
            {
                // Jo option request mein nahi, uski selection hatao
                _customDbContext.UserPreferences.Remove(row);
            }
        }

        // 11. Existing IDs ka set banao
        var existingIds = existing
            .Select(p => p.PreferenceId)
            .ToHashSet();

        // 12. New user preferences add karo
        foreach (var item in request.Preferences)
        {
            if (existingIds.Contains(item.PreferenceId))
                continue;

            _customDbContext.UserPreferences.Add(
                new UserPreference
                {
                    UserId = userId,
                    PreferenceId = item.PreferenceId,
                    BooleanValue = item.BooleanValue,
                    NumberValue = item.NumberValue
                });
        }

        // 13. Saari changes database mein save karo
        await _customDbContext.SaveChangesAsync();

        await transaction.CommitAsync();
        return RiderPreferenceResult.Success;
    }

    public async Task<List<DriverPreferenceDto>>
        GetDriverPreferencesAsync(int userId)
    {
        // 1. Driver ke allowed preference codes
        var allowedCodes = DriverPreferenceCatalog.AllowedCodes;

        // 2. Master table se allowed options lo
        var options = await _customDbContext.Preferences
            .AsNoTracking()
            .Where(p =>
                p.CreatedByUserId == null &&
                p.PreferenceCode != null &&
                allowedCodes.Contains(p.PreferenceCode))
            .OrderBy(p => p.PreferenceId)
            .ToListAsync();

        // 3. Allowed preference IDs
        var ids = options
            .Select(p => p.PreferenceId)
            .ToList();

        // 4. Current user ki saved values lo
        var saved = await _customDbContext.UserPreferences
            .AsNoTracking()
            .Where(up =>
                up.UserId == userId &&
                ids.Contains(up.PreferenceId))
            .ToDictionaryAsync(up => up.PreferenceId);

        // 5. Available options aur saved values combine karo
        return options.Select(option =>
        {
            saved.TryGetValue(
                option.PreferenceId, out var selected);

            return new DriverPreferenceDto
            {
                PreferenceId = option.PreferenceId,
                PreferenceCode = option.PreferenceCode,
                PreferenceName = option.PreferenceName,
                ValueType = option.ValueType,
                BooleanValue = selected?.BooleanValue,
                NumberValue = selected?.NumberValue
            };
        }).ToList();
    }

    public async Task<DriverPreferenceResult>
        SaveDriverPreferencesAsync(
            int userId,
            SaveDriverPreferencesDto request)
    {
        // 1. Request valid honi chahiye
        if (request.Preferences == null)
            return DriverPreferenceResult.InvalidPreference;

        // 2. User database mein exist karta hai?
        await using var transaction = await _customDbContext.Database.BeginTransactionAsync();
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireResourcesAsync(_customDbContext,
            [(fyp_Humrah.Infrastructure.HumrahWriteCoordinator.ResourceKind.User, userId)]);
        bool userExists = await LockProfileOwnerAsync(userId);

        if (!userExists)
            return DriverPreferenceResult.UserNotFound;

        // 3. Sirf allowed Driver preferences retrieve karo
        var allowedCodes = DriverPreferenceCatalog.AllowedCodes;

        var definitions = await _customDbContext.Preferences
            .AsNoTracking()
            .Where(p =>
                p.CreatedByUserId == null &&
                p.PreferenceCode != null &&
                allowedCodes.Contains(p.PreferenceCode))
            .ToListAsync();

        var allowed = definitions.ToDictionary(
            p => p.PreferenceId);

        // 4. Duplicate preference IDs reject karo
        bool duplicates = request.Preferences
            .GroupBy(p => p.PreferenceId)
            .Any(g => g.Count() > 1);

        if (duplicates)
            return DriverPreferenceResult.InvalidPreference;

        // 5. Submitted preference values validate karo
        foreach (var item in request.Preferences)
        {
            if (!allowed.TryGetValue(
                item.PreferenceId, out var definition))
            {
                return DriverPreferenceResult.InvalidPreference;
            }

            string type = definition.ValueType?.Trim() ?? "";

            if (type.Equals(
                "Boolean", StringComparison.OrdinalIgnoreCase))
            {
                // Boolean ke liye NumberValue allowed nahi
                if (!item.BooleanValue.HasValue ||
                    item.NumberValue.HasValue)
                    return DriverPreferenceResult.InvalidPreference;
            }
            else if (type.Equals(
                "Number", StringComparison.OrdinalIgnoreCase))
            {
                // Number ke liye BooleanValue allowed nahi
                if (!item.NumberValue.HasValue ||
                    item.BooleanValue.HasValue ||
                    item.NumberValue.Value < 0)
                    return DriverPreferenceResult.InvalidPreference;
            }
            else
            {
                return DriverPreferenceResult.InvalidPreference;
            }
        }

        // 6. User ki existing Driver preferences lo
        var driverIds = allowed.Keys.ToList();

        var existing = await _customDbContext.UserPreferences
            .Where(up =>
                up.UserId == userId &&
                driverIds.Contains(up.PreferenceId))
            .ToListAsync();

        // 7. Request ko dictionary mein convert karo
        var requested = request.Preferences
            .ToDictionary(p => p.PreferenceId);

        // 8. Existing records update ya remove karo
        foreach (var row in existing)
        {
            if (requested.TryGetValue(
                row.PreferenceId, out var value))
            {
                row.BooleanValue = value.BooleanValue;
                row.NumberValue = value.NumberValue;
            }
            else
            {
                // Request mein missing preference remove karo
                _customDbContext.UserPreferences.Remove(row);
            }
        }

        // 9. Pehle se saved IDs collect karo
        var existingIds = existing
            .Select(p => p.PreferenceId)
            .ToHashSet();

        // 10. Nayi preferences add karo
        foreach (var item in request.Preferences)
        {
            if (existingIds.Contains(item.PreferenceId))
                continue;

            _customDbContext.UserPreferences.Add(
                new UserPreference
                {
                    UserId = userId,
                    PreferenceId = item.PreferenceId,
                    BooleanValue = item.BooleanValue,
                    NumberValue = item.NumberValue
                });
        }

        // 11. Saari changes save karo
        await _customDbContext.SaveChangesAsync();

        await transaction.CommitAsync();
        return DriverPreferenceResult.Success;
    }
    public async Task<List<DriverPreferenceDto>>
        GetDriverJourneyPreferencesAsync(int userId)
    {
        // Dono modes mein wohi common profile definitions use hoti hain.
        // Saved values initial selection hain, journey profile ko update nahi karti.
        var preferences = await GetDriverPreferencesAsync(userId);

        return preferences.Where(p =>
            p.ValueType == "Boolean" &&
            JourneyPreferenceCatalog.AllowedCodes.Contains(p.PreferenceCode)
        ).ToList();
    }
}
