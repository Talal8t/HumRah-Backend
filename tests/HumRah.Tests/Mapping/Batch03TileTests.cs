using HumRah.Mapping;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace HumRah.Tests.Mapping;

public class Batch03TileTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TileMediaTypeAndEncodingMatchBytes(bool gzip)
    {
        byte[] data = gzip ? [0x1f, 0x8b, 0x08] : [0x1a, 0x01, 0x00];
        var controller = new TilesController(new TileBytes(data))
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        var result = Assert.IsType<FileContentResult>(controller.GetTile(0, 0, 0));
        Assert.Equal("application/vnd.mapbox-vector-tile", result.ContentType);
        Assert.Equal(data, result.FileContents);
        Assert.Equal(gzip, controller.Response.Headers.ContentEncoding == "gzip");
    }

    [Fact]
    public async Task XyzUsesTmsRowAndSupportsConcurrentReadOnlyLookups()
    {
        // SQLite fixture mein XYZ row aur TMS row ke bytes alag hain.
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".mbtiles");
        try
        {
            using (var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString()))
            {
                db.Open();
                using var command = db.CreateCommand();
                command.CommandText = """
                    CREATE TABLE tiles (zoom_level INTEGER, tile_column INTEGER, tile_row INTEGER, tile_data BLOB);
                    INSERT INTO tiles VALUES (2, 1, 0, X'01'), (2, 1, 3, X'1F8B');
                    """;
                command.ExecuteNonQuery();
            }

            var config = new ConfigurationBuilder().AddInMemoryCollection(
                new Dictionary<string, string?> { ["MapTiles:DatabasePath"] = path }).Build();
            var service = new MapTileService(config);
            var tiles = await Task.WhenAll(Enumerable.Range(0, 8)
                .Select(_ => Task.Run(() => service.GetTile(2, 1, 0))));
            Assert.All(tiles, tile => Assert.Equal(new byte[] { 0x1f, 0x8b }, tile));
            Assert.Null(service.GetTile(2, 0, 0));
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            File.Delete(path);
        }
    }

    private sealed class TileBytes(byte[] data) : IMapTileService
    {
        public int MinZoom => 0;
        public int MaxZoom => 14;
        public bool IsValidTile(int zoom, int x, int y) => true;
        public byte[]? GetTile(int zoom, int x, int y) => data;
    }
}
