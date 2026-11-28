using fyp_Humrah.Data;
using fyp_Humrah.DTOs.Messaging;
using fyp_Humrah.DTOs.Vehicle;
using fyp_Humrah.Services.Groups;
using fyp_Humrah.Services.Matching.MatchingFilters;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;
namespace HumRah.Tests.Completion;
[Collection("Auth acceptance sequential")]
public class FinalLuggageTests
{
    [Fact] public async Task LuggageBoundaryUsesRealCatalogAndPersistedRouteFixturesWithoutDatabaseOverrides()
    {
        await using var db=new customDbContext(new DbContextOptionsBuilder<customDbContext>().UseSqlServer(Environment.GetEnvironmentVariable("HUMRAH_TEST_CONNECTION")).Options,
            Options.Create(new MessageIdempotencyOptions{Enabled=true}),Options.Create(new VehicleManagementOptions{Enabled=true}));
        await db.Database.OpenConnectionAsync();Assert.Equal("fyp_Humrah_Test",db.Database.GetDbConnection().Database);
        await using var proof=db.Database.GetDbConnection().CreateCommand();proof.CommandText="SELECT CASE WHEN ORIGINAL_LOGIN()='humrah_test_user' AND HAS_DBACCESS('fyp_Humrah')=0 THEN 1 ELSE 0 END";Assert.Equal(1,(int?)await proof.ExecuteScalarAsync());
        var now=DateTime.UtcNow;
        var rides=await db.RideShares.AsNoTracking().Where(r=>r.RideStatus=="Scheduled" && r.DepartureTime>now && db.Users.Any(u=>u.UserId==r.DriverUserId && u.DriverVerified==true && u.Email!=null && u.Email.EndsWith("@example.test"))).OrderByDescending(r=>r.RideShareId).Take(30).ToListAsync();
        var plans=await db.RiderTripPlans.AsNoTracking().Where(p=>p.PlanStatus=="Active" && p.ExpiresAt>now && p.DepartureWindowEnd>now && p.RequiredSeats==1).OrderByDescending(p=>p.TripPlanId).Take(50).ToListAsync();
        string fixture=Environment.GetEnvironmentVariable("HUMRAH_LUGGAGE_FIXTURE")!;
        if(!string.IsNullOrEmpty(fixture))
        {
            var data=System.Text.Json.JsonDocument.Parse(await File.ReadAllTextAsync(fixture)).RootElement;
            int rideId=data.GetProperty("RideId").GetInt32(),planId=data.GetProperty("TripPlanId").GetInt32();
            rides=await db.RideShares.AsNoTracking().Where(r=>r.RideShareId==rideId).ToListAsync();
            plans=await db.RiderTripPlans.AsNoTracking().Where(p=>p.TripPlanId==planId).ToListAsync();
        }
        var filter=new MatchingFilterService(db,new GroupRideAccessService(db));bool found=false;
        foreach(var ride in rides)
        {
            foreach(var plan in plans.Where(p=>p.UserId!=ride.DriverUserId))
            {
                // Sirf in-memory boundary inputs change hotay hain; persisted fixtures bilkul unchanged.
                ride.LuggageCapacity=1;plan.LuggageBags=0;
                if(await filter.GetCompatibleAgreementAsync(ride,plan)==null)continue;
                found=true;plan.LuggageBags=1;Assert.NotNull(await filter.GetCompatibleAgreementAsync(ride,plan));
                plan.LuggageBags=2;Assert.Null(await filter.GetCompatibleAgreementAsync(ride,plan));
                plan.LuggageBags=-1;Assert.Null(await filter.GetCompatibleAgreementAsync(ride,plan));
                ride.LuggageCapacity=0;plan.LuggageBags=0;Assert.NotNull(await filter.GetCompatibleAgreementAsync(ride,plan));
                plan.LuggageBags=1;Assert.Null(await filter.GetCompatibleAgreementAsync(ride,plan));break;
            }
            if(found)break;
        }
        Assert.True(found,"Eligible real synthetic matching fixtures required.");
    }
}


