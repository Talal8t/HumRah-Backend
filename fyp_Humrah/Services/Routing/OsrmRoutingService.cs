using System.Globalization;
using System.Text.Json;

namespace HumRah.Routing
{
    public class OsrmRoutingService : IRoutingService
    {
        private readonly HttpClient _httpClient;

        // Maximum five intermediate stops
        private const int MaxStopovers = 5;

        public OsrmRoutingService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<RouteResponseDto> GetRoutesAsync(
            RouteRequestDto request,
            CancellationToken cancellationToken = default)
        {
            // Pickup aur destination validate karna
            CoordinateDto pickup = ValidateCoordinate(
                request.Pickup
            );

            CoordinateDto destination = ValidateCoordinate(
                request.Destination
            );

            // Agar stopovers null hain toh empty list use karna
            var stopovers = request.Stopovers
                ?? new List<CoordinateDto?>();

            // Public stop limit barqarar hai. Matching ke anchors ke liye alag limit hai.
            int waypointLimit = request.IsMatchingRoute
                ? RouteRequestDto.MaximumMatchingWaypoints
                : MaxStopovers;

            if (stopovers.Count > waypointLimit)
            {
                throw new RoutingException(
                    "InvalidInput",
                    request.IsMatchingRoute
                        ? "Too many matching waypoints."
                        : "Maximum five stopovers are allowed."
                );
            }

            // Locations ko correct order mein rakhna
            List<CoordinateDto> points =
                new List<CoordinateDto>();

            points.Add(pickup);

            foreach (var stop in stopovers)
            {
                points.Add(ValidateCoordinate(stop));
            }

            points.Add(destination);

            // OSRM ke liye coordinate strings banana
            List<string> coordinates = new List<string>();

            List<string> radiuses = new List<string>();

            foreach (var point in points)
            {
                // OSRM longitude pehle leta hai
                string longitude = point.Longitude.ToString(
                    "F6",
                    CultureInfo.InvariantCulture
                );

                string latitude = point.Latitude.ToString(
                    "F6",
                    CultureInfo.InvariantCulture
                );

                coordinates.Add(
                    longitude + "," + latitude
                );

                // Road maximum 1000 meters ke andar honi chahiye
                radiuses.Add("1000");
            }

            string coordinateString = string.Join(
                ";",
                coordinates
            );

            string radiusString = string.Join(
                ";",
                radiuses
            );

            // Initial implementation mein alternatives
            // sirf direct pickup aur destination ke liye
            bool useAlternatives =
                request.IncludeAlternatives &&
                stopovers.Count == 0;

            string alternatives = useAlternatives
                ? "true"
                : "false";

            // Navigation request ho toh OSRM se maneuver steps bhi lena
            string stepsValue = request.IncludeSteps ? "true" : "false";

            // OSRM Route API ka URL banana
            string url =
                "route/v1/driving/" +
                coordinateString +
                "?overview=full" +
                "&geometries=geojson" +
                "&steps=" + stepsValue +
                "&alternatives=" + alternatives +
                "&radiuses=" + radiusString;

            // Local OSRM server ko HTTP request bhejna
            using var response = await _httpClient.GetAsync(
                url,
                cancellationToken
            );

            string json = await response.Content
                .ReadAsStringAsync(cancellationToken);

            try
            {
                // OSRM ka JSON response read karna
                using JsonDocument document =
                    JsonDocument.Parse(json);

                JsonElement root = document.RootElement;

                string? code = root
                    .GetProperty("code")
                    .GetString();

                // Agar road ya route available nahi hai
                if (code == "NoRoute" || code == "NoSegment")
                {
                    throw new RoutingException(
                        "NoRoute",
                        "No suitable driving route was found."
                    );
                }

                // OSRM ka koi doosra error
                if (!response.IsSuccessStatusCode ||
                    code != "Ok")
                {
                    throw new RoutingException(
                        "InvalidResponse",
                        "Routing engine returned an error."
                    );
                }

                // Apna response object banana
                RouteResponseDto result =
                    new RouteResponseDto();

                result.StraightLineDistanceMeters =
                    DistanceCalculator.CalculateMeters(
                        pickup,
                        destination
                    );

                result.AlternativesRequested =
                    useAlternatives;

                int routeIndex = 0;

                // OSRM se milne wale tamam routes read karna
                foreach (var route in root
                    .GetProperty("routes").EnumerateArray())
                {
                    RouteOptionDto option =
                        new RouteOptionDto();

                    option.RouteIndex = routeIndex;

                    option.DistanceMeters = ReadNumber(
                        route,
                        "distance"
                    );

                    option.DurationSeconds = ReadNumber(
                        route,
                        "duration"
                    );

                    // GeoJSON geometry read karna
                    JsonElement geometry =
                        route.GetProperty("geometry");

                    if (geometry.GetProperty("type")
                        .GetString() != "LineString")
                    {
                        throw new RoutingException(
                            "InvalidResponse",
                            "Invalid route geometry."
                        );
                    }

                    // Route ke tamam coordinates read karna
                    foreach (var coordinate in geometry
                        .GetProperty("coordinates")
                        .EnumerateArray())
                    {
                        CoordinateDto point =
                            ReadCoordinate(coordinate);

                        option.Geometry.Coordinates.Add(
                            new double[]
                            {
                                point.Longitude,
                                point.Latitude
                            }
                        );
                    }

                    if (option.Geometry.Coordinates.Count < 2)
                    {
                        throw new RoutingException(
                            "InvalidResponse",
                            "Route geometry is incomplete."
                        );
                    }

                    // Har stop ke darmiyan leg read karna
                    foreach (var leg in route
                        .GetProperty("legs").EnumerateArray())
                    {
                        RouteLegDto routeLeg =
                            new RouteLegDto();

                        routeLeg.DistanceMeters =
                            ReadNumber(leg, "distance");

                        routeLeg.DurationSeconds =
                            ReadNumber(leg, "duration");

                        // Raw OSRM leg se detailed instructions read karna
                        routeLeg.Steps = request.IncludeSteps &&
                            leg.TryGetProperty("steps", out var stepArray)
                            ? OsrmStepReader.Read(stepArray)
                            : new List<RouteStepDto>();

                        option.Legs.Add(routeLeg);
                    }

                    if (option.Legs.Count != points.Count - 1)
                    {
                        throw new RoutingException(
                            "InvalidResponse",
                            "Route legs are incomplete."
                        );
                    }

                    result.Routes.Add(option);

                    routeIndex++;
                }

                // Road par snapped locations read karna
                foreach (var waypoint in root
                    .GetProperty("waypoints").EnumerateArray())
                {
                    CoordinateDto point = ReadCoordinate(
                        waypoint.GetProperty("location")
                    );

                    RouteWaypointDto snappedPoint =
                        new RouteWaypointDto();

                    snappedPoint.Latitude = point.Latitude;

                    snappedPoint.Longitude = point.Longitude;

                    snappedPoint.SnapDistanceMeters =
                        ReadNumber(waypoint, "distance");

                    result.Waypoints.Add(snappedPoint);
                }

                if (result.Routes.Count == 0 ||
                    result.Waypoints.Count != points.Count)
                {
                    throw new RoutingException(
                        "InvalidResponse",
                        "Routing response is incomplete."
                    );
                }

                return result;
            }
            catch (Exception ex) when (
                ex is JsonException ||
                ex is InvalidOperationException ||
                ex is KeyNotFoundException ||
                ex is FormatException)
            {
                // Agar OSRM ka JSON response invalid ho
                throw new RoutingException(
                    "InvalidResponse",
                    "Routing engine returned invalid data."
                );
            }
        }

