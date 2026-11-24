namespace fyp_Humrah.Services.CostSharing.CostAllocation;

public interface ICostAllocationService
{
    JourneyContribution Allocate(decimal journeyCost, IReadOnlyList<JourneyCostSegment> segments,
        IReadOnlyDictionary<int, decimal>? acceptedQuotes = null);
}
