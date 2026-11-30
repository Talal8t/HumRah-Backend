using fyp_Humrah.Data;
using fyp_Humrah.Infrastructure;
using fyp_Humrah.Services.RideManagement.DriverRide;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Kind = fyp_Humrah.Infrastructure.HumrahWriteCoordinator.ResourceKind;

namespace HumRah.Tests.Completion;

[CollectionDefinition("Resource lock SQL", DisableParallelization = true)]
public class ResourceLockSqlCollection { }

[Collection("Resource lock SQL")]
public class ResourceLockProviderTests
{
    [Fact]
    public async Task SeparateKeysProceedAndSameKeyWaitsUntilRollback()
    {
        await using var first = await OpenTestContextAsync();
        await using var second = await OpenTestContextAsync();
        await using var firstTx = await first.Database.BeginTransactionAsync();
        await using var secondTx = await second.Database.BeginTransactionAsync();
        await HumrahWriteCoordinator.AcquireResourcesAsync(first, [(Kind.User, 1900000001)]);
        await HumrahWriteCoordinator.AcquireResourcesAsync(second, [(Kind.User, 1900000002)]);
        await secondTx.RollbackAsync();

        await using var contender = await second.Database.BeginTransactionAsync();
        var waiting = HumrahWriteCoordinator.AcquireResourcesAsync(second, [(Kind.User, 1900000001)]);
        await Task.Delay(150);
        Assert.False(waiting.IsCompleted);
        await firstTx.RollbackAsync();
        await waiting.WaitAsync(TimeSpan.FromSeconds(4));
        await contender.RollbackAsync();
    }

    [Fact]
    public async Task TimedOutResourceWaitAndExceptionDoNotLeakLocks()
    {
        await using var first = await OpenTestContextAsync();
        await using var second = await OpenTestContextAsync();

        // Exception par transaction dispose hoti hai aur SQL locks release karta hai.
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await using var holder = await first.Database.BeginTransactionAsync();
            await HumrahWriteCoordinator.AcquireResourcesAsync(first, [(Kind.User, 1900000001)]);
            await using (var waiter = await second.Database.BeginTransactionAsync())
            {
                await Assert.ThrowsAsync<RideOperationException>(() => HumrahWriteCoordinator.AcquireResourcesAsync(second, [(Kind.User, 1900000001)]));
            }
            throw new InvalidOperationException("Test rollback by disposal");
        });

        await using var next = await second.Database.BeginTransactionAsync();
        await HumrahWriteCoordinator.AcquireResourcesAsync(second, [(Kind.User, 1900000001)]);
        await next.RollbackAsync();
    }

    private static async Task<customDbContext> OpenTestContextAsync()
    {
        var connection = Environment.GetEnvironmentVariable("HUMRAH_TEST_CONNECTION");
        Assert.False(string.IsNullOrWhiteSpace(connection));
        var db = new customDbContext(new DbContextOptionsBuilder<customDbContext>().UseSqlServer(connection).Options);
        try
        {
            await db.Database.OpenConnectionAsync();
            await using var query = db.Database.GetDbConnection().CreateCommand();
            query.CommandText = "SELECT CASE WHEN LOWER(DB_NAME())='fyp_humrah_test' AND ORIGINAL_LOGIN()='humrah_test_user' AND HAS_DBACCESS('fyp_Humrah')=0 THEN 1 ELSE 0 END";
            Assert.Equal(1, (int?)await query.ExecuteScalarAsync());
            return db;
        }
        catch
        {
            await db.DisposeAsync();
            throw;
        }
    }
}
