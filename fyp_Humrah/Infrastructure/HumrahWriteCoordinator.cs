using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using fyp_Humrah.Services.RideManagement.DriverRide;

namespace fyp_Humrah.Infrastructure;

public static class HumrahWriteCoordinator
{
    private const int WaitBudgetMs = 5000;

    public enum ResourceKind { User, Group, Ride, TripPlan }

    public static async Task AcquireResourcesAsync(DbContext db,
        IEnumerable<(ResourceKind Kind, int Id)> resources, CancellationToken ct = default)
    {
        var ordered = resources.Distinct().OrderBy(r => r.Kind).ThenBy(r => r.Id).ToArray();
        if (ordered.Length == 0 || ordered.Any(r => r.Id <= 0 || !Enum.IsDefined(r.Kind)))
            throw new ArgumentException("Valid resource keys are required.", nameof(resources));

        // Sab resource locks ka aik hi wait budget hai.
        var elapsed = Stopwatch.StartNew();
        foreach (var (kind, id) in ordered)
        {
            int remaining = Math.Max(0, WaitBudgetMs - (int)elapsed.ElapsedMilliseconds);
            string resource = FormattableString.Invariant($"HumRah:{kind}:{id}");
            await LockAsync(db, resource, remaining, ct);
        }
    }

    // Ghalat ID par service ka existing not-found jawab barqarar rakho.
    public static Task AcquireRideAsync(DbContext db, int rideId, CancellationToken ct = default) =>
        rideId > 0 ? AcquireResourcesAsync(db, [(ResourceKind.Ride, rideId)], ct) : Task.CompletedTask;

    public static Task AcquireGroupAsync(DbContext db, int groupId, CancellationToken ct = default) =>
        groupId > 0 ? AcquireResourcesAsync(db, [(ResourceKind.Group, groupId)], ct) : Task.CompletedTask;

    private static async Task LockAsync(DbContext db, string resource, int waitMs,
        CancellationToken ct)
    {
        if (db.Database.CurrentTransaction == null)
            throw new InvalidOperationException("Write coordination requires an EF transaction.");

        // Transaction commit ya rollback ho to SQL Server locks khud release karta hai.
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource={resource}, @LockMode=N'Exclusive',
                    @LockOwner=N'Transaction', @LockTimeout={waitMs};
                IF @result < 0 THROW 51020, 'Another HumRah transaction is in progress.', 1;
                """, ct);
        }
        catch (SqlException ex) when (ex.Number == 51020)
        {
            throw new RideOperationException(409, "Another operation is in progress. Refresh and retry.");
        }
    }
}
