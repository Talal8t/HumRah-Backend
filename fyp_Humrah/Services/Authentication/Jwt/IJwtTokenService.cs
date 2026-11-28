namespace fyp_Humrah.Services.Authentication.Jwt
{
    public interface IJwtTokenService
    {
        string GenerateToken(int userId);
        string GenerateToken(int userId, Guid sessionId);
        string GenerateToken(int userId, Guid sessionId, DateTime expiresAt);

    }
}
