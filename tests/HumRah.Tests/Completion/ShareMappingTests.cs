using fyp_Humrah.Data;
using fyp_Humrah.DTOs.Messaging;
using fyp_Humrah.DTOs.Vehicle;
using fyp_Humrah.Models;
using fyp_Humrah.Services.Common.RideSharing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;
namespace HumRah.Tests.Completion;
public class ShareMappingTests
{
    [Theory][InlineData(false)][InlineData(true)]
    public void ReusesActualShareRideAndGatesOnlyTheNewColumns(bool enabled)
    {
        using var db=new customDbContext(new DbContextOptionsBuilder<customDbContext>().UseSqlServer("Server=localhost;Database=unused;Integrated Security=true").Options,
            Options.Create(new MessageIdempotencyOptions()),Options.Create(new VehicleManagementOptions()),Options.Create(new JourneyShareOptions{Enabled=enabled}));
        var entity=db.Model.FindEntityType(typeof(ShareRide))!;Assert.Equal("ShareRide",entity.GetTableName());
        Assert.Equal(typeof(int),entity.FindPrimaryKey()!.Properties.Single().ClrType);
        Assert.DoesNotContain(db.Model.GetEntityTypes(),e=>e.GetTableName()=="JourneyShare");
        Assert.Equal(enabled,entity.FindProperty(nameof(ShareRide.BookingId))!=null);
        string sql=db.ShareRides.ToQueryString();Assert.Equal(enabled,sql.Contains("[BookingId]"));Assert.Equal(enabled,sql.Contains("[IncludeOwnLocation]"));
    }
}
