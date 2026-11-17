
using Microsoft.AspNetCore.Identity;

namespace fyp_humrah.Services.Authentication.Signup;

public sealed record SignupResult(
    IdentityResult IdentityResult,
    int? UserId = null
);
