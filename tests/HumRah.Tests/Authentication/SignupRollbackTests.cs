using fyp_humrah.Data;
using fyp_humrah.Services.Authentication.Signup;
using fyp_Humrah.Data.IdentityEntities;
using fyp_Humrah.Models.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace HumRah.Tests.Authentication;

public class SignupRollbackTests
{
    [Fact]
    public async Task ContactSaveFailure_RollsBackAlreadyInsertedUser()
    {
        // Fault injection sirf test ke DbContext mein hai. API aur schema par asar nahi.
        var connection = Environment.GetEnvironmentVariable("HUMRAH_TEST_CONNECTION");
        Assert.True(!string.IsNullOrEmpty(connection), "Isolated connection required.");
        await using var probe = new SqlConnection(connection);
        await probe.OpenAsync();
        Assert.Equal("fyp_Humrah_Test", probe.Database);
        await using var proof = probe.CreateCommand();
        proof.CommandText = "SELECT CASE WHEN ORIGINAL_LOGIN() = N'humrah_test_user' AND ISNULL(HAS_DBACCESS(N'fyp_Humrah'), 0) = 0 THEN 1 ELSE 0 END";
        Assert.True((int?)await proof.ExecuteScalarAsync() == 1, "SQL isolation required.");

        var request = SignupBusinessLogicTests.ValidRequest();
        var failure = new FailContactSave();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<HumrahIdentityDbContext>(options =>
            options.UseSqlServer(connection).AddInterceptors(failure));
        services.AddIdentityCore<HumrahIdentityUser>().AddEntityFrameworkStores<HumrahIdentityDbContext>();
        await using var provider = services.BuildServiceProvider();
        await using (var scope = provider.CreateAsyncScope())
        {
            var signup = new SignupService(
                scope.ServiceProvider.GetRequiredService<UserManager<HumrahIdentityUser>>(),
                scope.ServiceProvider.GetRequiredService<HumrahIdentityDbContext>());
            await Assert.ThrowsAsync<ControlledContactFailure>(() => signup.SignupAsync(request));
        }

        Assert.True(failure.InsertedUserSeen, "User must already exist inside the transaction.");
        // Alag SQL session se rollback ke baad orphan rows check karni hain.
        await using var query = probe.CreateCommand();
        query.CommandText = """
            SELECT
                (SELECT COUNT(*) FROM dbo.[User] WHERE NormalizedEmail = @email OR UserId = @id)
                + (SELECT COUNT(*) FROM dbo.EmergencyContact WHERE UserId = @id)
            """;
        query.Parameters.AddWithValue("@email", request.EmailAddress!.ToUpperInvariant());
        query.Parameters.AddWithValue("@id", failure.UserId);
        Assert.Equal(0, (int?)await query.ExecuteScalarAsync());
    }

    private sealed class ControlledContactFailure : Exception { }

    private sealed class FailContactSave : SaveChangesInterceptor
    {
        public bool InsertedUserSeen { get; private set; }
        public int UserId { get; private set; }

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            var db = Assert.IsType<HumrahIdentityDbContext>(eventData.Context);
            var contact = db.ChangeTracker.Entries<SignupEmergencyContact>()
                .FirstOrDefault(entry => entry.State == EntityState.Added);
            if (contact is null)
                return result;

            UserId = contact.Entity.UserId.GetValueOrDefault();
            Assert.True(UserId > 0 && db.Database.CurrentTransaction != null);
            InsertedUserSeen = await db.Users.AsNoTracking()
                .AnyAsync(user => user.Id == UserId, cancellationToken);
            throw new ControlledContactFailure();
        }
    }
}

