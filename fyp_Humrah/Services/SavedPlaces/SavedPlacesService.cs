using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using fyp_Humrah.Data;
using fyp_Humrah.Infrastructure;

namespace fyp_Humrah.Services.SavedPlaces;

// DTO ke typed stopovers raw JSON ki jagah valid points accept karte hain.
public class SavedPoint
{
    [Required, StringLength(200, MinimumLength = 1)]
    public string LocationName { get; set; } = "";
    [System.Text.Json.Serialization.JsonRequired, Range(-90, 90)] public decimal Latitude { get; set; }
    [System.Text.Json.Serialization.JsonRequired, Range(-180, 180)] public decimal Longitude { get; set; }
}
public class SavedLocationInput
{
    [Required, StringLength(100)] public string Label { get; set; } = "";
    [Required, StringLength(300)] public string Address { get; set; } = "";
    [System.Text.Json.Serialization.JsonRequired, Range(-90, 90)] public decimal Latitude { get; set; }
    [System.Text.Json.Serialization.JsonRequired, Range(-180, 180)] public decimal Longitude { get; set; }
}
public class SavedRouteInput
{
    [Required, StringLength(100)] public string RouteName { get; set; } = "";
    [Required, StringLength(200)] public string Origin { get; set; } = "";
    [Required, StringLength(200)] public string Destination { get; set; } = "";
    [System.Text.Json.Serialization.JsonRequired, Range(-90, 90)] public decimal OriginLatitude { get; set; }
    [System.Text.Json.Serialization.JsonRequired, Range(-180, 180)] public decimal OriginLongitude { get; set; }
    [System.Text.Json.Serialization.JsonRequired, Range(-90, 90)] public decimal DestinationLatitude { get; set; }
    [System.Text.Json.Serialization.JsonRequired, Range(-180, 180)] public decimal DestinationLongitude { get; set; }
    [Required, MaxLength(5)] public List<SavedPoint> Stopovers { get; set; } = [];
}
public class SavedLocation : SavedLocationInput
{
    public int SavedLocationId { get; set; }
    public int UserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
public class SavedRoute
{
    public int SavedRouteId { get; set; }
    public int UserId { get; set; }
    public string RouteName { get; set; } = "";
    public string Origin { get; set; } = "";
    public string Destination { get; set; } = "";
    public decimal OriginLatitude { get; set; }
    public decimal OriginLongitude { get; set; }
    public decimal DestinationLatitude { get; set; }
    public decimal DestinationLongitude { get; set; }
    public string StopoversJson { get; set; } = "[]";
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
public interface ISavedPlacesService
{
    Task<List<SavedLocation>> Locations(int userId);
    Task<List<SavedRoute>> Routes(int userId);
    Task<SavedLocation?> SaveLocation(int userId, int? id, SavedLocationInput input, int limit);
    Task<SavedRoute?> SaveRoute(int userId, int? id, SavedRouteInput input, int limit);
    Task<bool> DeleteLocation(int userId, int id);
    Task<bool> DeleteRoute(int userId, int id);
}
public class SavedPlacesService(customDbContext db) : ISavedPlacesService
{
    public Task<List<SavedLocation>> Locations(int userId) =>
        db.Set<SavedLocation>().AsNoTracking().Where(x => x.UserId == userId).OrderBy(x => x.SavedLocationId).ToListAsync();
    public Task<List<SavedRoute>> Routes(int userId) =>
        db.Set<SavedRoute>().AsNoTracking().Where(x => x.UserId == userId).OrderBy(x => x.SavedRouteId).ToListAsync();

    public static string ValidateStops(List<SavedPoint> points)
    {
        if (points == null || points.Count > 5)
            throw new ArgumentException("Maximum five valid stopovers are allowed.");
        foreach (var point in points)
        {
            if (point == null || !Validator.TryValidateObject(point, new ValidationContext(point), [], true) ||
                string.IsNullOrWhiteSpace(point.LocationName))
                throw new ArgumentException("Invalid stopover.");
        }
        string json = JsonSerializer.Serialize(points);
        if (json.Length * 2 > 16384)
            throw new ArgumentException("Stopovers are too large.");
        return json;
    }
    public async Task<SavedLocation?> SaveLocation(int userId, int? id, SavedLocationInput input, int limit)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        await HumrahWriteCoordinator.AcquireResourcesAsync(db, [(HumrahWriteCoordinator.ResourceKind.User, userId)]);
        if (!await AccountWriteLock.AcquireAsync(db, userId)) return null;
        var set = db.Set<SavedLocation>();
        var row = id.HasValue ? await set.SingleOrDefaultAsync(x => x.UserId == userId && x.SavedLocationId == id) : new SavedLocation { UserId = userId, CreatedAt = DateTime.UtcNow };
        if (row == null) return null;
        // Account lock ke andar count aur insert aik saath protect hain.
        if (!id.HasValue && await set.CountAsync(x => x.UserId == userId) >= limit)
            throw new InvalidOperationException("Saved location limit reached.");
        row.Label = input.Label.Trim(); row.Address = input.Address.Trim();
        row.Latitude = input.Latitude; row.Longitude = input.Longitude;
        row.UpdatedAt = id.HasValue ? DateTime.UtcNow : null;
        if (!id.HasValue) set.Add(row);
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return row;
    }
    public async Task<SavedRoute?> SaveRoute(int userId, int? id, SavedRouteInput input, int limit)
    {
        string json = ValidateStops(input.Stopovers);
        await using var tx = await db.Database.BeginTransactionAsync();
        await HumrahWriteCoordinator.AcquireResourcesAsync(db, [(HumrahWriteCoordinator.ResourceKind.User, userId)]);
        if (!await AccountWriteLock.AcquireAsync(db, userId)) return null;
        var set = db.Set<SavedRoute>();
        var row = id.HasValue ? await set.SingleOrDefaultAsync(x => x.UserId == userId && x.SavedRouteId == id) : new SavedRoute { UserId = userId, CreatedAt = DateTime.UtcNow };
        if (row == null) return null;
        if (!id.HasValue && await set.CountAsync(x => x.UserId == userId) >= limit)
            throw new InvalidOperationException("Saved route limit reached.");
        row.RouteName = input.RouteName.Trim(); row.Origin = input.Origin.Trim(); row.Destination = input.Destination.Trim();
        row.OriginLatitude = input.OriginLatitude; row.OriginLongitude = input.OriginLongitude;
        row.DestinationLatitude = input.DestinationLatitude; row.DestinationLongitude = input.DestinationLongitude;
        row.StopoversJson = json; row.UpdatedAt = id.HasValue ? DateTime.UtcNow : null;
        if (!id.HasValue) set.Add(row);
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return row;
    }
    public async Task<bool> DeleteLocation(int userId, int id) =>
        await db.Set<SavedLocation>().Where(x => x.UserId == userId && x.SavedLocationId == id).ExecuteDeleteAsync() == 1;
    public async Task<bool> DeleteRoute(int userId, int id) =>
        await db.Set<SavedRoute>().Where(x => x.UserId == userId && x.SavedRouteId == id).ExecuteDeleteAsync() == 1;
}

