using HumRah.Routing;
using fyp_Humrah.DTOs.RideTracking;

namespace fyp_Humrah.BusinessLogic.Matching
{
    public static class VisualGuidanceCalculator
    {
        // Stop ke qareeb instruction confirmation ka threshold
        private const double NearStopMeters = 15;

        private class StepPosition
        {
            public RouteStepDto Step { get; set; } = new();
            public int LegIndex { get; set; }
            public int StepIndex { get; set; }
            public double Start { get; set; }
            public double End { get; set; }
        }

        private class RouteLayout
        {
            public List<StepPosition> Steps { get; set; } = new();
            public double FullLength { get; set; }
            public double StepLength { get; set; }
            public double FirstLegEnd { get; set; }
        }

        // Purani step-free route ko navigation ke liye use nahi karna
        public static bool IsValid(RouteOptionDto route)
        {
            return BuildLayout(route) != null;
        }

        // Driver pending stop se aage nikal gaya ho toh rerouting chahiye
        public static bool HasPassedPendingStop(
            RouteOptionDto route, double geometryProgressMeters,
            double toleranceMeters)
        {
            if (route.Legs.Count <= 1) return false;
            var layout = BuildLayout(route);
            if (layout == null) return false;
            double along = ToStepProgress(layout, geometryProgressMeters);
            return along > layout.FirstLegEnd + toleranceMeters;
        }

        // Wohi ordered step geometry use karna; passenger stop se aage waypoint skip nahin karna.
        public static int CountPassedDriverWaypoints(
            RouteOptionDto route, double geometryProgressMeters,
            double toleranceMeters, int optionalPrefixCount)
        {
            var layout = BuildLayout(route);
            if (layout == null) return 0;
            double along = ToStepProgress(layout, geometryProgressMeters);
            int passed = 0;
            for (int i = 0; i < optionalPrefixCount; i++)
            {
                var leg = layout.Steps.Where(s => s.LegIndex == i).ToList();
                if (leg.Count == 0 || along <= leg.Max(s => s.End) + toleranceMeters)
                    break;
                passed++;
            }
            return passed;
        }

        public static VisualGuidanceDto? Calculate(
            RouteOptionDto route, double geometryProgressMeters,
            int? nextStopoverId, int? nextBookingId, string nextStopType)
        {
            var layout = BuildLayout(route);
            if (layout == null || !double.IsFinite(geometryProgressMeters))
                return null;

            // Full route progress ko ordered step geometry par map karna
            double along = ToStepProgress(layout, geometryProgressMeters);

            // Driver stop cross kar gaya lekin completion record nahi hui
            if (along > layout.FirstLegEnd + NearStopMeters)
            {
                return new VisualGuidanceDto
                {
                    Instruction = nextStopType == "DriverStop"
                        ? "Continue along the route. Updating waypoint guidance."
                        : "Pending stop not confirmed. Follow the updated route.",
                    NextStopoverId = nextStopoverId,
                    NextBookingId = nextBookingId,
                    NextStopType = nextStopType
                };
            }

            double progress = Math.Min(along, layout.FirstLegEnd);
            double remainingDistance = 0;
            double remainingSeconds = 0;
            double distanceToStop = 0;

            // Har step ka remaining road distance aur duration add karna
            foreach (var item in layout.Steps)
            {
                double fraction = RemainingFraction(item, progress);
                // Future legs abhi bilkul complete nahi hue
                if (item.LegIndex > 0) fraction = 1;
                remainingDistance += item.Step.DistanceMeters * fraction;
                remainingSeconds += item.Step.DurationSeconds * fraction;
                if (item.LegIndex == 0)
                    distanceToStop += item.Step.DistanceMeters * fraction;
            }

            var result = new VisualGuidanceDto
            {
                Status = "Navigating",
                NextStopoverId = nextStopoverId,
                NextBookingId = nextBookingId,
                NextStopType = nextStopType,
                LegIndex = 0,
                RemainingDrivingDistanceMeters = Math.Round(remainingDistance, 1),
                RemainingDrivingSeconds = Math.Round(remainingSeconds, 1)
            };

            // GPS sirf stop ke qareeb hone ka estimate deta hai
            // Pickup ya dropoff khud se complete nahi karna
            if (distanceToStop <= NearStopMeters &&
                layout.FirstLegEnd - progress <= NearStopMeters)
            {
                result.Status = "NearStop";
                result.Instruction = StopInstruction(nextStopType, true);
                result.IconKey = "arrival";
                result.ManeuverType = "arrive";
                result.DistanceToManeuverMeters = Math.Round(distanceToStop, 1);
                return result;
            }

            // Agla maneuver current step ke END par hota hai
            // Future leg ki turn ko current stop se pehle na dikhana
            StepPosition? upcoming = layout.Steps.FirstOrDefault(s =>
                s.LegIndex == 0 && s.Step.ManeuverType != "depart" &&
                s.Start > progress + 0.01);

            if (upcoming == null)
            {
                // Agla confirmed stop hi final instruction hai
                result.Instruction = StopInstruction(nextStopType, false);
                result.IconKey = "arrival";
                result.ManeuverType = "arrive";
                result.DistanceToManeuverMeters = Math.Round(distanceToStop, 1);
                return result;
            }

            // Maneuver tak remaining road distance calculate karna
            double toManeuver = 0;
            foreach (var item in layout.Steps)
            {
                if (item.LegIndex != 0 || item.StepIndex >= upcoming.StepIndex)
                    break;
                toManeuver += item.Step.DistanceMeters *
                    RemainingFraction(item, progress);
            }

            RouteStepDto next = upcoming.Step;
            result.StepIndex = upcoming.StepIndex;
            result.ManeuverType = next.ManeuverType;
            result.Modifier = next.Modifier;
            result.Exit = next.Exit;
            result.RoadName = string.IsNullOrWhiteSpace(next.Name)
                ? next.RoadRef : next.Name;
            result.DistanceToManeuverMeters = Math.Round(toManeuver, 1);
            result.Instruction = next.ManeuverType == "arrive"
                ? StopInstruction(nextStopType, false) : Instruction(next);
            result.IconKey = Icon(next);
            return result;
        }

