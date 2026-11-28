using Microsoft.Data.SqlClient;
namespace fyp_Humrah.Services.Common.RideSharing;
public static class JourneyShareSchemaGuard
{
    public static async Task VerifyAsync(string connectionString, bool approvedMain = false)
    {
        await using var connection=new SqlConnection(connectionString);
        if(!(string.Equals(connection.Database,"fyp_Humrah_Test",StringComparison.OrdinalIgnoreCase) || (approvedMain && string.Equals(connection.Database,"fyp_Humrah",StringComparison.OrdinalIgnoreCase))))throw new InvalidOperationException("Testing catalog required.");
        await connection.OpenAsync();await using var command=connection.CreateCommand();
        command.CommandText="""
IF DB_NAME()=N'fyp_Humrah_Test' AND (ORIGINAL_LOGIN()<>'humrah_test_user' OR HAS_DBACCESS('fyp_Humrah') IS NULL OR HAS_DBACCESS('fyp_Humrah')<>0) THROW 50000,'Restricted Testing required.',1;
IF COL_LENGTH('dbo.ShareRide','ShareTokenHash') IS NULL OR COL_LENGTH('dbo.ShareRide','ShareTokenHash')<>32 OR COL_LENGTH('dbo.ShareRide','IncludeOwnLocation') IS NULL
 OR COL_LENGTH('dbo.ShareRide','BookingId') IS NULL
 THROW 50001,'Approved ShareRide extension required.',1;
""";
        // Roman Urdu: main activation sirf pehle verified startup gate ke baad allow hoti hai.
        await command.ExecuteNonQueryAsync();
    }
}
