using fyp_Humrah.Data;
using fyp_Humrah.Models;
using fyp_Humrah.DTOs.CostSharing;
using fyp_Humrah.Services.CostSharing.CostFinalization;
using fyp_Humrah.Services.RideManagement.DriverRide;
using Microsoft.EntityFrameworkCore;
using Xunit;
namespace HumRah.Tests.Completion;
[Collection("Auth acceptance sequential")]
public class InvitationEstimateProviderTests
{
    private static customDbContext Context()=>new(new DbContextOptionsBuilder<customDbContext>().UseSqlServer(Environment.GetEnvironmentVariable("HUMRAH_TEST_CONNECTION")).Options);
    private static async Task Guard(customDbContext db)
    {
        await db.Database.OpenConnectionAsync();
        await using var cmd=db.Database.GetDbConnection().CreateCommand();
        cmd.CommandText="SELECT CASE WHEN DB_NAME()='fyp_Humrah_Test' AND ORIGINAL_LOGIN()='humrah_test_user' AND ISNULL(HAS_DBACCESS('fyp_Humrah'),0)=0 AND IS_SRVROLEMEMBER('sysadmin')=0 AND IS_MEMBER('db_owner')=0 THEN 1 ELSE 0 END";
        Assert.Equal(1,Convert.ToInt32(await cmd.ExecuteScalarAsync()));
    }
    private static FareQuoteDto Quote()=>new(){JourneyCostSnapshot=1000m,EstimatedAmount=100m,MaximumAmount=120m,SharedJourneyAmount=100m,SharedDistanceKm=5m};
    private static async Task<RideRequest> Seed(customDbContext db,bool driverInvitation)
    {
        var q=await db.RideRequests.AsNoTracking().Where(q=>q.RiderUserId!=null &&
            db.Users.Any(u=>u.UserId==q.RiderUserId && u.Email!=null && u.Email.EndsWith("@example.test")) &&
            db.RideShares.Any(r=>r.RideShareId==q.RideShareId && r.DriverUserId!=null && r.DriverUserId!=q.RiderUserId))
            .OrderByDescending(q=>q.RequestId).FirstAsync();
        var driver=await db.RideShares.Where(r=>r.RideShareId==q.RideShareId).Select(r=>r.DriverUserId).SingleAsync();
        // Rollback fixture: terminal request active-request uniqueness ko affect nahi karti.
        var request=new RideRequest{RideShareId=q.RideShareId,TripPlanId=q.TripPlanId,RiderUserId=q.RiderUserId,
            InitiatedByUserId=driverInvitation?driver:q.RiderUserId,RequestedSeats=1,LuggageBags=0,
            PickupLocation="Synthetic estimate test",DropoffLocation="Synthetic estimate test",
            PickupLatitude=q.PickupLatitude,PickupLongitude=q.PickupLongitude,DropoffLatitude=q.DropoffLatitude,DropoffLongitude=q.DropoffLongitude,
            PickupRouteKm=q.PickupRouteKm,DropoffRouteKm=q.DropoffRouteKm,RequestStatus="Cancelled",RequestedAt=DateTime.UtcNow,PreferenceAgreementJson="{}"};
        db.RideRequests.Add(request);await db.SaveChangesAsync();return request;
    }
    [Fact] public async Task ProvisionalEstimateIsAcceptedAndLockedInSameRow()
    {
        await using var db=Context();await Guard(db);await using var tx=await db.Database.BeginTransactionAsync();
        var request=await Seed(db,true);var service=new CostFinalizationService(db);
        var calc=await service.CreateEstimateAsync(request.RequestId,Quote(),null);await db.SaveChangesAsync();
        Assert.Equal(100m,calc.EstimatedAmount);Assert.Null(calc.MaximumAcceptedAmount);Assert.Null(calc.LockedAmount);Assert.Null(calc.CurrentAmount);Assert.Null(calc.FinalAmount);
        var requests=new fyp_Humrah.Services.Booking.RideRequest.RideRequestService(db,null!,null!,null!,null!,null!,null!,null!);
        var dto=await requests.GetByIdAsync(request.InitiatedByUserId!.Value,request.RequestId);
        Assert.Equal(await db.Users.Where(u=>u.UserId==request.RiderUserId).Select(u=>u.FullName).SingleAsync(),dto.RiderName);
        Assert.Equal(100m,dto.EstimatedAmount);Assert.Equal(120m,dto.MaximumAmount);Assert.Null(dto.MaximumAcceptedAmount);Assert.Null(dto.BookingId);Assert.Equal(5m,dto.SharedDistanceKm);Assert.False(dto.CanCancel);Assert.NotNull(dto.ExpiresAt);
        int id=calc.CostCalculationId;
        var updated=await service.CreateEstimateAsync(request.RequestId,Quote(),120m);await db.SaveChangesAsync();Assert.Equal(id,updated.CostCalculationId);
        await service.LockAsync(request.RequestId,Quote());await db.SaveChangesAsync();
        Assert.Equal("Locked",updated.CalculationStatus);Assert.Equal(120m,updated.MaximumAcceptedAmount);Assert.Equal(100m,updated.LockedAmount);
        Assert.Equal(1,await db.RideCostCalculations.CountAsync(c=>c.RequestId==request.RequestId));await tx.RollbackAsync();
    }
    [Fact] public async Task RiderCannotOmitMaximumConsent()
    {
        await using var db=Context();await Guard(db);await using var tx=await db.Database.BeginTransactionAsync();
        var request=await Seed(db,false);var service=new CostFinalizationService(db);
        Assert.Equal(400,(await Assert.ThrowsAsync<RideOperationException>(()=>service.CreateEstimateAsync(request.RequestId,Quote(),null))).StatusCode);
        Assert.False(await db.RideCostCalculations.AnyAsync(c=>c.RequestId==request.RequestId));await tx.RollbackAsync();
    }
    [Fact] public async Task ProvisionalCannotLockOrAcceptChangedSnapshot()
    {
        await using var db=Context();await Guard(db);await using var tx=await db.Database.BeginTransactionAsync();
        var request=await Seed(db,true);var service=new CostFinalizationService(db);
        var calc=await service.CreateEstimateAsync(request.RequestId,Quote(),null);await db.SaveChangesAsync();
        Assert.Equal(409,(await Assert.ThrowsAsync<RideOperationException>(()=>service.LockAsync(request.RequestId,Quote()))).StatusCode);
        var changed=Quote();changed.JourneyCostSnapshot=2000m;
        Assert.Equal(409,(await Assert.ThrowsAsync<RideOperationException>(()=>service.CreateEstimateAsync(request.RequestId,changed,120m))).StatusCode);
        Assert.Null(calc.MaximumAcceptedAmount);Assert.Equal(1000m,calc.JourneyCostSnapshot);await tx.RollbackAsync();
    }
}
