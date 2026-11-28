namespace HumRah.Routing
{
    public static class DistanceCalculator
    {
        // Zameen ka average radius meters mein
        private const double EarthRadius = 6371000;

        // Latitude aur longitude validate karna
        public static bool IsValidCoordinate(CoordinateDto? point)
        {
            if (point == null)
            {
                return false;
            }

            if (!double.IsFinite(point.Latitude) ||
                !double.IsFinite(point.Longitude))
            {
                return false;
            }

            if (point.Latitude < -90 || point.Latitude > 90)
            {
                return false;
            }

            if (point.Longitude < -180 || point.Longitude > 180)
            {
                return false;
            }

            return true;
        }

        // Degrees ko radians mein convert karna
        private static double ToRadians(double degrees)
        {
            return degrees * Math.PI / 180;
        }

        // Do locations ka seedha geographical fasla
        public static double CalculateMeters(
            CoordinateDto start,
            CoordinateDto end)
        {
            if (!IsValidCoordinate(start) ||
                !IsValidCoordinate(end))
            {
                throw new ArgumentException("Invalid coordinates.");
            }

            double lat1 = ToRadians(start.Latitude);
            double lat2 = ToRadians(end.Latitude);

            // Latitude aur longitude ka difference
            double differenceLat = ToRadians(
                end.Latitude - start.Latitude
            );

            double differenceLon = ToRadians(
                end.Longitude - start.Longitude
            );

            // Haversine formula ka pehla hissa
            double a =
                Math.Pow(Math.Sin(differenceLat / 2), 2)
                +
                Math.Cos(lat1) *
                Math.Cos(lat2) *
                Math.Pow(Math.Sin(differenceLon / 2), 2);

            // Floating point calculation errors se bachna
            a = Math.Clamp(a, 0, 1);

            // Dono points ke darmiyan central angle
            double c = 2 * Math.Atan2(
                Math.Sqrt(a),
                Math.Sqrt(1 - a)
            );

            // Final distance meters mein
            return EarthRadius * c;
        }
    }
}