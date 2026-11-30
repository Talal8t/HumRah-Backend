using System.Data;
using System.Security.Claims;
using fyp_humrah.Data;
using fyp_Humrah.Infrastructure;
using fyp_Humrah.Models.Identity;
using fyp_Humrah.Services.Authentication.Jwt;
using fyp_Humrah.Services.RideManagement.DriverRide;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
namespace fyp_Humrah.Services.Authentication.Sessions;

public class AuthSessionService
{
    private readonly HumrahIdentityDbContext _db;
    private readonly UserManager<HumrahIdentityUser> _users;
    private readonly IJwtTokenService _jwt;
    private readonly SessionConnections _connections;
    public bool Enabled { get; }
    private readonly TimeProvider _clock;
    private DateTime Now=>_clock.GetUtcNow().UtcDateTime;
    public AuthSessionService(HumrahIdentityDbContext db,UserManager<HumrahIdentityUser> users,IJwtTokenService jwt,
        IOptions<AuthCompletionOptions> options,SessionConnections connections,TimeProvider? clock=null)
    {_db=db;_users=users;_jwt=jwt;Enabled=options.Value.Enabled;_connections=connections;_clock=clock??TimeProvider.System;}
    private void RequireEnabled(){if(!Enabled)throw new RideOperationException(503,"Authentication completion awaits approved schema activation.");}
    private async Task<HumrahIdentityUser> FreshUserAsync(int id)
    {
        var user=await _users.FindByIdAsync(id.ToString())??throw new RideOperationException(401,"Authentication required.");
        await _db.Entry(user).ReloadAsync();return user;
    }
    private object Response(AuthSession session,string refresh)
    {
        // SQL datetime2 ka Kind unspecified hota hai; stored UTC ko local timezone na samajhna.
        var expires=DateTime.SpecifyKind(session.ExpiresAt,DateTimeKind.Utc);
        return new{userId=session.UserId,sessionId=session.SessionId,accessToken=_jwt.GenerateToken(session.UserId,session.SessionId,expires),refreshToken=refresh,tokenType="Bearer",sessionExpiresAt=expires};
    }
    public async Task<object> IssueAsync(int userId,string password,string? device=null)
    {
        RequireEnabled();await using var tx=await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await HumrahWriteCoordinator.AcquireResourcesAsync(_db, [(HumrahWriteCoordinator.ResourceKind.User, userId)]);
        var user=await FreshUserAsync(userId);
        // Password change aur login ke darmiyan stale successful check se session issue nahi hona chahiye.
        if(!await _users.CheckPasswordAsync(user,password) || await _users.IsLockedOutAsync(user))throw new RideOperationException(401,"Invalid credentials.");
        var now=Now;var session=new AuthSession{SessionId=Guid.NewGuid(),UserId=userId,CreatedAt=now,ExpiresAt=now.AddDays(30),DeviceLabel=device?.Trim()};
        if(session.DeviceLabel?.Length>100)throw new RideOperationException(400,"Device label is too long.");
        string raw=TokenSecrets.Create();_db.Set<AuthSession>().Add(session);
        _db.Set<AuthRefreshToken>().Add(new(){SessionId=session.SessionId,TokenHash=TokenSecrets.Hash(raw)!,CreatedAt=now,ExpiresAt=now.AddDays(7)});
        var response=Response(session,raw);await _db.SaveChangesAsync();await tx.CommitAsync();return response;
    }
    public async Task<bool> IsActiveAsync(ClaimsPrincipal? principal)
    {
        if(!Enabled)return true;
        if(!int.TryParse(principal?.FindFirst("sub")?.Value,out int userId)||!Guid.TryParse(principal?.FindFirst("sid")?.Value,out Guid id))return false;
        if(!long.TryParse(principal?.FindFirst("exp")?.Value,out long expiration) || expiration<=_clock.GetUtcNow().ToUnixTimeSeconds())return false;
        var now=Now;
        return await _db.Set<AuthSession>().AsNoTracking().AnyAsync(s=>s.SessionId==id && s.UserId==userId && s.RevokedAt==null && s.ExpiresAt>now);
    }
    public async Task<object> RefreshAsync(string raw)
    {
        RequireEnabled();byte[] hash=TokenSecrets.Hash(raw)??throw new RideOperationException(401,"Invalid refresh credential.");
        // Pehle owner ID dekho. User lock lene ke baad token aur session phir parho.
        int? ownerId = await (
            from candidate in _db.Set<AuthRefreshToken>().AsNoTracking()
            join ownerSession in _db.Set<AuthSession>().AsNoTracking() on candidate.SessionId equals ownerSession.SessionId
            where candidate.TokenHash == hash
            select (int?)ownerSession.UserId).SingleOrDefaultAsync();
        if (ownerId == null)
            throw new RideOperationException(401, "Invalid refresh credential.");
        int userId = ownerId.Value;
        await using var tx=await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await HumrahWriteCoordinator.AcquireResourcesAsync(_db, [(HumrahWriteCoordinator.ResourceKind.User, userId)]);
        var token=await _db.Set<AuthRefreshToken>().SingleOrDefaultAsync(t=>t.TokenHash==hash);
        if(token==null)throw new RideOperationException(401,"Invalid refresh credential.");
        var session = await _db.Set<AuthSession>().SingleOrDefaultAsync(s => s.SessionId == token.SessionId && s.UserId == userId);
        if (session == null) throw new RideOperationException(401, "Invalid refresh credential.");
        var now = Now;
        if(session.RevokedAt!=null || session.ExpiresAt<=now)throw new RideOperationException(401,"Session expired or revoked.");
        if(token.ConsumedAt!=null || token.RevokedAt!=null)
        {
            // Purana rotated token dobara aaye toh poori device session revoke hoti hai.
            await RevokeRowsAsync(session.UserId,session.SessionId,"RefreshReplay");await _db.SaveChangesAsync();await tx.CommitAsync();
            _connections.Revoke(session.SessionId);throw new RideOperationException(401,"Session revoked. Sign in again.");
        }
        if(token.ExpiresAt<=now)throw new RideOperationException(401,"Refresh credential expired.");
        string replacement=TokenSecrets.Create();token.ConsumedAt=now;session.LastUsedAt=now;
        var expiry=now.AddDays(7)<session.ExpiresAt?now.AddDays(7):session.ExpiresAt;
        _db.Set<AuthRefreshToken>().Add(new(){SessionId=session.SessionId,TokenHash=TokenSecrets.Hash(replacement)!,CreatedAt=now,ExpiresAt=expiry,RotatedFromTokenId=token.RefreshTokenId});
        var response=Response(session,replacement);await _db.SaveChangesAsync();await tx.CommitAsync();return response;
    }
    private async Task<List<Guid>> RevokeRowsAsync(int userId,Guid? sessionId,string reason)
    {
        var sessions=await _db.Set<AuthSession>().Where(s=>s.UserId==userId && (!sessionId.HasValue || s.SessionId==sessionId) && s.RevokedAt==null).ToListAsync();
        var now=Now;var ids=sessions.Select(s=>s.SessionId).ToList();
        foreach(var row in sessions){row.RevokedAt=now;row.RevocationReason=reason;}
        var tokens=await _db.Set<AuthRefreshToken>().Where(t=>ids.Contains(t.SessionId) && t.RevokedAt==null).ToListAsync();
        foreach(var row in tokens)row.RevokedAt=now;return ids;
    }
    public async Task RevokeAsync(int userId,Guid? sessionId)
    {
        RequireEnabled();await using var tx=await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await HumrahWriteCoordinator.AcquireResourcesAsync(_db, [(HumrahWriteCoordinator.ResourceKind.User, userId)]);
        if(sessionId.HasValue && !await _db.Set<AuthSession>().AnyAsync(s=>s.SessionId==sessionId && s.UserId==userId))throw new RideOperationException(404,"Session not found.");
        var ids=await RevokeRowsAsync(userId,sessionId,"Logout");await _db.SaveChangesAsync();await tx.CommitAsync();foreach(var id in ids)_connections.Revoke(id);
    }
    public async Task<object> ListAsync(int userId)
    {
        RequireEnabled();var rows=await _db.Set<AuthSession>().AsNoTracking().Where(s=>s.UserId==userId).OrderByDescending(s=>s.CreatedAt).Take(50).ToListAsync();
        return rows.Select(s=>new{s.SessionId,s.DeviceLabel,createdAt=DateTime.SpecifyKind(s.CreatedAt,DateTimeKind.Utc),expiresAt=DateTime.SpecifyKind(s.ExpiresAt,DateTimeKind.Utc),
            lastUsedAt=s.LastUsedAt.HasValue?(DateTime?)DateTime.SpecifyKind(s.LastUsedAt.Value,DateTimeKind.Utc):null,
            revokedAt=s.RevokedAt.HasValue?(DateTime?)DateTime.SpecifyKind(s.RevokedAt.Value,DateTimeKind.Utc):null}).ToList();
    }
    public async Task<IdentityResult> ChangePasswordAsync(int userId,string current,string replacement)
    {
        RequireEnabled();await using var tx=await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await HumrahWriteCoordinator.AcquireResourcesAsync(_db, [(HumrahWriteCoordinator.ResourceKind.User, userId)]);
        var user=await FreshUserAsync(userId);var result=await _users.ChangePasswordAsync(user,current,replacement);
        if(!result.Succeeded)return result;
        var ids=await RevokeRowsAsync(userId,null,"PasswordChanged");
        var codes=await _db.Set<PasswordRecovery>().Where(c=>c.UserId==userId && c.RevokedAt==null).ToListAsync();foreach(var code in codes)code.RevokedAt=Now;
        await _db.SaveChangesAsync();await tx.CommitAsync();foreach(var id in ids)_connections.Revoke(id);return result;
    }
    public async Task<object> GenerateRecoveryAsync(int userId,string currentPassword)
    {
        RequireEnabled();await using var tx=await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await HumrahWriteCoordinator.AcquireResourcesAsync(_db, [(HumrahWriteCoordinator.ResourceKind.User, userId)]);
        var user=await FreshUserAsync(userId);if(!await _users.CheckPasswordAsync(user,currentPassword))throw new RideOperationException(400,"Current password is incorrect.");
        var old=await _db.Set<PasswordRecovery>().Where(c=>c.UserId==userId && c.RevokedAt==null && c.ConsumedAt==null).ToListAsync();
        foreach(var code in old)code.RevokedAt=Now;
        // Filtered active-user index ke liye purani active row pehle close karo, same transaction mein.
        await _db.SaveChangesAsync();string raw=TokenSecrets.Create();
        _db.Set<PasswordRecovery>().Add(new(){UserId=userId,CodeHash=TokenSecrets.Hash(raw)!,CreatedAt=Now});
        await _db.SaveChangesAsync();await tx.CommitAsync();return new{recoveryCode=raw,notice="Save this code offline. It is shown once and replaces the previous recovery code."};
    }
    public async Task ResetAsync(RecoveryResetRequest input)
    {
        RequireEnabled();byte[] hash=TokenSecrets.Hash(input.RecoveryCode)??throw new RideOperationException(400,"Invalid recovery credential.");
        // Recovery code ki ownership lock ke andar dobara verify hogi.
        int? ownerId = await _db.Set<PasswordRecovery>().AsNoTracking()
            .Where(c => c.CodeHash == hash && c.ConsumedAt == null && c.RevokedAt == null)
            .Select(c => (int?)c.UserId).SingleOrDefaultAsync();
        if (ownerId == null)
            throw new RideOperationException(400, "Invalid recovery credential.");
        int userId = ownerId.Value;
        await using var tx=await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await HumrahWriteCoordinator.AcquireResourcesAsync(_db, [(HumrahWriteCoordinator.ResourceKind.User, userId)]);
        var code=await _db.Set<PasswordRecovery>().SingleOrDefaultAsync(c=>c.UserId==userId && c.CodeHash==hash && c.ConsumedAt==null && c.RevokedAt==null);
        if(code==null)throw new RideOperationException(400,"Invalid recovery credential.");
        var user=await FreshUserAsync(code.UserId);
        // Identity validation fail ho toh code consume nahi hota; transaction rollback rehti hai.
        string internalToken=await _users.GeneratePasswordResetTokenAsync(user);
        var result=await _users.ResetPasswordAsync(user,internalToken,input.NewPassword);
        if(!result.Succeeded)throw new RideOperationException(400,"New password does not satisfy the password policy.");
        code.ConsumedAt=Now;var ids=await RevokeRowsAsync(user.Id,null,"PasswordRecovery");
        await _db.SaveChangesAsync();await tx.CommitAsync();foreach(var id in ids)_connections.Revoke(id);
    }
}
