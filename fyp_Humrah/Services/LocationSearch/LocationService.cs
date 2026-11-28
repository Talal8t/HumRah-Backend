using Microsoft.Data.Sqlite;
using System.Text.RegularExpressions;
using HumRah.Routing;

namespace HumRah.Locations
{
    public class LocationService : ILocationService
    {
        private readonly string _connectionString;

        // Maximum reverse search radius
        private const double SearchRadiusMeters = 5000;

        public LocationService(IConfiguration configuration)
        {
            // Appsettings se database ka path lena
            string path =
                configuration["LocationSearch:DatabasePath"]
                ?? throw new InvalidOperationException(
                    "Location database path is missing."
                );

            var builder = new SqliteConnectionStringBuilder
            {
                DataSource = path,

                // Database mein sirf reading allowed hai
                Mode = SqliteOpenMode.ReadOnly
            };

            _connectionString = builder.ToString();
        }


        // Forward geocoding
        public List<LocationDto> Search(string query)
        {
            List<LocationDto> locations =
                new List<LocationDto>();

            if (string.IsNullOrWhiteSpace(query))
            {
                return locations;
            }

            // Search query se safe words nikalna
            var words = Regex.Matches(
                query,
                @"[\p{L}\p{M}\p{N}]+"
            );

            List<string> searchWords =
                new List<string>();

            foreach (Match word in words)
            {
                // Har word ka prefix search banana
                searchWords.Add(
                    "\"" + word.Value + "\"*"
                );
            }

            if (searchWords.Count == 0)
            {
                return locations;
            }

            // Tamam words ko match karna
            string searchQuery = string.Join(
                " AND ",
                searchWords
            );

            using var connection =
                new SqliteConnection(_connectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT
                    l.Id,
                    l.Name,
                    l.Category,
                    l.Latitude,
                    l.Longitude

                FROM LocationSearch

                INNER JOIN Locations l
                ON l.Id = LocationSearch.rowid

                WHERE LocationSearch MATCH @query

                ORDER BY bm25(LocationSearch)

                LIMIT 20;
            ";

            command.Parameters.AddWithValue(
                "@query",
                searchQuery
            );

            using var reader = command.ExecuteReader();

            // Search results read karna
            while (reader.Read())
            {
                LocationDto location = ReadLocation(reader);

                locations.Add(location);
            }

            return locations;
        }


        // Reverse geocoding
        public LocationDto? ReverseGeocode(
            CoordinateDto point)
        {
            if (!DistanceCalculator.IsValidCoordinate(point))
            {
                throw new ArgumentException(
                    "Invalid coordinates."
                );
            }

            // Pakistan dataset ke bahar search nahi karna
            if (point.Latitude < 23 ||
                point.Latitude > 38 ||
                point.Longitude < 60 ||
                point.Longitude > 78)
            {
                return null;
            }

            // Latitude aur longitude ka difference
            // approximately 5 KM ke liye calculate karna
            double latitudeDifference =
                SearchRadiusMeters / 111000.0;

            double latitudeRadians =
                point.Latitude * Math.PI / 180;

            double longitudeDifference =
                SearchRadiusMeters /
                (111000.0 * Math.Cos(latitudeRadians));

            using var connection =
                new SqliteConnection(_connectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            // Pehle nearby rectangular area mein search karna
            command.CommandText = @"
                SELECT
                    Id,
                    Name,
                    Category,
                    Latitude,
                    Longitude

                FROM Locations

                WHERE Latitude BETWEEN
                    @minLat AND @maxLat

                AND Longitude BETWEEN
                    @minLon AND @maxLon;
            ";

            command.Parameters.AddWithValue(
                "@minLat",
                point.Latitude - latitudeDifference
            );

            command.Parameters.AddWithValue(
                "@maxLat",
                point.Latitude + latitudeDifference
            );

            command.Parameters.AddWithValue(
                "@minLon",
                point.Longitude - longitudeDifference
            );

            command.Parameters.AddWithValue(
                "@maxLon",
                point.Longitude + longitudeDifference
            );

            using var reader = command.ExecuteReader();

            LocationDto? nearestLocation = null;

            double minimumDistance = SearchRadiusMeters;

            while (reader.Read())
            {
                LocationDto location = ReadLocation(reader);

                CoordinateDto locationPoint =
                    new CoordinateDto
                    {
                        Latitude = location.Latitude,
                        Longitude = location.Longitude
                    };

                // Haversine se geographical distance lena
                double distance =
                    DistanceCalculator.CalculateMeters(
                        point,
                        locationPoint
                    );

                // Sab se nazdeeki location select karna
                if (distance <= minimumDistance)
                {
                    minimumDistance = distance;

                    location.DistanceMeters = distance;

                    nearestLocation = location;
                }
            }

            return nearestLocation;
        }


        // Database row ko DTO mein convert karna
        private static LocationDto ReadLocation(
            SqliteDataReader reader)
        {
            return new LocationDto
            {
                Id = reader.GetInt64(0),

                Name = reader.GetString(1),

                Category = reader.GetString(2),

                Latitude = reader.GetDouble(3),

                Longitude = reader.GetDouble(4)
            };
        }
    }
}