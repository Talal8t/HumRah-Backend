namespace fyp_Humrah.Services.Authentication.Jwt
{
    public interface IJwtTokenService
    {
        string GenerateToken(int userId);

    }
}
