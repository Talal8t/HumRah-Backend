using fyp_Humrah.Data;
using fyp_Humrah.DTOs.Groups;
using fyp_Humrah.DTOs.Messaging;
using fyp_Humrah.DTOs.Vehicle;
using fyp_Humrah.DTOs.RideTracking;
using fyp_Humrah.Models;
using fyp_Humrah.Services.Common.RealTime;
using fyp_Humrah.Services.Common.Notifications;
using fyp_Humrah.Services.Common.RideSharing;
using fyp_Humrah.Services.Groups;
using fyp_Humrah.Services.Booking.RideRequest;
using fyp_Humrah.Services.RideManagement.DriverRide;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;
namespace HumRah.Tests.Completion;
[Collection("Auth acceptance sequential")]
public class FinalExpiryTests
{
    private static customDbContext Context()=>new(new DbContextOptionsBuilder<customDbContext>().UseSqlServer(Environment.GetEnvironmentVariable("HUMRAH_TEST_CONNECTION")).Options,
        Options.Create(new MessageIdempotencyOptions{Enabled=true}),Options.Create(new VehicleManagementOptions{Enabled=true}),Options.Create(new JourneyShareOptions{Enabled=true}));
    private static async Task Guard(customDbContext db)
    {
        await db.Database.OpenConnectionAsync();Assert.Equal("fyp_Humrah_Test",db.Database.GetDbConnection().Database);
        await using var c=db.Database.GetDbConnection().CreateCommand();c.CommandText="SELECT CASE WHEN ORIGINAL_LOGIN()='humrah_test_user' AND HAS_DBACCESS('fyp_Humrah')=0 THEN 1 ELSE 0 END";Assert.Equal(1,(int?)await c.ExecuteScalarAsync());
    }
    [Fact] public async Task InvitationExpiryAllowsReinvitationWithoutDeletingHistory()
    {
        await using var db=Context();await Guard(db);var ids=await db.Users.Where(u=>u.Email!=null && u.Email.EndsWith("@example.test")).OrderByDescending(u=>u.UserId).Select(u=>u.UserId).Take(2).ToListAsync();Assert.Equal(2,ids.Count);
        var clock=new Clock();var realtime=new Realtime();var service=new GroupService(db,null!,realtime,NullLogger<GroupService>.Instance,new NotificationService(db,realtime),clock);
        var group=await service.CreateAsync(ids[0],new CreateGroupDto{GroupName="Synthetic deterministic expiry"});
        var first=await service.InviteAsync(ids[0],group.GroupId,new GroupInviteDto{ReceiverUserId=ids[1]});
        clock.Value=clock.Value.AddDays(8);
        var retry=await service.InviteAsync(ids[0],group.GroupId,new GroupInviteDto{ReceiverUserId=ids[1]});Assert.NotEqual(first.InvitationId,retry.InvitationId);
        Assert.Equal("Expired",(await db.GroupInvitations.AsNoTracking().SingleAsync(i=>i.InvitationId==first.InvitationId)).InvitationStatus);
        Assert.Equal("Pending",(await db.GroupInvitations.AsNoTracking().SingleAsync(i=>i.InvitationId==retry.InvitationId)).InvitationStatus);
        var accepted=await service.RespondAsync(ids[1],retry.InvitationId,true);Assert.NotNull(accepted);
        Assert.Equal(2,await db.GroupInvitations.CountAsync(i=>i.GroupId==group.GroupId && i.ReceiverUserId==ids[1]));
    }
    [Fact] public async Task ExpiredShareRejectedUsingClockWithoutChangingPersistedExpiry()
    {
        await using var db=Context();await Guard(db);
        var ride=await db.RideShares.AsNoTracking().Where(r=>r.RideStatus=="Scheduled" && r.DriverUserId!=null && db.Users.Any(u=>u.UserId==r.DriverUserId && u.Email!=null && u.Email.EndsWith("@example.test"))).OrderByDescending(r=>r.RideShareId).FirstAsync();
        var clock=new Clock();var service=new RideSharingService(db,Options.Create(new JourneyShareOptions{Enabled=true}),Options.Create(new TrackingOptions()),clock);
        var result=System.Text.Json.JsonSerializer.SerializeToElement(await service.CreateAsync(ride.DriverUserId!.Value,ride.RideShareId,new CreateJourneyShareDto{ExpiresMinutes=1}));
        string token=result.GetProperty("relativeUrl").GetString()!.Split("#token=")[1];
        clock.Value=clock.Value.AddMinutes(2);var error=await Assert.ThrowsAsync<RideOperationException>(()=>service.ReadAsync(token));Assert.Equal(410,error.StatusCode);
        var id=result.GetProperty("ShareRideId").GetInt32();var saved=await db.ShareRides.AsNoTracking().SingleAsync(s=>s.ShareRideId==id);Assert.True(saved.ExpiresAt<DateTime.UtcNow.AddMinutes(2));Assert.Null(saved.RevokedAt);
    }
    [Fact] public void EffectiveRequestExpiryUsesControlledClockAndDoesNotRewriteHistory()
    {
        using var db=Context();var clock=new Clock();var service=new RideRequestService(db,null!,null!,null!,null!,null!,null!,null!,clock);
        var request=new RideRequest{RequestStatus="Pending"};var ride=new RideShare{RideStatus="Scheduled",DepartureTime=clock.Value.UtcDateTime.AddMinutes(1)};
        var plan=new RiderTripPlan{PlanStatus="Active",ExpiresAt=clock.Value.UtcDateTime.AddMinutes(2),DepartureWindowEnd=clock.Value.UtcDateTime.AddMinutes(2)};
        var method=typeof(RideRequestService).GetMethod("GetEffectiveStatus",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)!;
        Assert.Equal("Pending",method.Invoke(service,new object[]{request,ride,plan}));clock.Value=clock.Value.AddMinutes(3);
        Assert.Equal("Expired",method.Invoke(service,new object[]{request,ride,plan}));Assert.Equal("Pending",request.RequestStatus);
    }
    private sealed class Clock:TimeProvider{public DateTimeOffset Value=DateTimeOffset.UtcNow;public override DateTimeOffset GetUtcNow()=>Value;}
    private sealed class Realtime:IRealtimeService
    {
        public Task UserChangedAsync(int id,string resource)=>Task.CompletedTask;public Task RequestChangedAsync(int id)=>Task.CompletedTask;
        public Task BookingChangedAsync(int id)=>Task.CompletedTask;public Task LifecycleChangedAsync(int id,int? bookingId=null)=>Task.CompletedTask;
        public Task TrackingChangedAsync(int id,int? bookingId)=>Task.CompletedTask;public Task PickupEtaChangedAsync(int id)=>Task.CompletedTask;public Task NavigationChangedAsync(int id)=>Task.CompletedTask;
    }
}

