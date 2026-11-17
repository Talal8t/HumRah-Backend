using fyp_humrah.Services.Authentication.Signup;
using fyp_Humrah.DTOs.Authentication;
using Microsoft.AspNetCore.Identity;

namespace fyp_Humrah.Services.Authentication.Signup
{
    public interface ISignupService
    {
        Task<SignupResult> SignupAsync(SignupRequestDto request);
    }
}
