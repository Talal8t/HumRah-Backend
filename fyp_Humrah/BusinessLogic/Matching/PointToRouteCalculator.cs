using HumRah.Routing;

using fyp_Humrah.DTOs.Matching;

namespace fyp_Humrah.BusinessLogic.Matching
{
    public static class PointToRouteCalculator
    {
        private const double EarthRadius = 6371000;

        // Degrees ko radians mein convert karna
        private static double ToRadians(double degrees)
        {
            return degrees * Math.PI / 180;
        }


        // ==========================================
        // 1. FIND ORDERED PICKUP AND DROPOFF
        // ==========================================

        public static OrderedRouteMatchDto?
            FindOrderedMatch(
                CoordinateDto pickup,
                CoordinateDto dropOff,
                List<double[]> route,
                double maximumDistanceMeters)
        {
            // Basic input validate karna
            if (!DistanceCalculator.IsValidCoordinate(pickup) ||
                !DistanceCalculator.IsValidCoordinate(dropOff) ||
                route == null ||
                route.Count < 2 ||
                !double.IsFinite(maximumDistanceMeters) ||
                maximumDistanceMeters < 0)
            {
                return null;
            }

            // Zero mein sirf floating-point calculation ki bohat chhoti rounding allow hai.
            double projectionLimit = maximumDistanceMeters == 0 ? 0.000001 : maximumDistanceMeters;
            List<CoordinateDto> coordinates =
                new List<CoordinateDto>();

            // OSRM GeoJSON mein longitude pehle hoti hai
            foreach (var point in route)
            {
                if (point == null || point.Length != 2)
                {
                    return null;
                }

                CoordinateDto coordinate =
                    new CoordinateDto
                    {
                        Longitude = point[0],
                        Latitude = point[1]
                    };

                if (!DistanceCalculator
                    .IsValidCoordinate(coordinate))
                {
                    return null;
                }

                coordinates.Add(coordinate);
            }

            List<RouteProjectionDto> pickupCandidates =
                new List<RouteProjectionDto>();

            List<RouteProjectionDto> dropOffCandidates =
                new List<RouteProjectionDto>();

            double cumulativeDistance = 0;

            // Route ke har segment par projection karna
            for (int i = 0;
                i < coordinates.Count - 1;
                i++)
            {
                CoordinateDto start = coordinates[i];

                CoordinateDto end = coordinates[i + 1];

                double segmentLength =
                    DistanceCalculator.CalculateMeters(
                        start,
                        end
                    );

                // Duplicate coordinates skip karna
                if (segmentLength <= 0.01)
                {
                    continue;
                }

                var pickupProjection =
                    ProjectOnSegment(
                        pickup,
                        start,
                        end,
                        i,
                        cumulativeDistance,
                        segmentLength
                    );

                var dropOffProjection =
                    ProjectOnSegment(
                        dropOff,
                        start,
                        end,
                        i,
                        cumulativeDistance,
                        segmentLength
                    );

                // Sirf route corridor ke andar points rakhna
                if (pickupProjection.DistanceFromRouteMeters
                    <= projectionLimit)
                {
                    pickupCandidates.Add(
                        pickupProjection
                    );
                }

                if (dropOffProjection.DistanceFromRouteMeters
                    <= projectionLimit)
                {
                    dropOffCandidates.Add(
                        dropOffProjection
                    );
                }

                cumulativeDistance += segmentLength;
            }

            if (pickupCandidates.Count == 0 ||
                dropOffCandidates.Count == 0)
            {
                return null;
            }

            // Pickup aur dropoff route order mein sort karna
            pickupCandidates = pickupCandidates
                .OrderBy(p => p.DistanceAlongRouteMeters)
                .ToList();

            dropOffCandidates = dropOffCandidates
                .OrderBy(p => p.DistanceAlongRouteMeters)
                .ToList();

            RouteProjectionDto? bestPickup = null;

            RouteProjectionDto? bestDropOff = null;

            RouteProjectionDto? nearestEarlierPickup = null;

            double bestDistance = double.MaxValue;

            int pickupIndex = 0;

            // Har dropoff se pehle possible pickup find karna
            foreach (var drop in dropOffCandidates)
            {
                while (pickupIndex < pickupCandidates.Count &&
                    pickupCandidates[pickupIndex]
                        .DistanceAlongRouteMeters + 10
                        <= drop.DistanceAlongRouteMeters)
                {
                    var candidate =
                        pickupCandidates[pickupIndex];

                    if (nearestEarlierPickup == null ||
                        candidate.DistanceFromRouteMeters <
                        nearestEarlierPickup
                            .DistanceFromRouteMeters)
                    {
                        nearestEarlierPickup = candidate;
                    }

                    pickupIndex++;
                }

                if (nearestEarlierPickup == null)
                {
                    continue;
                }

                // Pickup aur dropoff dono ka combined fasla
                double combinedDistance =
                    nearestEarlierPickup
                        .DistanceFromRouteMeters +
                    drop.DistanceFromRouteMeters;

                if (combinedDistance < bestDistance)
                {
                    bestDistance = combinedDistance;

                    bestPickup = nearestEarlierPickup;

                    bestDropOff = drop;
                }
            }

            // Correct direction mein koi match nahi mila
            if (bestPickup == null ||
                bestDropOff == null)
            {
                return null;
            }

            return new OrderedRouteMatchDto
            {
                Pickup = bestPickup,

                DropOff = bestDropOff,

                GeometryLengthMeters =
                    cumulativeDistance,

                SharedGeometryDistanceMeters =
                    bestDropOff.DistanceAlongRouteMeters -
                    bestPickup.DistanceAlongRouteMeters
            };
        }


