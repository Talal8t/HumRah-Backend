using fyp_Humrah.Data;
using fyp_Humrah.DTOs.Messaging;
using fyp_Humrah.DTOs.Vehicle;
using fyp_Humrah.Models;
using fyp_Humrah.Services.Common.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;
namespace HumRah.Tests.Completion;
[Collection("Auth acceptance sequential")]
public class FinalVehicleConstraintTests
{
    [Fact] public async Task PendingDocumentsAreIndependentPerVehicleAndOwnerSafe()
    {
        await using var db=new customDbContext(new DbContextOptionsBuilder<customDbContext>().UseSqlServer(Environment.GetEnvironmentVariable("HUMRAH_TEST_CONNECTION")).Options,
            Options.Create(new MessageIdempotencyOptions{Enabled=true}),Options.Create(new VehicleManagementOptions{Enabled=true}));
        await db.Database.OpenConnectionAsync();Assert.Equal("fyp_Humrah_Test",db.Database.GetDbConnection().Database);
        await using var proof=db.Database.GetDbConnection().CreateCommand();proof.CommandText="SELECT CASE WHEN ORIGINAL_LOGIN()='humrah_test_user' AND HAS_DBACCESS('fyp_Humrah')=0 THEN 1 ELSE 0 END";Assert.Equal(1,(int?)await proof.ExecuteScalarAsync());
        int user=int.Parse(Environment.GetEnvironmentVariable("HUMRAH_FINAL_VEHICLE_USER_ID")!),car=int.Parse(Environment.GetEnvironmentVariable("HUMRAH_FINAL_CAR_ID")!),bike=int.Parse(Environment.GetEnvironmentVariable("HUMRAH_FINAL_BIKE_ID")!);
        Assert.Equal(2,await db.Vehicles.CountAsync(v=>v.UserId==user && (v.VehicleId==car||v.VehicleId==bike)));
        DriverDocument Row(int vehicle,int owner)=>new(){UserId=owner,VehicleId=vehicle,DocumentType="VEHICLE_FRONT",DocumentPath="synthetic-rollback-only",VerificationStatus="Pending",UploadedAt=DateTime.UtcNow};
        await using(var tx=await db.Database.BeginTransactionAsync())
        {
            // Sirf rollback-only provider constraint probe; koi real approval/status override nahi.
            db.DriverDocuments.AddRange(Row(car,user),Row(bike,user));await db.SaveChangesAsync();
            Assert.Equal(2,await db.DriverDocuments.CountAsync(d=>d.UserId==user && d.DocumentType=="VEHICLE_FRONT" && d.VerificationStatus=="Pending" && (d.VehicleId==car||d.VehicleId==bike)));
            db.DriverDocuments.Add(Row(car,user));var duplicate=await Assert.ThrowsAsync<DbUpdateException>(()=>db.SaveChangesAsync());
            Assert.True(MessageIdempotencyPolicy.SqlErrorNumber(duplicate) is 2601 or 2627);await tx.RollbackAsync();
        }
        db.ChangeTracker.Clear();int other=await db.Users.Where(u=>u.UserId!=user && u.Email!=null && u.Email.EndsWith("@example.test")).Select(u=>u.UserId).FirstAsync();
        await using(var tx=await db.Database.BeginTransactionAsync())
        {
            db.DriverDocuments.Add(Row(car,other));var badOwner=await Assert.ThrowsAsync<DbUpdateException>(()=>db.SaveChangesAsync());
            Assert.Equal(547,MessageIdempotencyPolicy.SqlErrorNumber(badOwner));await tx.RollbackAsync();
        }
        db.ChangeTracker.Clear();Assert.False(await db.DriverDocuments.AnyAsync(d=>d.DocumentPath=="synthetic-rollback-only"));
    }
}
