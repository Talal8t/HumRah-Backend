using fyp_Humrah.Models.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Xunit;

namespace HumRah.Tests.Authentication;

public class SignupPasswordHashTests
{
    [Fact]
    public async Task StoredHash_VerifiesOnlyFixturePassword()
    {
        // Runner se temporary fixture milta hai. Assert mein secrets display nahi karne.
        string? connection = Environment.GetEnvironmentVariable("HUMRAH_TEST_CONNECTION");
        string? password = Environment.GetEnvironmentVariable("HUMRAH_REGISTRATION_HASH_PASSWORD");
        bool hasId = int.TryParse(Environment.GetEnvironmentVariable("HUMRAH_REGISTRATION_HASH_USER_ID"), out int id);
        Assert.True(hasId && !string.IsNullOrEmpty(connection) && !string.IsNullOrEmpty(password), "Isolated runner fixture required.");

        await using var db = new SqlConnection(connection);
        await db.OpenAsync();
        Assert.Equal("fyp_Humrah_Test", db.Database);
        await using var proof = db.CreateCommand();
        proof.CommandText = "SELECT CASE WHEN ORIGINAL_LOGIN() = N'humrah_test_user' AND ISNULL(HAS_DBACCESS(N'fyp_Humrah'), 0) = 0 THEN 1 ELSE 0 END";
        Assert.True((int?)await proof.ExecuteScalarAsync() == 1, "SQL isolation required.");
        await using var query = db.CreateCommand();
        query.CommandText = "SELECT PasswordHash FROM dbo.[User] WHERE UserId = @id";
        query.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = id;
        string? hash = await query.ExecuteScalarAsync() as string;
        Assert.True(!string.IsNullOrEmpty(hash) && hash != password, "Persisted hash required.");

        var user = new HumrahIdentityUser { Id = id };
        var hasher = new PasswordHasher<HumrahIdentityUser>();
        Assert.True(hasher.VerifyHashedPassword(user, hash!, password!) is
            PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded);
        Assert.True(hasher.VerifyHashedPassword(user, hash!, password + "!wrong") ==
            PasswordVerificationResult.Failed);
    }
}


