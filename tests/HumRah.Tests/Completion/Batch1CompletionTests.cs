using fyp_Humrah.Data;
using fyp_Humrah.DTOs.Messaging;
using fyp_Humrah.DTOs.Vehicle;
using fyp_Humrah.Infrastructure;
using fyp_Humrah.Models;
using fyp_Humrah.Services.VehicleManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;
namespace HumRah.Tests.Completion;
public class Batch1CompletionTests
{
    [Theory] [InlineData("Car",1,true)] [InlineData("Car",20,true)] [InlineData("Car",0,false)]
    [InlineData("Motorcycle",1,true)] [InlineData("Motorcycle",2,false)] [InlineData("Other",1,false)]
    public void VehicleCapacityPolicy(string type,int seats,bool valid)=>Assert.Equal(valid,VehicleEligibility.ValidTypeAndCapacity(type,seats));
    [Theory] [InlineData(" ab-123 ","AB123")] [InlineData("ABC 123","ABC123")]
    public void RegistrationNormalizationMatchesSqlExpression(string raw,string normalized)=>Assert.Equal(normalized,VehicleEligibility.NormalizeRegistration(raw));
    [Theory] [InlineData(false)] [InlineData(true)]
    public void VehicleMappingAndQueryAreSafeBeforeApproval(bool enabled)
    {
        using var db=new customDbContext(new DbContextOptionsBuilder<customDbContext>()
            .UseSqlServer("Server=localhost;Database=unused;Integrated Security=true").Options,
            Options.Create(new MessageIdempotencyOptions()),Options.Create(new VehicleManagementOptions{Enabled=enabled}));
        var model=db.Model.FindEntityType(typeof(Vehicle))!;
        Assert.Equal(enabled,model.FindProperty(nameof(Vehicle.RowVersion))!=null);
        Assert.Equal(enabled,db.Model.FindEntityType(typeof(DriverDocument))!.FindProperty(nameof(DriverDocument.VehicleId))!=null);
        string sql=VehicleEligibility.Query(db).ToQueryString();Assert.Equal(enabled,sql.Contains("IsActive"));
        if(enabled)Assert.Equal(1,model.GetKeys().Count(k=>k.Properties.Select(p=>p.Name).SequenceEqual(new[]{"VehicleId","UserId"})));
    }
    [Fact] public async Task CoordinationRequiresAnExplicitEfTransaction()
    {
        using var db=new customDbContext(new DbContextOptionsBuilder<customDbContext>().UseSqlServer("Server=localhost;Database=unused;Integrated Security=true").Options);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>HumrahWriteCoordinator.AcquireResourcesAsync(db, [(HumrahWriteCoordinator.ResourceKind.User, 1)]));
    }
}
