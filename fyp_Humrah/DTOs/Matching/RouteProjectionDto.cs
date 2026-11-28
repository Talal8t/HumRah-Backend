using HumRah.Routing;

namespace fyp_Humrah.DTOs.Matching
{
    public class RouteProjectionDto
    {
        // Route ka segment number
        public int SegmentIndex { get; set; }

        // Segment par nearest position
        public double Fraction { get; set; }

        // Driver route par projected location
        public CoordinateDto Location { get; set; }
            = new CoordinateDto();

        // Rider se route tak geographical fasla
        public double DistanceFromRouteMeters { get; set; }

        // Driver origin se projected point tak fasla
        public double DistanceAlongRouteMeters { get; set; }
    }

    public class OrderedRouteMatchDto
    {
        public RouteProjectionDto Pickup { get; set; }
            = new RouteProjectionDto();

        public RouteProjectionDto DropOff { get; set; }
            = new RouteProjectionDto();

        public double GeometryLengthMeters { get; set; }

        public double SharedGeometryDistanceMeters { get; set; }
    }
}