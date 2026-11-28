using System.Text.Json;

namespace HumRah.Routing
{
    public static class OsrmStepReader
    {
        public static List<RouteStepDto> Read(JsonElement steps)
        {
            List<RouteStepDto> result = new();
            if (steps.ValueKind != JsonValueKind.Array ||
                steps.GetArrayLength() > 10000)
                return result;

            try
            {
                foreach (var item in steps.EnumerateArray())
                {
                    // Har step ka maneuver aur geometry read karna
                    var maneuver = item.GetProperty("maneuver");
                    var geometry = item.GetProperty("geometry");
                    if (geometry.GetProperty("type").GetString() != "LineString")
                        return new();

                    var points = new List<double[]>();
                    foreach (var point in geometry.GetProperty("coordinates")
                        .EnumerateArray())
                    {
                        if (points.Count >= 100000) return new();
                        points.Add(ReadPoint(point));
                    }
                    if (points.Count == 0) return new();

                    double distance = item.GetProperty("distance").GetDouble();
                    double duration = item.GetProperty("duration").GetDouble();
                    if (!double.IsFinite(distance) || distance < 0 ||
                        !double.IsFinite(duration) || duration < 0)
                        return new();

                    string type = Text(maneuver, "type");
                    if (string.IsNullOrWhiteSpace(type)) return new();

                    int? exit = null;
                    if (maneuver.TryGetProperty("exit", out var exitValue) &&
                        exitValue.ValueKind == JsonValueKind.Number &&
                        exitValue.TryGetInt32(out int number) && number > 0)
                        exit = number;

                    result.Add(new RouteStepDto
                    {
                        DistanceMeters = distance,
                        DurationSeconds = duration,
                        Name = Text(item, "name"),
                        RoadRef = Text(item, "ref"),
                        ManeuverType = type,
                        Modifier = Text(maneuver, "modifier"),
                        Exit = exit,
                        ManeuverLocation = ReadPoint(maneuver
                            .GetProperty("location")).ToList(),
                        Geometry = new RouteGeometryDto
                        {
                            Type = "LineString",
                            Coordinates = points
                        }
                    });
                }
                return result;
            }
            catch (JsonException) { return new(); }
            catch (InvalidOperationException) { return new(); }
            catch (KeyNotFoundException) { return new(); }
            catch (FormatException) { return new(); }
            catch (ArgumentException) { return new(); }
        }

        private static string Text(JsonElement item, string name)
        {
            return item.TryGetProperty(name, out var value) &&
                value.ValueKind == JsonValueKind.String
                ? value.GetString() ?? "" : "";
        }

        private static double[] ReadPoint(JsonElement point)
        {
            if (point.ValueKind != JsonValueKind.Array ||
                point.GetArrayLength() != 2)
                throw new ArgumentException("Invalid OSRM coordinate.");

            double lon = point[0].GetDouble();
            double lat = point[1].GetDouble();
            if (!double.IsFinite(lon) || !double.IsFinite(lat) ||
                lon < -180 || lon > 180 || lat < -90 || lat > 90)
                throw new ArgumentException("Invalid OSRM coordinate.");
            return new[] { lon, lat };
        }
    }
}
