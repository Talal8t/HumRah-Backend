using fyp_Humrah.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;
namespace HumRah.Tests.Integrity;
public class ApprovedIndexTests
{
    [Theory]
    [InlineData("INSERT dbo.RideSeat(RideShareId,SeatNumber) SELECT TOP(1) RideShareId,SeatNumber FROM dbo.RideSeat WHERE RideShareId IS NOT NULL AND SeatNumber IS NOT NULL")]
    [InlineData("INSERT dbo.GroupMembers(GroupId,UserId,MembershipStatus) SELECT TOP(1) GroupId,UserId,MembershipStatus FROM dbo.GroupMembers WHERE GroupId IS NOT NULL AND UserId IS NOT NULL")]
    [InlineData("INSERT dbo.GroupRouteStop(GroupRouteId,StopOrder,LocationName,Latitude,Longitude) SELECT TOP(1) GroupRouteId,StopOrder,LocationName,Latitude,Longitude FROM dbo.GroupRouteStop WHERE GroupRouteId IS NOT NULL AND StopOrder IS NOT NULL")]
    [InlineData("INSERT dbo.Preference(PreferenceCode,PreferenceName,ValueType) SELECT TOP(1) PreferenceCode,PreferenceName,ValueType FROM dbo.Preference WHERE PreferenceCode IS NOT NULL")]
    public async Task DuplicateWritesFailAndRollBack(string sql)
    {
        // Sirf isolated catalog, actual EF provider aur rollback-only constraint probe.
        string? connection = Environment.GetEnvironmentVariable("HUMRAH_TEST_CONNECTION");
        Assert.True(!string.IsNullOrWhiteSpace(connection));
        using var db = new customDbContext(new DbContextOptionsBuilder<customDbContext>().UseSqlServer(connection).Options);
        await db.Database.OpenConnectionAsync();
        Assert.Equal("fyp_Humrah_Test", db.Database.GetDbConnection().Database);
        using var proof = db.Database.GetDbConnection().CreateCommand();
        proof.CommandText = "SELECT CASE WHEN ORIGINAL_LOGIN()=N'humrah_test_user' AND HAS_DBACCESS(N'fyp_Humrah')=0 THEN 1 ELSE 0 END";
        Assert.Equal(1, (int?)await proof.ExecuteScalarAsync());
        await using var transaction = await db.Database.BeginTransactionAsync();
        var failure = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlRawAsync(sql));
        Assert.True(failure.Number is 2601 or 2627);
        await transaction.RollbackAsync();
    }
}

