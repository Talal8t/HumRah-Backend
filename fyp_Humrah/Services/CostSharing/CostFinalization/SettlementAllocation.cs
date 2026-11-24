using fyp_Humrah.Models;
using fyp_Humrah.Services.CostSharing.CostAllocation;

namespace fyp_Humrah.Services.CostSharing.CostFinalization;

internal sealed record BookingAllocation(decimal Calculated, IReadOnlyList<SettlementSegment> Segments);
internal sealed record SettlementPlan(IReadOnlyDictionary<int, BookingAllocation> Bookings,
    IReadOnlyList<SettlementSegment> Segments);

internal static class SettlementAllocation
{
    internal static SettlementPlan? Build(RideShare ride, IReadOnlyList<RideBooking> bookings,
        ICostAllocationService allocator)
    {
        if (ride.RouteDistanceKm is not > 0 || ride.JourneyCost is not { } cost || !Money(cost))
            return null;

        var stops = ride.Stopovers.OrderBy(stop => stop.StopOrder).ToArray();
        if (stops.Any(stop => stop.StopOrder is not > 0 || stop.RouteKm is null) ||
            stops.Select(stop => stop.StopOrder).Distinct().Count() != stops.Length)
            return null;

        var parties = new List<(int BookingId, int Pickup, int Dropoff, int[] Occupants)>();
        var nextId = 1;
        var usedSeats = new HashSet<int>();
        foreach (var booking in bookings)
        {
            var indexes = Enumerable.Range(0, stops.Length).Where(index => stops[index].BookingId == booking.BookingId).ToArray();
            if (indexes is not [var pickup, var dropoff] || stops[pickup].StopType != "Pickup" ||
                stops[dropoff].StopType != "Dropoff" || stops[pickup].RouteKm >= stops[dropoff].RouteKm)
                return null;

            var numbers = ride.RideSeats.Where(seat => seat.BookingId == booking.BookingId).ToArray();
            if (numbers.Length == 0 || numbers.Any(seat => seat.SeatNumber is not > 0 ||
                !usedSeats.Add(seat.SeatNumber.Value)))
                return null;

            parties.Add((booking.BookingId, pickup, dropoff, Enumerable.Range(nextId, numbers.Length).ToArray()));
            nextId += numbers.Length;
        }

        var legs = new List<JourneyCostSegment>();
        var start = 0m;
        for (var index = 0; index <= stops.Length; index++)
        {
            var end = index < stops.Length ? stops[index].RouteKm!.Value : ride.RouteDistanceKm.Value;
            if (end < start || end > ride.RouteDistanceKm.Value)
                return null;

            // Rider ka share pickup ke baad aur drop-off tak lagta hai.
            if (end > start)
                legs.Add(new(end - start, parties.Where(party => index > party.Pickup && index <= party.Dropoff)
                    .SelectMany(party => party.Occupants).ToArray()));
            start = end;
        }

        var allocation = allocator.Allocate(cost, legs);
        var summaries = allocation.Segments.Select((segment, index) => new SettlementSegment(index + 1,
            segment.RoadDistanceKm, segment.AllocatedCost, segment.RiderIds.Count + 1, 0)).ToArray();
        var byBooking = parties.ToDictionary(party => party.BookingId, party =>
        {
            var ids = party.Occupants.ToHashSet();
            var covered = allocation.Segments.Select((segment, index) =>
                summaries[index] with { BookingSeats = segment.RiderIds.Count(ids.Contains) })
                .Where(segment => segment.BookingSeats > 0).ToArray();
            return new BookingAllocation(allocation.Riders.Where(rider => ids.Contains(rider.RiderId))
                .Sum(rider => rider.Charge), covered);
        });
        return new(byBooking, summaries);
    }

    internal static bool Money(decimal amount) => amount >= 0 && decimal.Round(amount, 2) == amount;
}
