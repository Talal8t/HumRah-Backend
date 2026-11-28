using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using fyp_Humrah.Data;
using fyp_Humrah.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Xunit.Abstractions;
namespace HumRah.Tests.Completion;
[CollectionDefinition("Auth acceptance sequential",DisableParallelization=true)]
public sealed class AuthAcceptanceCollection {}
[Collection("Auth acceptance sequential")]
public class AuthCoordinatorHttpTests(ITestOutputHelper output)
{
    [Fact] public async Task BoundedWaitReturns409AndRollbackAllowsTheNextLogin()
    {
        string connection=Environment.GetEnvironmentVariable("HUMRAH_TEST_CONNECTION")!;
        await using var db=new customDbContext(new DbContextOptionsBuilder<customDbContext>().UseSqlServer(connection).Options);
        await db.Database.OpenConnectionAsync();Assert.Equal("fyp_Humrah_Test",db.Database.GetDbConnection().Database);
        await using var proof=db.Database.GetDbConnection().CreateCommand();proof.CommandText="SELECT CASE WHEN ORIGINAL_LOGIN()='humrah_test_user' AND HAS_DBACCESS('fyp_Humrah')=0 THEN 1 ELSE 0 END";
        Assert.Equal(1,(int?)await proof.ExecuteScalarAsync());
        using var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseProxy=false}){BaseAddress=new Uri("http://127.0.0.1:5285"),Timeout=TimeSpan.FromSeconds(15)};
        var payload=new{identifier=Environment.GetEnvironmentVariable("HUMRAH_AUTH_TEST_EMAIL"),password=Environment.GetEnvironmentVariable("HUMRAH_AUTH_TEST_PASSWORD")};
        Assert.False(string.IsNullOrWhiteSpace(payload.identifier));Assert.False(string.IsNullOrWhiteSpace(payload.password));
        await using var tx=await db.Database.BeginTransactionAsync();await HumrahWriteCoordinator.AcquireAsync(db);
        var watch=Stopwatch.StartNew();using var busy=await client.PostAsJsonAsync("/api/auth/login",payload);watch.Stop();
        Assert.Equal(HttpStatusCode.Conflict,busy.StatusCode);Assert.True(watch.ElapsedMilliseconds>=4500 && watch.ElapsedMilliseconds<12000);
        await tx.RollbackAsync();using var next=await client.PostAsJsonAsync("/api/auth/login",payload);Assert.Equal(HttpStatusCode.OK,next.StatusCode);
        output.WriteLine($"PASS bounded lock wait HTTP 409 after {watch.ElapsedMilliseconds} ms; rollback released lock and next login HTTP 200.");
    }
}

