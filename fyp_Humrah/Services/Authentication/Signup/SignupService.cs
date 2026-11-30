using fyp_humrah.BusinessLogic.Authentication;
using fyp_humrah.Data;
using fyp_Humrah.Data.IdentityEntities;
using fyp_Humrah.DTOs.Authentication;
using fyp_Humrah.Models.Identity;
using fyp_Humrah.Services.Authentication.Signup;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace fyp_humrah.Services.Authentication.Signup;

public class SignupService : ISignupService
{
    private readonly UserManager<HumrahIdentityUser> _userManager;
    private readonly HumrahIdentityDbContext _db;
    //usermanager is service of identity framework
    //HumrahIdentityDbContext is for storing data 
    public SignupService(
        UserManager<HumrahIdentityUser> userManager,
        HumrahIdentityDbContext db)
    {
        _userManager = userManager;
        _db = db;
    }

    public async Task<SignupResult> SignupAsync(
        SignupRequestDto request)
    {

        var validation = SignupBusinessLogic.Validate(request);

        if (!validation.Succeeded)
            return new SignupResult(validation);
        //account dublicate checking

        string? email = string.IsNullOrWhiteSpace(request.EmailAddress)
            ? null
            : request.EmailAddress.Trim();

        string? phone = SignupBusinessLogic.NormalizePhone(
            request.PhoneNumber
        );

        if (email != null &&
            await _userManager.FindByEmailAsync(email) != null)
        {
            return new SignupResult(IdentityResult.Failed(new IdentityError
            {
                Code = "DuplicateEmail",
                Description = "Email is already registered."
            }));
        }

        if (phone != null &&
            await _db.Users.AnyAsync(u => u.PhoneNumber == phone ||
                u.PhoneNumber == "0" + phone.Substring(3)))
        {
            return new SignupResult(IdentityResult.Failed(new IdentityError
            {
                Code = "DuplicatePhone",
                Description = "Phone number is already registered."
            }));
        }

        // Transaction code yahan aayega
        //purpose of transaction is to implement full or null e.g ya tu user signup complete krega ya nahi 

        await using var transaction =await _db.Database.BeginTransactionAsync();
        // Duplicate email aur phone ko unique indexes rokty hain. User aur contacts aik transaction mein save hotay hain.

        try
        {

            var user = new HumrahIdentityUser
            {
                UserName = $"humrah_{Guid.NewGuid():N}",

                Email = email,
                PhoneNumber = phone,

                // FYP offline demo confirmation
                EmailConfirmed = !string.IsNullOrWhiteSpace(email),
                PhoneNumberConfirmed = !string.IsNullOrWhiteSpace(phone),

                FullName = request.FullName.Trim(),
                Gender = request.Gender.Trim(),
                CreatedAt = DateTime.UtcNow,

                DriverVerified = false
            };


            var result = await _userManager.CreateAsync(
                user,
                request.Password
            );

            if (!result.Succeeded)
            {
                await transaction.RollbackAsync();
                return new SignupResult(result);
            }

            for (int i = 0; i < request.EmergencyContacts.Count; i++)
            {
                var contact = request.EmergencyContacts[i];

                _db.SignupEmergencyContacts.Add(
                    new SignupEmergencyContact
                    {
                        UserId = user.Id,
                        ContactName = contact.ContactName.Trim(),
                        PhoneNumber = SignupBusinessLogic.NormalizePhone(contact.PhoneNumber)!,
                        Relationship = contact.Relationship.Trim(),
                        IsPrimary = i == 0,//equal h if(i==0) isprimary=1;
                        IsActive = true
                    }
                );
            }

            await _db.SaveChangesAsync();

            await transaction.CommitAsync();

            return new SignupResult(IdentityResult.Success,user.Id);
        }

        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException sql &&
                  (sql.Number == 2601 || sql.Number == 2627))
        {
            await transaction.RollbackAsync();

            return new SignupResult(
                IdentityResult.Failed(new IdentityError
                {
                    Code = "DuplicateContact",
                    Description =
                        "Email or phone is already registered."
                })
            );
        }

        catch
        {
            await transaction.RollbackAsync();
            throw;
        }

    }

}
