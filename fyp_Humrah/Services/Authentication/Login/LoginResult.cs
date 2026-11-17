
using Microsoft.AspNetCore.Identity;

namespace fyp_Humrah.Services.Authentication.Login;

public sealed record LoginResult(
    SignInResult Result,
    int? UserId = null
);