        // Input coordinate validate karna
        private static CoordinateDto ValidateCoordinate(
            CoordinateDto? point)
        {
            if (point == null ||
                !DistanceCalculator.IsValidCoordinate(point))
            {
                throw new RoutingException(
                    "InvalidInput",
                    "Pickup, destination or stopover coordinates are invalid."
                );
            }

            return point;
        }

        // OSRM se coordinate array read karna
        private static CoordinateDto ReadCoordinate(
            JsonElement coordinate)
        {
            if (coordinate.GetArrayLength() < 2)
            {
                throw new RoutingException(
                    "InvalidResponse",
                    "Invalid coordinate array."
                );
            }

            CoordinateDto point = new CoordinateDto();

            point.Longitude = coordinate[0].GetDouble();

            point.Latitude = coordinate[1].GetDouble();

            if (!DistanceCalculator.IsValidCoordinate(point))
            {
                throw new RoutingException(
                    "InvalidResponse",
                    "Routing engine returned invalid coordinates."
                );
            }

            return point;
        }

        // Distance aur duration safely read karna
        private static double ReadNumber(
            JsonElement element,
            string propertyName)
        {
            double value = element
                .GetProperty(propertyName)
                .GetDouble();

            if (!double.IsFinite(value) || value < 0)
            {
                throw new RoutingException(
                    "InvalidResponse",
                    "Invalid route measurement."
                );
            }

            return value;
        }
    }
}
