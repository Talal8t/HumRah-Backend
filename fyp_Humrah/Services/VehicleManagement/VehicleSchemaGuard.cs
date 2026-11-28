using Microsoft.Data.SqlClient;
namespace fyp_Humrah.Services.VehicleManagement;
public static class VehicleSchemaGuard
{
    public static async Task VerifyAsync(string connectionString, bool approvedMain = false)
    {
        await using var connection=new SqlConnection(connectionString);
        if(!(string.Equals(connection.Database,"fyp_Humrah_Test",StringComparison.OrdinalIgnoreCase) || (approvedMain && string.Equals(connection.Database,"fyp_Humrah",StringComparison.OrdinalIgnoreCase))))throw new InvalidOperationException("Testing catalog required.");
        await connection.OpenAsync();await using var command=connection.CreateCommand();
        // Nayi mapping activate karne se pehle approved columns/owner constraint maujood hon.
        command.CommandText="""
IF DB_NAME()=N'fyp_Humrah_Test' AND (ORIGINAL_LOGIN()<>'humrah_test_user' OR HAS_DBACCESS('fyp_Humrah') IS NULL OR HAS_DBACCESS('fyp_Humrah')<>0) THROW 50000,'Restricted Testing required.',1;
IF COL_LENGTH('dbo.Vehicle','VehicleType')<>10 OR COL_LENGTH('dbo.Vehicle','IsActive')<>1 OR COL_LENGTH('dbo.Vehicle','RowVersion')<>8
 OR COL_LENGTH('dbo.DriverDocument','VehicleId')<>4 OR COL_LENGTH('dbo.Vehicle','VehicleType') IS NULL
 OR COL_LENGTH('dbo.Vehicle','IsActive') IS NULL OR COL_LENGTH('dbo.Vehicle','RowVersion') IS NULL
 OR COL_LENGTH('dbo.Vehicle','DeactivatedAt') IS NULL OR COL_LENGTH('dbo.Vehicle','DeletedAt') IS NULL
 OR COL_LENGTH('dbo.DriverDocument','VehicleId') IS NULL
 THROW 50001,'Approved vehicle schema is required.',1;
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID('dbo.DriverDocument') AND name='FK_DriverDocument_VehicleOwner' AND is_disabled=0 AND is_not_trusted=0)
 THROW 50001,'Trusted vehicle document owner FK required.',1;
""";
        // Roman Urdu: main activation sirf pehle verified startup gate ke baad allow hoti hai.
        await command.ExecuteNonQueryAsync();
    }
}
