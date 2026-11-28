using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using HumRah.Routing;

namespace HumRah.Locations
{
    [ApiController]
    [Route("api/locations")]
    [Authorize]
    public class LocationsController : ControllerBase
    {
        private readonly ILocationService _locationService;

        private readonly ILogger<LocationsController> _logger;

        public LocationsController(
            ILocationService locationService,
            ILogger<LocationsController> logger)
        {
            _locationService = locationService;

            _logger = logger;
        }


        // GET api/locations/search?query=Rawalpindi
        [HttpGet("search")]
        public IActionResult Search(
            [FromQuery] string? query)
        {
            // Search input validate karna
            if (string.IsNullOrWhiteSpace(query) ||
                query.Trim().Length < 2 ||
                query.Length > 100)
            {
                return BadRequest(new
                {
                    message =
                        "Search query must contain 2 to 100 characters."
                });
            }

            try
            {
                var locations =
                    _locationService.Search(query.Trim());

                return Ok(locations);
            }
            catch (SqliteException ex)
            {
                // Database error ko log karna
                _logger.LogError(
                    ex,
                    "Location search failed."
                );

                return StatusCode(503, new
                {
                    message =
                        "Location search is unavailable."
                });
            }
        }


        // GET api/locations/reverse
        [HttpGet("reverse")]
        public IActionResult ReverseGeocode(
            [FromQuery] double? latitude,
            [FromQuery] double? longitude)
        {
            // Missing coordinates check karna
            if (!latitude.HasValue ||
                !longitude.HasValue)
            {
                return BadRequest(new
                {
                    message =
                        "Latitude and longitude are required."
                });
            }

            CoordinateDto point = new CoordinateDto
            {
                Latitude = latitude.Value,

                Longitude = longitude.Value
            };

            if (!DistanceCalculator.IsValidCoordinate(point))
            {
                return BadRequest(new
                {
                    message = "Invalid coordinates."
                });
            }

            try
            {
                var location =
                    _locationService.ReverseGeocode(point);

                if (location == null)
                {
                    return NotFound(new
                    {
                        message =
                            "No nearby named location found."
                    });
                }

                return Ok(location);
            }
            catch (SqliteException ex)
            {
                _logger.LogError(
                    ex,
                    "Reverse geocoding failed."
                );

                return StatusCode(503, new
                {
                    message =
                        "Reverse geocoding is unavailable."
                });
            }
        }
    }
}