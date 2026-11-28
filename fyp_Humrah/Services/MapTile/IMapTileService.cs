namespace HumRah.Mapping
{
    public interface IMapTileService
    {
        // Minimum aur maximum supported zoom
        int MinZoom { get; }

        int MaxZoom { get; }

        // Tile coordinates ko validate karna
        bool IsValidTile(int zoom, int x, int y);

        // Database se tile ka binary data lena
        byte[]? GetTile(int zoom, int x, int y);
    }
}