
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using fyp_Humrah.Models.Identity;
using fyp_Humrah.DTOs.Authentication;
using fyp_humrah.Data;
using fyp_humrah.BusinessLogic.Authentication;

namespace fyp_Humrah.Services.Authentication.Login;

public class LoginService : ILoginService
{
    private readonly UserManager<HumrahIdentityUser> _userManager;
    private readonly SignInManager<HumrahIdentityUser> _signInManager;
    private readonly HumrahIdentityDbContext _db;

    public LoginService(
        UserManager<HumrahIdentityUser> userManager,
        SignInManager<HumrahIdentityUser> signInManager,
        HumrahIdentityDbContext db)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _db = db;
    }

    public async Task<LoginResult> LoginAsync(
        LoginRequestDto request)
    {
        string identifier = request.Identifier.Trim();

        HumrahIdentityUser? user;

        if (identifier.Contains('@'))
        {
            user = await _userManager.FindByEmailAsync(identifier);
        }
        else
        {
            string? phone =
                SignupBusinessLogic.NormalizePhone(identifier);

            if (phone == null)
                return new LoginResult(SignInResult.Failed);

            user = await _db.Users
                .SingleOrDefaultAsync(u => u.PhoneNumber == phone);

            // Purane profile updates local format mein save hue thay.
            if (user == null)
            {
                string localPhone = "0" + phone[3..];
                user = await _db.Users
                    .SingleOrDefaultAsync(u => u.PhoneNumber == localPhone);
            }
        }

        if (user == null)
            return new LoginResult(SignInResult.Failed);

        var result = await _signInManager.CheckPasswordSignInAsync(
            user,
            request.Password,
            lockoutOnFailure: true
        );

        if (!result.Succeeded)
            return new LoginResult(result);

        return new LoginResult(
            SignInResult.Success,
            user.Id
        );
    }

}
