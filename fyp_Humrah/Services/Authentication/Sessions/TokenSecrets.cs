using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
namespace fyp_Humrah.Services.Authentication.Sessions;
public static class TokenSecrets
{
    // 32 random bytes = 256 bits. Raw secret sirf client ko aik dafa milta hai.
    public static string Create()=>WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
    public static byte[]? Hash(string? secret)
    {
        if(secret==null || secret.Length!=43)return null;
        try
        {
            byte[] bytes=WebEncoders.Base64UrlDecode(secret);
            if(bytes.Length!=32 || WebEncoders.Base64UrlEncode(bytes)!=secret)return null;
            return SHA256.HashData(Encoding.UTF8.GetBytes(secret));
        }
        catch(FormatException){return null;}
    }
}
