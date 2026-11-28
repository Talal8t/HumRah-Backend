using HumRah.Routing;

namespace fyp_Humrah.BusinessLogic.Matching
{
    public class RoutePath
    {
        // Route ke tamam geographical points
        public List<CoordinateDto> Points { get; }
            = new List<CoordinateDto>();

        // Har point ka origin se total fasla
        public List<double> CumulativeMeters { get; }
            = new List<double>();

        public double LengthMeters =>
            CumulativeMeters[^1];


        // Route object private constructor se banana
        private RoutePath()
        {
        }


        // ==========================================
        // 1. CREATE ROUTE PATH
        // ==========================================

        public static RoutePath? Create(
            List<double[]> coordinates)
        {
            if (coordinates == null ||
                coordinates.Count < 2 ||
                coordinates.Count > 100000)
            {
                return null;
            }

            RoutePath path = new RoutePath();

            double totalDistance = 0;

            foreach (var item in coordinates)
            {
                if (item == null || item.Length != 2)
                {
                    return null;
                }

                CoordinateDto point = new CoordinateDto
                {
                    Longitude = item[0],
                    Latitude = item[1]
                };

                if (!DistanceCalculator
                    .IsValidCoordinate(point))
                {
                    return null;
                }

                if (path.Points.Count > 0)
                {
                    totalDistance +=
                        DistanceCalculator.CalculateMeters(
                            path.Points[^1],
                            point
                        );
                }

                path.Points.Add(point);

                path.CumulativeMeters.Add(totalDistance);
            }

            if (totalDistance <= 0)
            {
                return null;
            }

            return path;
        }


        // ==========================================
        // 2. FIND POINT AT DISTANCE ALONG ROUTE
        // ==========================================

        public CoordinateDto PointAt(double meters)
        {
            meters = Math.Clamp(
                meters,
                0,
                LengthMeters
            );

            if (meters == 0)
            {
                return Points[0];
            }

            if (meters == LengthMeters)
            {
                return Points[^1];
            }

            // Binary search se required segment find karna
            int index = CumulativeMeters.BinarySearch(
                meters
            );

            if (index >= 0)
            {
                return Points[index];
            }

            int endIndex = ~index;

            int startIndex = endIndex - 1;

            double startDistance =
                CumulativeMeters[startIndex];

            double endDistance =
                CumulativeMeters[endIndex];

            double segmentLength =
                endDistance - startDistance;

            double fraction =
                (meters - startDistance) /
                segmentLength;

            // Segment ke darmiyan coordinate calculate karna
            return new CoordinateDto
            {
                Latitude =
                    Points[startIndex].Latitude +
                    fraction *
                    (
                        Points[endIndex].Latitude -
                        Points[startIndex].Latitude
                    ),

                Longitude =
                    Points[startIndex].Longitude +
                    fraction *
                    (
                        Points[endIndex].Longitude -
                        Points[startIndex].Longitude
                    )
            };
        }


        // ==========================================
        // 3. EXTRACT SHARED PORTION OF ROUTE
        // ==========================================

        public RoutePath? Slice(
            double startMeters,
            double endMeters)
        {
            if (startMeters < 0 ||
                endMeters > LengthMeters ||
                endMeters <= startMeters)
            {
                return null;
            }

            List<double[]> coordinates =
                new List<double[]>();

            // Shared portion ka starting point
            var start = PointAt(startMeters);

            coordinates.Add(new double[]
            {
                start.Longitude,
                start.Latitude
            });

            // Pickup aur dropoff ke darmiyan route points
            for (int i = 0; i < Points.Count; i++)
            {
                double distance = CumulativeMeters[i];

                if (distance > startMeters &&
                    distance < endMeters)
                {
                    coordinates.Add(new double[]
                    {
                        Points[i].Longitude,
                        Points[i].Latitude
                    });
                }
            }

            // Shared portion ka ending point
            var end = PointAt(endMeters);

            coordinates.Add(new double[]
            {
                end.Longitude,
                end.Latitude
            });

            return Create(coordinates);
        }


        // ==========================================
        // 4. CHECK WHETHER POINT IS NEAR ROUTE
        // ==========================================

        public bool IsPointNear(
            CoordinateDto point,
            double corridorMeters)
        {
            // Pehle approximate bounding box banana
            double latitudeMargin =
                corridorMeters / 110000.0;

            double longitudeMargin =
                latitudeMargin /
                Math.Max(
                    0.01,
                    Math.Cos(
                        point.Latitude * Math.PI / 180
                    )
                );

            for (int i = 0;
                i < Points.Count - 1;
                i++)
            {
                var start = Points[i];

                var end = Points[i + 1];

                // Door ke segments ko jaldi skip karna
                if (point.Latitude <
                    Math.Min(start.Latitude, end.Latitude)
                    - latitudeMargin ||
                    point.Latitude >
                    Math.Max(start.Latitude, end.Latitude)
                    + latitudeMargin ||
                    point.Longitude <
                    Math.Min(start.Longitude, end.Longitude)
                    - longitudeMargin ||
                    point.Longitude >
                    Math.Max(start.Longitude, end.Longitude)
                    + longitudeMargin)
                {
                    continue;
                }

                double segmentLength =
                    CumulativeMeters[i + 1] -
                    CumulativeMeters[i];

                if (segmentLength <= 0)
                {
                    continue;
                }

                var projection =
                    PointToRouteCalculator.ProjectOnSegment(
                        point,
                        start,
                        end,
                        i,
                        CumulativeMeters[i],
                        segmentLength
                    );

                if (projection.DistanceFromRouteMeters
                    <= corridorMeters)
                {
                    return true;
                }
            }

            return false;
        }


        // ==========================================
        // 5. CALCULATE ROUTE COVERAGE PERCENTAGE
        // ==========================================

        public double CoveragePercent(
            RoutePath other,
            double corridorMeters)
        {
            // Route ko equal distance samples mein divide karna
            int sampleCount = (int)Math.Clamp(
                Math.Ceiling(LengthMeters / 100),
                10,
                300
            );

            int matchedSamples = 0;

            double sampleLength =
                LengthMeters / sampleCount;

            for (int i = 0; i < sampleCount; i++)
            {
                // Har interval ka middle point lena
                double distance =
                    (i + 0.5) * sampleLength;

                var point = PointAt(distance);

                if (other.IsPointNear(
                    point,
                    corridorMeters))
                {
                    matchedSamples++;
                }
            }

            return
                matchedSamples * 100.0 /
                sampleCount;
        }
    }
}