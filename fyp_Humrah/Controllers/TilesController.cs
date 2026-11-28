using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HumRah.Mapping
{
    [ApiController]
    [Route("api/tiles")]
    [AllowAnonymous]
    public class TilesController : ControllerBase
    {
        private readonly IMapTileService _mapTileService;

        // Interface ke zariye map tile service receive karna
        public TilesController(IMapTileService mapTileService)
        {
            _mapTileService = mapTileService;
        }

        [HttpGet("{zoom:int}/{x:int}/{y:int}.pbf")]
        public IActionResult GetTile(int zoom, int x, int y)
        {
            // Coordinates ko verify karna
            if (!_mapTileService.IsValidTile(zoom, x, y))
            {
                return BadRequest(new
                {
                    message = "Invalid tile coordinates."
                });
            }

            // Database se map tile lena
            byte[]? tileData =
                _mapTileService.GetTile(zoom, x, y);

            // Agar tile available nahi hai
            if (tileData == null)
            {
                return NotFound();
            }

            // Gzip header sirf compressed tile ke liye bhejna.
            if (tileData.Length >= 2 && tileData[0] == 0x1f && tileData[1] == 0x8b)
                Response.Headers["Content-Encoding"] = "gzip";

            // Binary vector tile Flutter ko return karna
            return File(
                tileData,
                "application/vnd.mapbox-vector-tile"
            );
        }
    }
}