
using fyp_Humrah.DTOs.Authentication;

namespace fyp_Humrah.Services.Authentication.Login;

public interface ILoginService
{
    Task<LoginResult> LoginAsync(
        LoginRequestDto request
    );
}