        // ==========================================
        // 2. PROJECT POINT ON ROUTE SEGMENT
        // ==========================================

        public static RouteProjectionDto
            ProjectOnSegment(
                CoordinateDto point,
                CoordinateDto start,
                CoordinateDto end,
                int segmentIndex,
                double cumulativeDistance,
                double segmentLength)
        {
            // Local latitude ke mutabiq longitude scale
            double referenceLatitude =
                ToRadians(point.Latitude);

            double longitudeScale =
                Math.Cos(referenceLatitude);

            // Route segment ko local metres mein convert karna
            double ax =
                EarthRadius *
                ToRadians(start.Longitude - point.Longitude) *
                longitudeScale;

            double ay =
                EarthRadius *
                ToRadians(start.Latitude - point.Latitude);

            double bx =
                EarthRadius *
                ToRadians(end.Longitude - point.Longitude) *
                longitudeScale;

            double by =
                EarthRadius *
                ToRadians(end.Latitude - point.Latitude);

            // Segment ki direction
            double dx = bx - ax;

            double dy = by - ay;

            // Segment ki squared length
            double lengthSquared =
                dx * dx + dy * dy;

            double t = 0;

            // Rider point local system mein 0,0 hai
            if (lengthSquared > 0)
            {
                t =
                    (-ax * dx - ay * dy) /
                    lengthSquared;
            }

            // Projection segment se bahar nahi jani chahiye
            t = Math.Clamp(t, 0, 1);

            // Projected geographical coordinates
            CoordinateDto projectedPoint =
                new CoordinateDto
                {
                    Latitude =
                        start.Latitude +
                        t * (end.Latitude - start.Latitude),

                    Longitude =
                        start.Longitude +
                        t * (end.Longitude - start.Longitude)
                };

            // Rider se projected point tak Haversine distance
            double distanceFromRoute =
                DistanceCalculator.CalculateMeters(
                    point,
                    projectedPoint
                );

            // Driver origin se projection tak distance
            double distanceAlongRoute =
                cumulativeDistance +
                t * segmentLength;

            return new RouteProjectionDto
            {
                SegmentIndex = segmentIndex,

                Fraction = t,

                Location = projectedPoint,

                DistanceFromRouteMeters =
                    distanceFromRoute,

                DistanceAlongRouteMeters =
                    distanceAlongRoute
            };
        }
    }
}