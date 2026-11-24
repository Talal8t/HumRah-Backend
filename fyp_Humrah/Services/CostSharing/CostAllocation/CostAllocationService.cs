namespace fyp_Humrah.Services.CostSharing.CostAllocation;

public sealed record JourneyCostSegment(decimal RoadDistanceKm, IReadOnlyCollection<int> RiderIds);
public sealed record SegmentContribution(decimal RoadDistanceKm, decimal AllocatedCost, decimal CostPerOccupant,
    IReadOnlyList<int> RiderIds);
public sealed record RiderContribution(int RiderId, decimal Charge, decimal? AcceptedQuote);
public sealed record JourneyContribution(decimal JourneyCost, decimal DriverContribution,
    IReadOnlyList<RiderContribution> Riders, IReadOnlyList<SegmentContribution> Segments);

public sealed class CostAllocationService : ICostAllocationService
{
    public JourneyContribution Allocate(decimal journeyCost, IReadOnlyList<JourneyCostSegment> segments,
        IReadOnlyDictionary<int, decimal>? acceptedQuotes = null)
    {
        if (!IsMoney(journeyCost))
            throw new ArgumentOutOfRangeException(nameof(journeyCost));

        if (segments.Count == 0 || segments.Any(segment => segment.RoadDistanceKm <= 0 ||
            segment.RiderIds.Any(id => id <= 0) || segment.RiderIds.Distinct().Count() != segment.RiderIds.Count))
        {
            throw new ArgumentException("Use positive segment distances and distinct positive rider IDs.", nameof(segments));
        }

        var riderIds = segments.SelectMany(segment => segment.RiderIds).Distinct().Order().ToArray();
        if (acceptedQuotes is not null &&
            (acceptedQuotes.Count != riderIds.Length ||
             riderIds.Any(id => !acceptedQuotes.TryGetValue(id, out var quote) || !IsMoney(quote))))
        {
            throw new ArgumentException("Final allocation requires one valid accepted quote per rider.", nameof(acceptedQuotes));
        }

        var totalDistance = segments.Sum(segment => segment.RoadDistanceKm);
        var runningDistance = 0m;
        var allocated = 0m;
        var riderTotals = riderIds.ToDictionary(id => id, _ => 0m);
        var breakdown = new List<SegmentContribution>(segments.Count);
        foreach (var segment in segments)
        {
            runningDistance += segment.RoadDistanceKm;
            // Jama shuda distance se segment amounts nikalo taake total budget reconcile ho.
            var cumulativeCost = journeyCost * (runningDistance / totalDistance);
            var segmentCost = cumulativeCost - allocated;
            allocated = cumulativeCost;
            var occupants = segment.RiderIds.Order().ToArray();
            var share = segmentCost / (occupants.Length + 1);
            foreach (var id in occupants)
                riderTotals[id] += share;

            breakdown.Add(new(segment.RoadDistanceKm, segmentCost, share, occupants));
        }

        var riders = new List<RiderContribution>(riderIds.Length);
        foreach (var id in riderIds)
        {
            decimal? cap = acceptedQuotes is null ? null : acceptedQuotes[id];
            // Rider ki rounding aur accepted cap ka baqi amount driver cover karega.
            var charge = Math.Round(riderTotals[id], 2, MidpointRounding.ToNegativeInfinity);
            riders.Add(new(id, Math.Min(charge, cap ?? charge), cap));
        }

        return new(journeyCost, journeyCost - riders.Sum(rider => rider.Charge), riders, breakdown);
    }

    private static bool IsMoney(decimal amount) =>
        amount >= 0 && decimal.Round(amount, 2) == amount;
}