        // Geometry progress ko step geometry ki units mein lana
        private static double ToStepProgress(RouteLayout layout, double along)
        {
            if (layout.FullLength <= 0) return 0;
            return layout.StepLength * Math.Clamp(along / layout.FullLength, 0, 1);
        }

        private static double RemainingFraction(StepPosition item, double progress)
        {
            double length = item.End - item.Start;
            if (length <= 0.001)
                return progress < item.Start ? 1 : 0;
            return Math.Clamp((item.End - progress) / length, 0, 1);
        }

        // Maneuver intervals ek dafa ordered geometry se tayar karna
        private static RouteLayout? BuildLayout(RouteOptionDto route)
        {
            try
            {
                if (route.Geometry == null || route.Legs == null ||
                    route.Legs.Count == 0 || route.Legs.Count > 61 ||
                    !double.IsFinite(route.DistanceMeters) || route.DistanceMeters < 0 ||
                    !double.IsFinite(route.DurationSeconds) || route.DurationSeconds < 0)
                    return null;

                var overview = route.Geometry.Coordinates;
                if (overview == null || overview.Count < 2 || overview.Count > 100000)
                    return null;
                double fullLength = Length(overview);
                var layout = new RouteLayout { FullLength = fullLength };
                double along = 0;
                double roadDistance = 0;
                double duration = 0;
                double[] previous = overview[0];
                int pointCount = 0;

                for (int legIndex = 0; legIndex < route.Legs.Count; legIndex++)
                {
                    var leg = route.Legs[legIndex];
                    if (leg.Steps == null || leg.Steps.Count < 2 ||
                        leg.Steps[0].ManeuverType != "depart" ||
                        leg.Steps[^1].ManeuverType != "arrive" ||
                        !double.IsFinite(leg.DistanceMeters) || leg.DistanceMeters < 0 ||
                        !double.IsFinite(leg.DurationSeconds) || leg.DurationSeconds < 0)
                        return null;
                    double legDistance = 0;
                    double legDuration = 0;

                    for (int i = 0; i < leg.Steps.Count; i++)
                    {
                        var step = leg.Steps[i];
                        if (layout.Steps.Count >= 10000 || step.Geometry == null ||
                            step.ManeuverLocation == null || step.ManeuverLocation.Count != 2 ||
                            string.IsNullOrWhiteSpace(step.ManeuverType) ||
                            !double.IsFinite(step.DistanceMeters) || step.DistanceMeters < 0 ||
                            !double.IsFinite(step.DurationSeconds) || step.DurationSeconds < 0)
                            return null;
                        if ((step.ManeuverType == "depart" && i != 0) ||
                            (step.ManeuverType == "arrive" && i != leg.Steps.Count - 1))
                            return null;

                        var points = step.Geometry.Coordinates;
                        if (points == null || points.Count == 0 ||
                            points.Count > 100000 || pointCount + points.Count > 200000)
                            return null;
                        pointCount += points.Count;
                        double length = Length(points);
                        // Steps disconnected hon toh ghalat instruction na dena
                        if (Meters(previous, points[0]) > 3 ||
                            Meters(step.ManeuverLocation.ToArray(), points[0]) > 5 ||
                            (length <= 0.001 && step.DistanceMeters > 1))
                            return null;
                        if (step.ManeuverType == "arrive" &&
                            (step.DistanceMeters > 1 || length > 1))
                            return null;

                        layout.Steps.Add(new StepPosition
                        {
                            Step = step, LegIndex = legIndex, StepIndex = i,
                            Start = along, End = along + length
                        });
                        along += length;
                        previous = points[^1];
                        legDistance += step.DistanceMeters;
                        legDuration += step.DurationSeconds;
                    }

                    // OSRM rounded numbers mein chhota farq ho sakta hai
                    double tolerance = Math.Max(5, leg.Steps.Count * 0.2);
                    if (Math.Abs(legDistance - leg.DistanceMeters) > tolerance ||
                        Math.Abs(legDuration - leg.DurationSeconds) > tolerance)
                        return null;
                    roadDistance += legDistance;
                    duration += legDuration;
                    if (legIndex == 0) layout.FirstLegEnd = along;
                }

                if (Meters(previous, overview[^1]) > 3 ||
                    Math.Abs(along - fullLength) > Math.Max(5, fullLength * 0.01) ||
                    Math.Abs(roadDistance - route.DistanceMeters) >
                        Math.Max(5, layout.Steps.Count * 0.2) ||
                    Math.Abs(duration - route.DurationSeconds) >
                        Math.Max(5, layout.Steps.Count * 0.2))
                    return null;

                layout.StepLength = along;
                return layout;
            }
            catch (ArgumentException) { return null; }
        }

