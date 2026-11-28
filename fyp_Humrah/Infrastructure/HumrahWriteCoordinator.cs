using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using fyp_Humrah.Services.RideManagement.DriverRide;
namespace fyp_Humrah.Infrastructure;

public static class HumrahWriteCoordinator
{
    // FYP mein simple database-wide write turn: har related transaction pehle yeh lock leti hai.
    // Is se User->Ride aur Ride->User writers aik waqt mein row locks compete nahi karte.
    // Lock database/transaction scoped hai; commit/rollback par khud release ho jata hai.
    public static async Task AcquireAsync(DbContext db, CancellationToken ct=default)
    {
        if(db.Database.CurrentTransaction==null)
            throw new InvalidOperationException("Write coordination requires an EF transaction.");
        try
        {
            await db.Database.ExecuteSqlRawAsync("""
DECLARE @result int;
EXEC @result=sys.sp_getapplock @Resource=N'HumRah:CoordinatedWrites:v1',
 @LockMode=N'Exclusive',@LockOwner=N'Transaction',@LockTimeout=5000;
IF @result<0 THROW 51020, 'Another HumRah transaction is in progress.', 1;
""",ct);
        }
        catch(SqlException ex) when(ex.Number==51020)
        {
            throw new RideOperationException(409,"Another operation is in progress. Refresh and retry.");
        }
    }
}
