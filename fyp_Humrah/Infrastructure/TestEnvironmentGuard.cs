using System.Net;
using System.Diagnostics;
using System.Text.Json;
using fyp_humrah.Data;
using fyp_Humrah.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Infrastructure;

internal static class TestEnvironmentGuard
{
    internal const string LocalDirectory = "tests/.local";
    private const string TestDatabase = "fyp_Humrah_Test";

    public static async Task ConfigureAsync(WebApplicationBuilder builder)
    {
        // Test credentials process environment se aayengi; production fallback nahi.
        string? connection = Environment.GetEnvironmentVariable("HUMRAH_TEST_CONNECTION");
        string? signingKey = Environment.GetEnvironmentVariable("HUMRAH_TEST_JWT_KEY");
        if (string.IsNullOrWhiteSpace(connection) ||
            connection != builder.Configuration.GetConnectionString("DefaultConnection") ||
            string.IsNullOrWhiteSpace(signingKey) ||
            signingKey != builder.Configuration["Jwt:Key"] ||
            builder.Configuration["Jwt:Issuer"] != "HumRah.Testing" ||
            builder.Configuration["Jwt:Audience"] != "HumRah.Testing" ||
            builder.Configuration.GetSection("Kestrel:Endpoints").Exists())
            throw new InvalidOperationException("Explicit isolated test configuration is required.");

        try
        {
            if (Convert.FromBase64String(signingKey).Length < 32)
                throw new FormatException();
        }
        catch (FormatException)
        {
            throw new InvalidOperationException("Invalid test signing key.");
        }

        SqlConnectionStringBuilder sql;
        try
        {
            sql = new SqlConnectionStringBuilder(connection);
        }
        catch (ArgumentException)
        {
            throw new InvalidOperationException("Invalid test database configuration.");
        }

        if (!string.Equals(sql.InitialCatalog, TestDatabase, StringComparison.OrdinalIgnoreCase) ||
            !string.IsNullOrEmpty(sql.AttachDBFilename) ||
            !string.IsNullOrEmpty(sql.FailoverPartner) || sql.ConnectTimeout is < 1 or > 15)
            throw new InvalidOperationException("Unsafe test database configuration.");

        // Dono registered DbContexts isi validated DefaultConnection ko use karti hain.
        // Worker start hone se pehle live catalog aur principal check karna.
        string sqlStage = "connection-open";
        try
        {
            await using var db = new SqlConnection(sql.ConnectionString);
            await db.OpenAsync();
            sqlStage = "principal-check";
            await using var command = db.CreateCommand();
            command.CommandTimeout = 8;
            command.CommandText = """
                SELECT CASE WHEN DB_NAME() = N'fyp_Humrah_Test'
                    AND IS_SRVROLEMEMBER(N'sysadmin') = 0
                    AND IS_SRVROLEMEMBER(N'dbcreator') = 0
                    AND IS_MEMBER(N'db_owner') = 0
                    AND IS_MEMBER(N'db_ddladmin') = 0
                    AND IS_MEMBER(N'db_securityadmin') = 0
                    AND ISNULL(HAS_PERMS_BY_NAME(DB_NAME(), N'DATABASE', N'CONTROL'), 0) = 0
                    AND ISNULL(HAS_PERMS_BY_NAME(DB_NAME(), N'DATABASE', N'ALTER'), 0) = 0
                    AND ISNULL(HAS_DBACCESS(N'fyp_Humrah'), 0) = 0
                    AND NOT EXISTS (SELECT 1 FROM sys.databases
                        WHERE database_id > 4 AND name <> DB_NAME()
                          AND HAS_DBACCESS(name) = 1)
                    THEN 1 ELSE 0 END
                """;
            if ((int?)await command.ExecuteScalarAsync() != 1)
                throw new InvalidOperationException("Test database principal is not isolated.");

            sqlStage = "schema-check";
            command.CommandText = """
                SELECT CASE WHEN OBJECT_ID(N'dbo.User', N'U') IS NOT NULL
                    AND OBJECT_ID(N'dbo.EmergencyContact', N'U') IS NOT NULL
                    AND OBJECT_ID(N'dbo.Notification', N'U') IS NOT NULL
                    AND OBJECT_ID(N'dbo.RideNavigationState', N'U') IS NOT NULL
                    THEN 1 ELSE 0 END
                """;
            if ((int?)await command.ExecuteScalarAsync() != 1)
                throw new InvalidOperationException("Required test schema is missing.");
        }
        catch (SqlException ex)
        {
            // Sirf number aur pehchana hua phase log karo. SQL message mein connection details ho sakti hain.
            if (sqlStage == "connection-open")
            {
                string message = ex.Message;
                if (message.Contains("post-login", StringComparison.OrdinalIgnoreCase)) sqlStage = "post-login";
                else if (message.Contains("pre-login", StringComparison.OrdinalIgnoreCase)) sqlStage = "pre-login";
                else if (message.Contains("login phase", StringComparison.OrdinalIgnoreCase)) sqlStage = "login";
            }
            throw new InvalidOperationException(
                $"Test database connection could not be verified. SQL error {ex.Number}, phase {sqlStage}.");
        }

        if (!Uri.TryCreate(builder.Configuration["OSRM:BaseUrl"], UriKind.Absolute, out var osrm) ||
            !osrm.IsLoopback || osrm.Scheme is not ("http" or "https"))
            throw new InvalidOperationException("Testing requires a local OSRM URL.");

        // Test listener ko configured URL overrides se alag, loopback par bind karna.
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 5285));
    }

    internal static void RegisterSetupEvidence(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        string? expected = app.Configuration.GetConnectionString("DefaultConnection");
        var identity = scope.ServiceProvider.GetRequiredService<HumrahIdentityDbContext>();
        var application = scope.ServiceProvider.GetRequiredService<customDbContext>();
        var expectedConnection = new SqlConnectionStringBuilder(expected);
        // Dono EF connections ki manzil aur SQL login open karne se pehle check karna.
        foreach (var connection in new[]
        {
            identity.Database.GetDbConnection(),
            application.Database.GetDbConnection(),
        })
        {
            var settings = new SqlConnectionStringBuilder(connection.ConnectionString);
            if (settings.DataSource != expectedConnection.DataSource ||
                settings.InitialCatalog != TestDatabase ||
                settings.UserID != expectedConnection.UserID ||
                settings.IntegratedSecurity)
                throw new InvalidOperationException("Test DbContext target or login differs.");
            try
            {
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT CASE WHEN DB_NAME() = N'fyp_Humrah_Test' AND ORIGINAL_LOGIN() = N'humrah_test_user' AND ISNULL(HAS_DBACCESS(N'fyp_Humrah'), 0) = 0 THEN 1 ELSE 0 END";
                if ((int?)command.ExecuteScalar() != 1)
                    throw new InvalidOperationException("Test DbContext session is not isolated.");
            }
            catch (SqlException)
            {
                throw new InvalidOperationException("Test DbContext session could not be verified.");
            }
            finally
            {
                connection.Close();
            }
        }

        // Sirf isolated folders create karna aur startup evidence mein secrets nahi likhne.
        string uploads = GetUploadsRoot(app.Environment.ContentRootPath);
        Directory.CreateDirectory(Path.Combine(uploads, "DriverDocuments"));
        Directory.CreateDirectory(Path.Combine(uploads, "ProfilePhotos"));
        string marker = Path.Combine(Path.GetDirectoryName(uploads)!, "listener.json");
        app.Lifetime.ApplicationStarted.Register(() =>
        {
            using var process = Process.GetCurrentProcess();
            var evidence = new
            {
                Pid = process.Id,
                StartedAtTicks = process.StartTime.ToUniversalTime().Ticks.ToString(),
                Database = TestDatabase,
                Environment = "Testing"
            };
            File.WriteAllText(marker, JsonSerializer.Serialize(evidence));
        });
    }

    internal static string GetUploadsRoot(string contentRoot)
    {
        string root = Path.GetFullPath(Path.Combine(
            contentRoot, "..", LocalDirectory, "PrivateUploads"));
        // Junction ya symlink test files ko original uploads tak na le jaye.
        for (DirectoryInfo? directory = new(root); directory != null; directory = directory.Parent)
        {
            if (directory.Exists && directory.Attributes.HasFlag(FileAttributes.ReparsePoint))
                throw new InvalidOperationException("Test storage must be a physical directory.");
        }
        foreach (string name in new[] { "DriverDocuments", "ProfilePhotos" })
        {
            var folder = new DirectoryInfo(Path.Combine(root, name));
            if (folder.Exists && folder.Attributes.HasFlag(FileAttributes.ReparsePoint))
                throw new InvalidOperationException("Test storage must be a physical directory.");
        }
        return root;
    }
}
