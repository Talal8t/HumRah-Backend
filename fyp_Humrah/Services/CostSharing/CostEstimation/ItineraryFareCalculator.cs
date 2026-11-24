using fyp_Humrah.Services.CostSharing.CostAllocation;
using fyp_Humrah.Services.Routing;

namespace fyp_Humrah.Services.CostSharing.CostEstimation;

internal sealed record FareParty(int PickupIndex, int DropoffIndex, int Seats);
internal sealed record ItineraryFare(decimal Amount, decimal SharedDistanceKm, JourneyContribution Breakdown);

internal sealed class ItineraryFareCalculator
{
    public ItineraryFare Calculate(decimal cost, BookingItinerary itinerary, int seats,
        IReadOnlyList<FareParty> existingParties)
    {
        var parties = existingParties.Append(new(itinerary.PickupIndex, itinerary.DropoffIndex, seats)).ToArray();
        var legs = itinerary.Route.Legs;
        if (parties.Any(p => p.Seats is < 1 or > 20 || p.PickupIndex < 0 ||
            p.PickupIndex >= p.DropoffIndex || p.DropoffIndex >= legs.Count - 1))
            throw new ArgumentException("A fare party has invalid stops or seat count.", nameof(existingParties));

        var nextId = 1;
        var occupants = parties.Select(party =>
        {
            var ids = Enumerable.Range(nextId, party.Seats).ToArray();
            nextId += party.Seats;
            return (Party: party, Ids: ids);
        }).ToArray();
        // Leg i stop i-1 se stop i tak jati hai; pickup ke baad hi rider share lagao.
        var segments = legs.Select((leg, index) => new JourneyCostSegment((decimal)leg.DistanceMeters / 1000m,
            occupants.Where(p => index > p.Party.PickupIndex && index <= p.Party.DropoffIndex)
                .SelectMany(p => p.Ids).ToArray())).Where(leg => leg.RoadDistanceKm > 0).ToArray();
        if (segments.Length == 0)
            throw new ArgumentException("The itinerary has no billable road distance.", nameof(itinerary));

        var breakdown = new CostAllocationService().Allocate(cost, segments);
        var riderIds = occupants[^1].Ids.ToHashSet();
        var distance = segments.Where(segment => segment.RiderIds.Contains(occupants[^1].Ids[0]))
            .Sum(segment => segment.RoadDistanceKm);
        if (distance <= 0)
            throw new ArgumentException("Pickup and drop-off have no road distance between them.", nameof(itinerary));

        return new(breakdown.Riders.Where(rider => riderIds.Contains(rider.RiderId)).Sum(rider => rider.Charge),
            Math.Round(distance, 3), breakdown);
    }
}
