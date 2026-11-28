using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;

namespace fyp_Humrah.Services.Authentication.Jwt
{
    public class JwtTokenService:IJwtTokenService
    {
        private readonly IConfiguration _configuration;

        public JwtTokenService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string GenerateToken(int userId) => Generate(userId,null);
        public string GenerateToken(int userId,Guid sessionId)=>Generate(userId,sessionId);
        public string GenerateToken(int userId,Guid sessionId,DateTime expiresAt)=>Generate(userId,sessionId,expiresAt);
        private string Generate(int userId,Guid? sessionId,DateTime? maximumExpiry=null)
        {
            string secretKey = _configuration["Jwt:Key"]//dev secret folder me save ki thi wahan se retrv krega
                ?? throw new InvalidOperationException(
                    "JWT secret key is missing."
                );

            byte[] keyBytes = Convert.FromBase64String(secretKey);//convert from 64 to actual length

            if (keyBytes.Length < 32)
                throw new InvalidOperationException(
                    "JWT signing key must be at least 32 bytes."
                );


            var securityKey = new SymmetricSecurityKey(keyBytes);//to reperesnt our key 

            var credentials = new SigningCredentials(
                securityKey,
                SecurityAlgorithms.HmacSha256//algo for digi signature
            );


            var claims = new[]
            {
    new Claim(
        JwtRegisteredClaimNames.Sub,//kis user ko represent krta h like id 
        userId.ToString()
    ),

    new Claim(
        JwtRegisteredClaimNames.Jti,//token identifier
        Guid.NewGuid().ToString()
    )
};


            int expiryMinutes =
                _configuration.GetValue<int>("Jwt:ExpiryMinutes");//token exp

            if (expiryMinutes <= 0)
                throw new InvalidOperationException(
                    "JWT expiry must be greater than zero."
                );

            var now = DateTime.UtcNow;

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(sessionId.HasValue ? claims.Append(new Claim("sid",sessionId.Value.ToString())) : claims),

                Issuer = _configuration["Jwt:Issuer"],
                Audience = _configuration["Jwt:Audience"],

                IssuedAt = now,
                NotBefore = now,
                Expires = maximumExpiry.HasValue && maximumExpiry.Value<now.AddMinutes(expiryMinutes) ? maximumExpiry.Value : now.AddMinutes(expiryMinutes),

                SigningCredentials = credentials
            };

            var tokenHandler = new JsonWebTokenHandler();

            return tokenHandler.CreateToken(tokenDescriptor);


        }

    }
}