        private static double Length(List<double[]> points)
        {
            if (points.Count == 0) throw new ArgumentException("Missing geometry.");
            // Single-point arrival geometry bhi valid ho sakti hai
            ValidatePoint(points[0]);
            double length = 0;
            for (int i = 1; i < points.Count; i++)
                length += Meters(points[i - 1], points[i]);
            return length;
        }

        private static void ValidatePoint(double[] point)
        {
            if (point == null || point.Length != 2 ||
                !double.IsFinite(point[0]) || !double.IsFinite(point[1]) ||
                point[0] < -180 || point[0] > 180 ||
                point[1] < -90 || point[1] > 90)
                throw new ArgumentException("Invalid route point.");
        }

        private static double Meters(double[] a, double[] b)
        {
            ValidatePoint(a);
            ValidatePoint(b);
            // Haversine se geometry segment ka distance nikalna
            double rad = Math.PI / 180;
            double dLat = (b[1] - a[1]) * rad;
            double dLon = (b[0] - a[0]) * rad;
            double h = Math.Pow(Math.Sin(dLat / 2), 2) +
                Math.Cos(a[1] * rad) * Math.Cos(b[1] * rad) *
                Math.Pow(Math.Sin(dLon / 2), 2);
            return 6371000 * 2 * Math.Asin(Math.Sqrt(Math.Clamp(h, 0, 1)));
        }

        private static string StopInstruction(string type, bool near)
        {
            // Driver waypoint ke liye physical stop ya confirmation zaroori nahin.
            if (type == "DriverStop") return "Continue through the route waypoint.";
            string label = type switch
            {
                "Pickup" => "pickup point",
                "Dropoff" => "drop-off point",
                "DriverStop" => "planned stop",
                _ => "destination"
            };
            return near ? "Approaching " + label + ". Confirm when safely reached."
                : "Continue to the " + label;
        }

        // OSRM ki maneuver type ko simple English direction mein convert karna
        private static string Instruction(RouteStepDto step)
        {
            if (step.ManeuverType is "roundabout" or "rotary" or
                "roundabout turn")
                return step.Exit is int exit && exit > 0
                    ? $"Enter roundabout and take exit {exit}"
                    : "Enter the roundabout";
            if (step.ManeuverType is "exit roundabout" or "exit rotary")
                return "Exit the roundabout";
            if (step.ManeuverType == "merge")
                return step.Modifier == "left" ? "Merge left" :
                    step.Modifier == "right" ? "Merge right" : "Merge ahead";
            if (step.ManeuverType == "on ramp") return "Take the entrance ramp";
            if (step.ManeuverType == "off ramp") return "Take the exit ramp";
            if (step.ManeuverType == "fork")
                return step.Modifier.Contains("left") ? "Keep left at the fork" :
                    step.Modifier.Contains("right") ? "Keep right at the fork" :
                    "Continue at the fork";
            if (step.ManeuverType is "notification" or "new name")
                return "Continue on the road";
            if (step.ManeuverType == "end of road")
                return step.Modifier == "left" ? "Turn left at the end of the road" :
                    step.Modifier == "right" ? "Turn right at the end of the road" :
                    "Follow the road ahead";
            // Unknown type par valid modifier use karna; direction invent nahi karni
            return step.Modifier switch
            {
                "left" => "Turn left", "right" => "Turn right",
                "slight left" => "Bear slightly left",
                "slight right" => "Bear slightly right",
                "sharp left" => "Turn sharply left",
                "sharp right" => "Turn sharply right",
                "uturn" => "Make a U-turn where permitted",
                "straight" => "Continue straight",
                _ => "Follow the indicated road"
            };
        }

        private static string Icon(RouteStepDto step)
        {
            if (step.ManeuverType == "arrive") return "arrival";
            if (step.ManeuverType is "roundabout" or "rotary" or
                "roundabout turn" or "exit roundabout" or "exit rotary")
                return "roundabout";
            if (step.ManeuverType is "notification" or "new name")
                return "straight";
            return step.Modifier switch
            {
                "left" => "left", "right" => "right",
                "slight left" => "slight_left", "slight right" => "slight_right",
                "sharp left" => "sharp_left", "sharp right" => "sharp_right",
                "uturn" => "uturn", "straight" => "straight",
                _ => "follow_route"
            };
        }
    }
}
