using Microsoft.Data.SqlClient;
namespace fyp_Humrah.Services.Authentication.Sessions;
public static class AuthSchemaGuard
{
    public static async Task VerifyAsync(string connectionString, bool approvedMain = false)
    {
        await using var connection=new SqlConnection(connectionString);
        if(!(string.Equals(connection.Database,"fyp_Humrah_Test",StringComparison.OrdinalIgnoreCase) || (approvedMain && string.Equals(connection.Database,"fyp_Humrah",StringComparison.OrdinalIgnoreCase))))throw new InvalidOperationException("Testing catalog required.");
        await connection.OpenAsync();await using var command=connection.CreateCommand();
        command.CommandText="""
IF DB_NAME()=N'fyp_Humrah_Test' AND (ORIGINAL_LOGIN()<>'humrah_test_user' OR HAS_DBACCESS('fyp_Humrah') IS NULL OR HAS_DBACCESS('fyp_Humrah')<>0) THROW 50000,'Restricted Testing required.',1;
IF OBJECT_ID('dbo.AuthSession','U') IS NULL OR OBJECT_ID('dbo.AuthRefreshToken','U') IS NULL OR OBJECT_ID('dbo.PasswordRecovery','U') IS NULL
 THROW 50001,'Approved session and recovery schemas required.',1;
IF COL_LENGTH('dbo.AuthRefreshToken','TokenHash')<>32 OR COL_LENGTH('dbo.PasswordRecovery','CodeHash')<>32
 OR COL_LENGTH('dbo.AuthRefreshToken','TokenHash') IS NULL OR COL_LENGTH('dbo.PasswordRecovery','CodeHash') IS NULL
 THROW 50001,'Hash-only credential schema required.',1;
""";
        // Roman Urdu: main activation sirf pehle verified startup gate ke baad allow hoti hai.
        await command.ExecuteNonQueryAsync();
    }
}
