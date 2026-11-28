using System.ComponentModel.DataAnnotations;
namespace fyp_Humrah.Services.Authentication.Sessions;
public class AuthCompletionOptions { public bool Enabled { get; set; } }
public class AuthSession
{
    public Guid SessionId { get; set; }
    public int UserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public string? DeviceLabel { get; set; }
    public DateTime? LastUsedAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? RevocationReason { get; set; }
}
public class AuthRefreshToken
{
    public long RefreshTokenId { get; set; }
    public Guid SessionId { get; set; }
    public byte[] TokenHash { get; set; }=[];
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? ConsumedAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public long? RotatedFromTokenId { get; set; }
}
public class PasswordRecovery
{
    public long RecoveryId { get; set; }
    public int UserId { get; set; }
    public byte[] CodeHash { get; set; }=[];
    public DateTime CreatedAt { get; set; }
    public DateTime? ConsumedAt { get; set; }
    public DateTime? RevokedAt { get; set; }
}
public class RefreshRequest { [Required,MaxLength(128)] public string RefreshToken { get; set; }=""; }
public class RecoverySetupRequest { [Required] public string CurrentPassword { get; set; }=""; }
public class RecoveryResetRequest
{
    [Required,MaxLength(128)] public string RecoveryCode { get; set; }="";
    [Required,MaxLength(256)] public string NewPassword { get; set; }="";
}
