using System.Text.Json;
using fyp_Humrah.Data;
using fyp_Humrah.Services.Booking.RideRequest;
using fyp_Humrah.Services.Matching.RouteMatching;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Humrah.Backend.Tests;

public sealed class ConfiguredSqlTests
{
    [ConfiguredSqlFact]
    public async Task EfRideClaimExecutesInsideTransactionWithoutWritingRows()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "fyp_Humrah.slnx")))
            directory = directory.Parent;

        Assert.NotNull(directory);
        var project = Path.Combine(directory.FullName, "fyp_Humrah");
        var value = Connection(Path.Combine(project, "appsettings.Development.json")) ??
                    Connection(Path.Combine(project, "appsettings.json"));
        Assert.False(string.IsNullOrWhiteSpace(value));
        var settings = new SqlConnectionStringBuilder(value) { ConnectTimeout = 5 };
        Assert.Equal("fyp_Humrah", settings.InitialCatalog);
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var options = new DbContextOptionsBuilder<customDbContext>()
            .UseSqlServer(settings.ConnectionString, sql => sql.CommandTimeout(5)).Options;

        await using var db = new customDbContext(options);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation.Token);
        var service = new RideRequestService(db, new RouteMatchingService());
        Assert.Null(await service.ClaimRideAsync(0, ride => ride.RideShareId > 0, cancellation.Token));
        await transaction.RollbackAsync(cancellation.Token);

        var preview = new fyp_Humrah.Services.Routing.RequestItineraryPreviewService(
            db, new RouteMatchingService(), new fyp_Humrah.Services.Routing.BookingItineraryService(new NoRouting()));
        Assert.Equal(404, (await preview.PreviewAsync(0, 0, 0, cancellation.Token)).Status);
    }

    private sealed class NoRouting : fyp_Humrah.Services.Routing.IRoutingService
    {
        public Task<fyp_Humrah.Services.Routing.RoutePreviewResult> PreviewAsync(
            fyp_Humrah.DTOs.Routing.RoutePreviewRequest request, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("A missing request must not contact the routing provider.");
    }

    private static string? Connection(string file)
    {
        if (!File.Exists(file))
            return null;

        using var settings = JsonDocument.Parse(File.ReadAllText(file));
        return settings.RootElement.TryGetProperty("ConnectionStrings", out var strings) &&
            strings.TryGetProperty("DefaultConnection", out var value) ? value.GetString() : null;
    }

    private sealed class ConfiguredSqlFactAttribute : FactAttribute
    {
        public ConfiguredSqlFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("HUMRAH_SQL_SMOKE") != "1")
                Skip = "Opt in to the configured SQL Server smoke test.";
        }
    }
}
