using fyp_humrah.BusinessLogic.Authentication;
using fyp_Humrah.Models.Identity;
using Microsoft.AspNetCore.Identity;

namespace fyp_humrah.Services.Authentication.Signup;

public sealed class OptionalEmailUserValidator : UserValidator<HumrahIdentityUser>
{
    public OptionalEmailUserValidator(IdentityErrorDescriber errors) : base(errors) { }

    public override async Task<IdentityResult> ValidateAsync(
        UserManager<HumrahIdentityUser> manager, HumrahIdentityUser user)
    {
        var result = await base.ValidateAsync(manager, user);
        if (result.Succeeded || !string.IsNullOrWhiteSpace(user.Email) ||
            SignupBusinessLogic.NormalizePhone(user.PhoneNumber) is null)
            return result;

        // Phone-only account mein sirf missing email ka error hatana hai.
        // Identity ki username aur supplied email ki checks jaisi hain waisi rahengi.
        var missingEmailCode = Describer.InvalidEmail(user.Email).Code;
        var errors = result.Errors.Where(error => error.Code != missingEmailCode).ToArray();
        return errors.Length == 0 ? IdentityResult.Success : IdentityResult.Failed(errors);
    }
}
