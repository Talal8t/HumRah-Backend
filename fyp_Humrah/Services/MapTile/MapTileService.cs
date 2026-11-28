using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace HumRah.Mapping
{
    public class MapTileService:IMapTileService
    {
        private readonly string _connectionString;

        public int MinZoom { get; }
        public int MaxZoom { get; }

        public MapTileService(IConfiguration configuration)
        {
            // Appsettings se database ka path lena
            string databasePath =
                configuration["MapTiles:DatabasePath"]
                ?? throw new InvalidOperationException(
                    "Map database path is missing.");

            // Appsettings se zoom limits lena
            MinZoom = configuration.GetValue<int>("MapTiles:MinZoom", 0);
            MaxZoom = configuration.GetValue<int>("MapTiles:MaxZoom", 14);

            // Configuration ki zoom limits verify karna
            if (MinZoom < 0 || MaxZoom > 16 || MinZoom > MaxZoom)
            {
                throw new InvalidOperationException(
                    "Invalid map zoom configuration.");
            }

            // Database ko sirf read karne ki permission dena
            var builder = new SqliteConnectionStringBuilder
            {
                DataSource = databasePath,
                Mode = SqliteOpenMode.ReadOnly
            };

            _connectionString = builder.ToString();
        }
        public bool IsValidTile(int zoom, int x, int y)
        {
            // Pehle zoom level verify karna
            if (zoom < MinZoom || zoom > MaxZoom)
            {
                return false;
            }

            // Is zoom level par total rows aur columns
            int tileCount = (int)Math.Pow(2, zoom);

            // X aur Y valid range mein hone chahiye
            return x >= 0 && x < tileCount
                && y >= 0 && y < tileCount;
        }
        public byte[]? GetTile(int zoom, int x, int y)
        {
            // Invalid coordinates ko database tak na bhejna
            if (!IsValidTile(zoom, x, y))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(zoom), "Invalid tile coordinates.");
            }

            // XYZ row ko TMS row mein convert karna
            int tmsY = (int)Math.Pow(2, zoom) - 1 - y;

            // SQLite database ka connection banana
            using var connection =
                new SqliteConnection(_connectionString);

            // Database connection open karna
            connection.Open();

            // SQL command banana
            using var command = connection.CreateCommand();

            // Required tile ko database mein search karna
            command.CommandText = @"
        SELECT tile_data
        FROM tiles
        WHERE zoom_level = @zoom
          AND tile_column = @x
          AND tile_row = @y;
    ";

            // Query mein parameter values dena
            command.Parameters.AddWithValue("@zoom", zoom);
            command.Parameters.AddWithValue("@x", x);
            command.Parameters.AddWithValue("@y", tmsY);

            // Query execute karke binary data lena
            object? result = command.ExecuteScalar();

            // Tile available hai toh byte array return karna
            return result as byte[];
        }
    }
}