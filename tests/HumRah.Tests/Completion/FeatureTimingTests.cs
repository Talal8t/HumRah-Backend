using fyp_Humrah.Models;
using fyp_Humrah.Services.Groups;
using fyp_Humrah.Services.RideManagement.RideLifecycle;
using Xunit;
namespace HumRah.Tests.Completion;
public class FeatureTimingTests
{
    private static readonly DateTime Now=new(2026,12,8,10,0,0,DateTimeKind.Utc);
    [Theory]
    [InlineData("Scheduled",-1,false,true)]
    [InlineData("Scheduled",0,false,true)]
    [InlineData("Scheduled",1,false,false)]
    [InlineData("Scheduled",-1,true,false)]
    [InlineData("InProgress",-1,false,false)]
    [InlineData("Completed",-1,false,false)]
    [InlineData("Cancelled",-1,false,false)]
    [InlineData("Expired",-1,false,false)]
    public void ExpiryProtectsBookingsAndTerminalStates(string status,int minutes,bool booked,bool expected) =>
        Assert.Equal(expected,RideLifecycleService.ShouldExpireUnbooked(new RideShare{RideStatus=status,DepartureTime=Now.AddMinutes(minutes)},Now,booked));
    private static GroupSchedule Schedule()=>new(){IsActive=true,EffectiveFrom=new DateOnly(2026,12,1),DepartureTime=new TimeOnly(15,30),DaysOfWeekMask=2};
    [Fact] public void PakistanClockConvertedOnce()=>Assert.Equal(new DateTime(2026,12,8,10,30,0,DateTimeKind.Utc),GroupService.NextScheduleDepartureUtc(Schedule(),Now));
    [Fact] public void PastDepartureRollsToNextWeek()=>Assert.Equal(new DateTime(2026,12,15,10,30,0,DateTimeKind.Utc),GroupService.NextScheduleDepartureUtc(Schedule(),Now.AddHours(1)));
    [Fact] public void EffectiveEndIsRespected(){var s=Schedule();s.EffectiveUntil=new DateOnly(2026,12,8);Assert.Null(GroupService.NextScheduleDepartureUtc(s,Now.AddHours(1)));}
    [Fact] public void FutureEffectiveStartIsRespected(){var s=Schedule();s.EffectiveFrom=new DateOnly(2026,12,20);Assert.Equal(new DateTime(2026,12,22,10,30,0,DateTimeKind.Utc),GroupService.NextScheduleDepartureUtc(s,Now));}
    [Fact] public void InactiveHasNoNextDeparture(){var s=Schedule();s.IsActive=false;Assert.Null(GroupService.NextScheduleDepartureUtc(s,Now));}
}
