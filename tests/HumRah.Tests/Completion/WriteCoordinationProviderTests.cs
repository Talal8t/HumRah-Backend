using fyp_Humrah.Data;
using fyp_Humrah.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;
namespace HumRah.Tests.Completion;
public class WriteCoordinationProviderTests
{
    [Fact] public async Task SecondConnectionWaitsUntilTheFirstTransactionEnds()
    {
        string connection=Environment.GetEnvironmentVariable("HUMRAH_TEST_CONNECTION")!;
        customDbContext Context()=>new(new DbContextOptionsBuilder<customDbContext>().UseSqlServer(connection).Options);
        await using var first=Context();await using var second=Context();
        await first.Database.OpenConnectionAsync();Assert.Equal("fyp_Humrah_Test",first.Database.GetDbConnection().Database);
        await using var proof=first.Database.GetDbConnection().CreateCommand();proof.CommandText="SELECT CASE WHEN ORIGINAL_LOGIN()='humrah_test_user' AND HAS_DBACCESS('fyp_Humrah')=0 THEN 1 ELSE 0 END";
        Assert.Equal(1,(int?)await proof.ExecuteScalarAsync());
        await using var tx1=await first.Database.BeginTransactionAsync();await HumrahWriteCoordinator.AcquireResourcesAsync(first, [(HumrahWriteCoordinator.ResourceKind.Ride, 1900000003)]);
        await using var tx2=await second.Database.BeginTransactionAsync();var waiting=HumrahWriteCoordinator.AcquireResourcesAsync(second, [(HumrahWriteCoordinator.ResourceKind.Ride, 1900000003)]);
        // Doosri SQL session same transaction turn par rukni chahiye; koi business data write nahi.
        await Task.Delay(150);Assert.False(waiting.IsCompleted);await tx1.RollbackAsync();
        await waiting.WaitAsync(TimeSpan.FromSeconds(3));await tx2.RollbackAsync();
    }
}
