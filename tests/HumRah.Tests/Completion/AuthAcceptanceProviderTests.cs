using System.Text.Json;
using fyp_humrah.Data;
using fyp_humrah.Services.Authentication.Signup;
using fyp_Humrah.Controllers;
using fyp_Humrah.DTOs.Authentication;
using fyp_Humrah.Models.Identity;
using fyp_Humrah.Services.Authentication.Jwt;
using fyp_Humrah.Services.Authentication.Sessions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
namespace HumRah.Tests.Completion;

[Collection("Auth acceptance sequential")]
public class AuthAcceptanceProviderTests
{
    private static ServiceProvider Provider(bool failJwt=false,Fault? fault=null,TimeProvider? clock=null)
    {
        string connection=Environment.GetEnvironmentVariable("HUMRAH_TEST_CONNECTION")!;
        Assert.False(string.IsNullOrWhiteSpace(connection));
        var s=new ServiceCollection();s.AddLogging();s.AddDataProtection().UseEphemeralDataProtectionProvider();
        s.AddDbContext<HumrahIdentityDbContext>(o=>{o.UseSqlServer(connection);if(fault!=null)o.AddInterceptors(fault);});
        s.AddIdentityCore<HumrahIdentityUser>().AddEntityFrameworkStores<HumrahIdentityDbContext>().AddDefaultTokenProviders();
        s.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{
            ["Jwt:Key"]=Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(64)),["Jwt:Issuer"]="HumRah.Testing",["Jwt:Audience"]="HumRah.Testing",["Jwt:ExpiryMinutes"]="15"}).Build());
        s.Configure<AuthCompletionOptions>(o=>o.Enabled=true);s.AddSingleton<SessionConnections>();s.AddScoped<AuthSessionService>();
        if(failJwt)s.AddSingleton<IJwtTokenService,FailingJwt>();else s.AddScoped<IJwtTokenService,JwtTokenService>();
        if(clock!=null)s.AddSingleton(clock);
        return s.BuildServiceProvider();
    }
    private static async Task VerifyAsync(IServiceProvider services)
    {
        var db=services.GetRequiredService<HumrahIdentityDbContext>();await db.Database.OpenConnectionAsync();
        Assert.Equal("fyp_Humrah_Test",db.Database.GetDbConnection().Database);
        await using var c=db.Database.GetDbConnection().CreateCommand();c.CommandText="SELECT CASE WHEN ORIGINAL_LOGIN()='humrah_test_user' AND HAS_DBACCESS('fyp_Humrah')=0 THEN 1 ELSE 0 END";
        Assert.Equal(1,(int?)await c.ExecuteScalarAsync());
    }
    private static SignupRequestDto Request()
    {
        var request=HumRah.Tests.Authentication.SignupBusinessLogicTests.ValidRequest();
        request.EmailAddress=Guid.NewGuid().ToString("N")+"@example.test";request.PhoneNumber=null;
        request.Password="Aa9!"+Guid.NewGuid().ToString("N");request.ConfirmPassword=request.Password;return request;
    }
    private static SignupService Signup(IServiceProvider s)=>new(s.GetRequiredService<UserManager<HumrahIdentityUser>>(),s.GetRequiredService<HumrahIdentityDbContext>());
    private static JsonElement Json(object value)=>JsonSerializer.SerializeToElement(value);
    [Fact] public async Task SignupSessionFailureIsExplicitAndAccountCanRecoverByLogin()
    {
        var request=Request();int id;
        await using(var provider=Provider(true))
        await using(var scope=provider.CreateAsyncScope())
        {
            await VerifyAsync(scope.ServiceProvider);
            var controller=new AuthController(Signup(scope.ServiceProvider),scope.ServiceProvider.GetRequiredService<IJwtTokenService>(),null!,scope.ServiceProvider.GetRequiredService<AuthSessionService>())
            {ControllerContext=new ControllerContext{HttpContext=new DefaultHttpContext{RequestServices=scope.ServiceProvider}}};
            var response=Assert.IsType<ObjectResult>(await controller.Signup(request));Assert.Equal(201,response.StatusCode);
            var data=Json(response.Value!);Assert.True(data.GetProperty("accountCreated").GetBoolean());Assert.True(data.GetProperty("requiresLogin").GetBoolean());id=data.GetProperty("userId").GetInt32();
        }
        await using var good=Provider();await using var fresh=good.CreateAsyncScope();await VerifyAsync(fresh.ServiceProvider);
        var db=fresh.ServiceProvider.GetRequiredService<HumrahIdentityDbContext>();Assert.True(await db.Users.AnyAsync(u=>u.Id==id));
        Assert.True(await db.SignupEmergencyContacts.AnyAsync(c=>c.UserId==id));Assert.Equal(0,await db.Set<AuthSession>().CountAsync(s=>s.UserId==id));
        var recovered=Json(await fresh.ServiceProvider.GetRequiredService<AuthSessionService>().IssueAsync(id,request.Password));Assert.True(recovered.TryGetProperty("accessToken",out _));
        Assert.Equal(1,await db.Set<AuthSession>().CountAsync(s=>s.UserId==id && s.RevokedAt==null));
    }
    [Fact] public async Task FailedRefreshSaveRollsBackConsumptionAndAllowsRetry()
    {
        var fault=new Fault();await using var provider=Provider(false,fault);var request=Request();string raw;int id;
        await using(var scope=provider.CreateAsyncScope())
        {
            await VerifyAsync(scope.ServiceProvider);id=(await Signup(scope.ServiceProvider).SignupAsync(request)).UserId!.Value;
            var sessions=scope.ServiceProvider.GetRequiredService<AuthSessionService>();raw=Json(await sessions.IssueAsync(id,request.Password)).GetProperty("refreshToken").GetString()!;
            fault.Refresh=true;await Assert.ThrowsAsync<ControlledFailure>(()=>sessions.RefreshAsync(raw));
        }
        fault.Refresh=false;await using var fresh=provider.CreateAsyncScope();var db=fresh.ServiceProvider.GetRequiredService<HumrahIdentityDbContext>();
        var hash=TokenSecrets.Hash(raw)!;var token=await db.Set<AuthRefreshToken>().AsNoTracking().SingleAsync(t=>t.TokenHash==hash);Assert.Null(token.ConsumedAt);Assert.Null(token.RevokedAt);
        var retried=Json(await fresh.ServiceProvider.GetRequiredService<AuthSessionService>().RefreshAsync(raw));Assert.True(retried.TryGetProperty("accessToken",out _));Assert.EndsWith("Z",retried.GetProperty("sessionExpiresAt").GetString());
    }
    [Fact] public async Task FailedRecoverySaveRollsBackPasswordCodeAndSessionRevocation()
    {
        var fault=new Fault();await using var provider=Provider(false,fault);var request=Request();int id;string code,newPassword="Aa9!"+Guid.NewGuid().ToString("N");
        await using(var scope=provider.CreateAsyncScope())
        {
            await VerifyAsync(scope.ServiceProvider);id=(await Signup(scope.ServiceProvider).SignupAsync(request)).UserId!.Value;
            var sessions=scope.ServiceProvider.GetRequiredService<AuthSessionService>();await sessions.IssueAsync(id,request.Password);
            code=Json(await sessions.GenerateRecoveryAsync(id,request.Password)).GetProperty("recoveryCode").GetString()!;
            fault.Recovery=true;await Assert.ThrowsAsync<ControlledFailure>(()=>sessions.ResetAsync(new RecoveryResetRequest{RecoveryCode=code,NewPassword=newPassword}));
        }
        fault.Recovery=false;await using var fresh=provider.CreateAsyncScope();var users=fresh.ServiceProvider.GetRequiredService<UserManager<HumrahIdentityUser>>();var user=(await users.FindByIdAsync(id.ToString()))!;
        Assert.True(await users.CheckPasswordAsync(user,request.Password));Assert.False(await users.CheckPasswordAsync(user,newPassword));
        var db=fresh.ServiceProvider.GetRequiredService<HumrahIdentityDbContext>();Assert.Equal(1,await db.Set<PasswordRecovery>().CountAsync(c=>c.UserId==id && c.ConsumedAt==null && c.RevokedAt==null));
        Assert.Equal(1,await db.Set<AuthSession>().CountAsync(s=>s.UserId==id && s.RevokedAt==null));
    }
    [Fact] public async Task ExpiredSessionAndRefreshAreRejectedWithoutSqlStatusOverrides()
    {
        var clock=new Clock();await using var provider=Provider(clock:clock);await using var scope=provider.CreateAsyncScope();await VerifyAsync(scope.ServiceProvider);
        var request=Request();int id=(await Signup(scope.ServiceProvider).SignupAsync(request)).UserId!.Value;var service=scope.ServiceProvider.GetRequiredService<AuthSessionService>();
        var response=Json(await service.IssueAsync(id,request.Password));string raw=response.GetProperty("refreshToken").GetString()!;clock.Value=clock.Value.AddDays(8);
        var refresh=await Assert.ThrowsAsync<fyp_Humrah.Services.RideManagement.DriverRide.RideOperationException>(()=>service.RefreshAsync(raw));Assert.Equal("Refresh credential expired.",refresh.Message);
        clock.Value=clock.Value.AddDays(23);var session=await Assert.ThrowsAsync<fyp_Humrah.Services.RideManagement.DriverRide.RideOperationException>(()=>service.RefreshAsync(raw));Assert.Equal("Session expired or revoked.",session.Message);
    }
    [Fact] public async Task LoginPasswordChangeRaceCannotLeaveAnObsoleteCredentialSessionUsable()
    {
        await using var provider=Provider();var request=Request();int id;
        await using(var setup=provider.CreateAsyncScope()){await VerifyAsync(setup.ServiceProvider);id=(await Signup(setup.ServiceProvider).SignupAsync(request)).UserId!.Value;}
        var gate=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);string replacement="Aa9!"+Guid.NewGuid().ToString("N");
        async Task<string?> Login(){await using var scope=provider.CreateAsyncScope();await gate.Task;try{var result=Json(await scope.ServiceProvider.GetRequiredService<AuthSessionService>().IssueAsync(id,request.Password));return result.GetProperty("accessToken").GetString();}catch(fyp_Humrah.Services.RideManagement.DriverRide.RideOperationException e)when(e.StatusCode==401){return null;}}
        async Task Change(){await using var scope=provider.CreateAsyncScope();await gate.Task;Assert.True((await scope.ServiceProvider.GetRequiredService<AuthSessionService>().ChangePasswordAsync(id,request.Password,replacement)).Succeeded);}
        var login=Login();var change=Change();gate.SetResult();await Task.WhenAll(login,change);
        if(await login is string token){await using var check=provider.CreateAsyncScope();var jwt=new Microsoft.IdentityModel.JsonWebTokens.JsonWebToken(token);var principal=new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(jwt.Claims));Assert.False(await check.ServiceProvider.GetRequiredService<AuthSessionService>().IsActiveAsync(principal));}
    }
    private sealed class Clock:TimeProvider{public DateTimeOffset Value=DateTimeOffset.UtcNow;public override DateTimeOffset GetUtcNow()=>Value;}
    private sealed class ControlledFailure:Exception{}
    private sealed class Fault:SaveChangesInterceptor
    {
        public bool Refresh,Recovery;
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData e,InterceptionResult<int> result,CancellationToken ct=default)
        {
            if(Refresh && e.Context!.ChangeTracker.Entries<AuthRefreshToken>().Any(x=>x.State==EntityState.Added) || Recovery && e.Context!.ChangeTracker.Entries<PasswordRecovery>().Any(x=>x.State==EntityState.Modified && x.Entity.ConsumedAt!=null))throw new ControlledFailure();
            return ValueTask.FromResult(result);
        }
    }
    private sealed class FailingJwt:IJwtTokenService
    {
        public string GenerateToken(int id)=>throw new ControlledFailure();
        public string GenerateToken(int id,Guid session)=>throw new ControlledFailure();
        public string GenerateToken(int id,Guid session,DateTime expiry)=>throw new ControlledFailure();
    }
}


