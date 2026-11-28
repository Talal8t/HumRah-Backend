using fyp_Humrah.Services.SavedPlaces;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Data;

public partial class customDbContext
{
    private static void ConfigureSavedPlaces(ModelBuilder modelBuilder)
    {
        var location = modelBuilder.Entity<SavedLocation>();
        location.ToTable("SavedLocation", "dbo");
        location.HasKey(x => x.SavedLocationId);
        location.Property(x => x.Label).HasMaxLength(100);
        location.Property(x => x.Address).HasMaxLength(300);
        location.Property(x => x.Latitude).HasPrecision(9, 6);
        location.Property(x => x.Longitude).HasPrecision(9, 6);
        location.HasOne<fyp_Humrah.Models.User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);

        var route = modelBuilder.Entity<SavedRoute>();
        route.ToTable("SavedRoute", "dbo");
        route.HasKey(x => x.SavedRouteId);
        route.Property(x => x.RouteName).HasMaxLength(100);
        route.Property(x => x.Origin).HasMaxLength(200);
        route.Property(x => x.Destination).HasMaxLength(200);
        route.Property(x => x.StopoversJson).IsRequired();
        route.Property(x => x.OriginLatitude).HasPrecision(9, 6);
        route.Property(x => x.OriginLongitude).HasPrecision(9, 6);
        route.Property(x => x.DestinationLatitude).HasPrecision(9, 6);
        route.Property(x => x.DestinationLongitude).HasPrecision(9, 6);
        route.HasOne<fyp_Humrah.Models.User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
    }
}
