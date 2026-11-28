namespace fyp_Humrah.BusinessLogic.Matching
{
    public static class MatchScoreCalculator
    {
        public static double Calculate(
            double overlapPercent,
            double pickupDistanceMeters,
            double dropOffDistanceMeters,
            double maximumEndpointDistanceMeters,
            DateTimeOffset estimatedPickupAt,
            DateTimeOffset windowStart,
            DateTimeOffset windowEnd,
            double detourKm,
            double detourToleranceKm)
        {
            // 1. Route overlap score
            double overlapScore =
                Math.Clamp(
                    overlapPercent / 100,
                    0,
                    1
                );

            // 2. Pickup aur dropoff proximity
            double averageDistance =
                (
                    pickupDistanceMeters +
                    dropOffDistanceMeters
                ) / 2;

            double proximityScore =
                1 - Math.Clamp(
                    averageDistance /
                    maximumEndpointDistanceMeters,
                    0,
                    1
                );

            // 3. Rider ke time window ka middle
            double windowMinutes =
                (windowEnd - windowStart)
                    .TotalMinutes;

            DateTimeOffset preferredTime =
                windowStart.AddMinutes(
                    windowMinutes / 2
                );

            double timeDifference =
                Math.Abs(
                    (estimatedPickupAt - preferredTime)
                        .TotalMinutes
                );

            double timeScore =
                1 - Math.Clamp(
                    timeDifference /
                    Math.Max(windowMinutes / 2, 0.01),
                    0,
                    1
                );

            // 4. Detour efficiency
            double detourScore;

            if (detourToleranceKm <= 0)
            {
                detourScore = detourKm <= 0.001
                    ? 1
                    : 0;
            }
            else
            {
                detourScore =
                    1 - Math.Clamp(
                        detourKm / detourToleranceKm,
                        0,
                        1
                    );
            }

            // Final weighted matching score
            double score =
                (
                    overlapScore * 0.45 +
                    proximityScore * 0.25 +
                    timeScore * 0.15 +
                    detourScore * 0.15
                ) * 100;

            return Math.Round(score, 2);
        }
    }
}