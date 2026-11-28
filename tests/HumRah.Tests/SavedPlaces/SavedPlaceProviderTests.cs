using fyp_Humrah.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Xunit.Abstractions;

namespace HumRah.Tests.SavedPlaces;

public class SavedPlaceProviderTests(ITestOutputHelper output)
{
    [Fact]
    public async Task ActualEfProviderReportsRequiredSessionSettings()
    {
        var connection = Environment.GetEnvironmentVariable("HUMRAH_TEST_CONNECTION");
        Assert.True(!string.IsNullOrEmpty(connection), "Explicit test connection required.");
        using var db = new customDbContext(new DbContextOptionsBuilder<customDbContext>()
            .UseSqlServer(connection).Options);
        await db.Database.OpenConnectionAsync();
        var sql = db.Database.GetDbConnection();
        Assert.Equal("Microsoft.Data.SqlClient.SqlConnection", sql.GetType().FullName);
        Assert.Equal("fyp_Humrah_Test", sql.Database);
        using var command = sql.CreateCommand();
        command.CommandText = """
            SELECT CASE WHEN ORIGINAL_LOGIN() = N'humrah_test_user'
                AND HAS_DBACCESS(N'fyp_Humrah') = 0 THEN 1 ELSE 0 END,
            SESSIONPROPERTY('ANSI_NULLS'), SESSIONPROPERTY('ANSI_PADDING'),
            SESSIONPROPERTY('ANSI_WARNINGS'), SESSIONPROPERTY('ARITHABORT'),
            SESSIONPROPERTY('CONCAT_NULL_YIELDS_NULL'), SESSIONPROPERTY('QUOTED_IDENTIFIER'),
            SESSIONPROPERTY('NUMERIC_ROUNDABORT')
            """;
        using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.Equal(1, reader.GetInt32(0));
        string[] names = ["ANSI_NULLS","ANSI_PADDING","ANSI_WARNINGS","ARITHABORT",
            "CONCAT_NULL_YIELDS_NULL","QUOTED_IDENTIFIER","NUMERIC_ROUNDABORT"];
        for (int i = 0; i < names.Length; i++)
        {
            Assert.False(reader.IsDBNull(i + 1));
            output.WriteLine(names[i] + "=" + reader.GetValue(i + 1));
        }
    }
}
