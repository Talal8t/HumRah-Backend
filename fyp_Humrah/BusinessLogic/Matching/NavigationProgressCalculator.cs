using HumRah.Routing;

namespace fyp_Humrah.BusinessLogic.Matching
{
    public class NavigationProjection
    {
        public double AlongMeters { get; set; }
        public double DistanceMeters { get; set; }
        public double GeometryLengthMeters { get; set; }
    }

    public static class NavigationProgressCalculator
    {
        private const double EarthRadius = 6371000;
        private static double Rad(double value) => value * Math.PI / 180;

        // GeoJSON point ki valid range check karna
        private static bool Valid(double[] point)
        {
            return point != null && point.Length >= 2 &&
                double.IsFinite(point[0]) && double.IsFinite(point[1]) &&
                point[0] >= -180 && point[0] <= 180 &&
                point[1] >= -90 && point[1] <= 90;
        }

        private static double Length(double[] a, double[] b)
        {
            double dLat = Rad(b[1] - a[1]);
            double dLon = Rad(b[0] - a[0]);
            double h = Math.Pow(Math.Sin(dLat / 2), 2) +
                Math.Cos(Rad(a[1])) * Math.Cos(Rad(b[1])) *
                Math.Pow(Math.Sin(dLon / 2), 2);
            return 2 * EarthRadius * Math.Asin(
                Math.Sqrt(Math.Clamp(h, 0, 1)));
        }

        public static double GetLength(List<double[]> points)
        {
            if (points == null || points.Count < 2 ||
                points.Count > 100000 || points.Any(p => !Valid(p)))
                throw new ArgumentException("Invalid route geometry.");

            double length = 0;
            for (int i = 1; i < points.Count; i++)
                length += Length(points[i - 1], points[i]);
            return length;
        }

        public static NavigationProjection? Project(
            CoordinateDto gps, List<double[]> points,
            double minimumAlong, double maximumAlong)
        {
            double total = GetLength(points);
            double minimum = Math.Clamp(minimumAlong, 0, total);
            double maximum = Math.Clamp(maximumAlong, minimum, total);
            double along = 0;
            NavigationProjection? best = null;

            // GPS ko local origin maan kar nearest segment find karna
            double scaleX = EarthRadius * Math.Cos(Rad(gps.Latitude));
            for (int i = 1; i < points.Count; i++)
            {
                var a = points[i - 1];
                var b = points[i];
                double length = Length(a, b);
                double end = along + length;

                if (end >= minimum && along <= maximum)
                {
                    double ax = Rad(a[0] - gps.Longitude) * scaleX;
                    double ay = Rad(a[1] - gps.Latitude) * EarthRadius;
                    double bx = Rad(b[0] - gps.Longitude) * scaleX;
                    double by = Rad(b[1] - gps.Latitude) * EarthRadius;
                    double dx = bx - ax;
                    double dy = by - ay;
                    double square = dx * dx + dy * dy;
                    double t = square > 0
                        ? -(ax * dx + ay * dy) / square : 0;

                    // Sirf allowed progress window ka hissa consider karna
                    double low = length > 0
                        ? Math.Clamp((minimum - along) / length, 0, 1) : 0;
                    double high = length > 0
                        ? Math.Clamp((maximum - along) / length, 0, 1) : 1;
                    t = Math.Clamp(t, low, high);
                    double x = ax + t * dx;
                    double y = ay + t * dy;
                    double distance = Math.Sqrt(x * x + y * y);

                    if (best == null || distance < best.DistanceMeters)
                    {
                        best = new NavigationProjection
                        {
                            AlongMeters = along + t * length,
                            DistanceMeters = distance,
                            GeometryLengthMeters = total
                        };
                    }
                }
                along = end;
            }
            return best;
        }
    }
}
