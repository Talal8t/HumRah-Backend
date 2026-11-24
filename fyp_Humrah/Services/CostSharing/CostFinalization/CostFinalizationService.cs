using System.Text.Json;
using fyp_Humrah.Data;
using fyp_Humrah.Models;
using fyp_Humrah.Services.CostSharing.CostAllocation;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Services.CostSharing.CostFinalization;

public sealed class CostFinalizationService(customDbContext db, ICostAllocationService allocator) : ICostFinalizationService
{
    private const string RiderEvent = "RiderCostFinalized";
    private const string RideEventType = "RideCostsFinalized";

    public async Task<SettlementResult> GetAsync(int id, int userId, bool bookingScoped, CancellationToken token)
    {
        var target = await FindTargetAsync(id, userId, bookingScoped, token);
        if (target is null)
            return new(null, 404, "settlement_not_found");

        var snapshot = await ReadSnapshotAsync(target.RideId, target.BookingId, token);
        if (snapshot is not null)
            return new(snapshot, 200);
        if (target.BookingId is null)
            return new(null, 409, "journey_not_settled");

        var costs = await db.RideCostCalculations.AsNoTracking().Where(item => item.RequestId == target.RequestId)
            .Take(2).ToListAsync(token);
        return costs.Count == 1
            ? new(ToFare(target.RideId, target.BookingId.Value, costs[0], null), 200)
            : new(null, 409, "fare_data_invalid");
    }

    public async Task<SettlementResult> FinalizeAsync(int id, int userId, bool bookingScoped, CancellationToken token)
    {
        var target = await FindTargetAsync(id, userId, bookingScoped, token);
        if (target is null)
            return new(null, 404, "settlement_not_found");

        await using var transaction = await db.Database.BeginTransactionAsync(token);
        // Parent ride lock se rider aur overall settlement ek waqt mein safely reconcile hoti hain.
        var claimed = await db.RideShares.Where(ride => ride.RideShareId == target.RideId &&
            (ride.DriverUserId == userId || bookingScoped && db.RideBookings.Any(booking =>
                booking.BookingId == id && booking.RideShareId == ride.RideShareId && booking.RiderUserId == userId)))
            .ExecuteUpdateAsync(update => update.SetProperty(ride => ride.RideStatus, ride => ride.RideStatus), token);
        if (claimed != 1)
            return new(null, 404, "settlement_not_found");

        var existing = await ReadSnapshotAsync(target.RideId, target.BookingId, token);
        if (existing is not null)
            return new(existing, 200);

        var ride = await db.RideShares.AsNoTracking().Include(item => item.Stopovers).Include(item => item.RideSeats)
            .AsSplitQuery().SingleAsync(item => item.RideShareId == target.RideId, token);
        var bookings = await db.RideBookings.AsNoTracking()
            .Where(item => item.RideShareId == target.RideId).OrderBy(item => item.BookingId).ToListAsync(token);
        var active = bookings.Where(booking => booking.BookingStatus != "Cancelled").ToArray();
        var selected = target.BookingId.HasValue ? active.Where(booking => booking.BookingId == target.BookingId).ToArray() : active;
        if (bookingScoped && selected.Length != 1 ||
            (bookingScoped ? ride.RideStatus is not ("InProgress" or "Completed") : ride.RideStatus != "Completed") ||
            selected.Any(booking => booking.BookingStatus != "Completed" || booking.PickupTime is null ||
                booking.DropoffTime is null || booking.DropoffTime < booking.PickupTime))
            return new(null, 409, "settlement_state_invalid");

        var plan = SettlementAllocation.Build(ride, active, allocator);
        if (plan is null || active.Any(booking => booking.RequestId is not > 0) ||
            active.Select(booking => booking.RequestId).Distinct().Count() != active.Length)
            return new(null, 409, "fare_data_invalid");

        var now = DateTime.UtcNow;
        var results = new List<FareSettlement>();
        foreach (var booking in selected)
        {
            var status = await SettleBookingAsync(ride, booking, plan.Bookings[booking.BookingId], userId, now, token);
            if (status is null)
                return new(null, 409, "fare_data_invalid");
            results.Add(status);
        }

        FareSettlement final;
        if (bookingScoped)
            final = results.Single();
        else
        {
            var total = ride.JourneyCost!.Value;
            var riderTotal = results.Sum(result => result.FinalAmount!.Value);
            if (riderTotal > total)
                return new(null, 409, "fare_data_invalid");

            final = new(ride.RideShareId, null, "Finalized", null, null, null, null, total,
                total - riderTotal, riderTotal, AsUtc(now), plan.Segments);
            Record(final, userId, now);
        }

        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return new(final, 200);
    }

    private async Task<FareSettlement?> SettleBookingAsync(RideShare ride, RideBooking booking,
        BookingAllocation plan, int userId, DateTime now, CancellationToken token)
    {
        var costs = await db.RideCostCalculations.Where(item => item.RequestId == booking.RequestId)
            .Take(2).ToListAsync(token);
        if (costs.Count != 1 || costs[0].LockedAmount is not { } locked ||
            costs[0].MaximumAcceptedAmount is not { } cap || !SettlementAllocation.Money(locked) ||
            !SettlementAllocation.Money(cap) || locked > cap || !HasApprovedQuote(costs[0].SegmentBreakdownJson, cap))
            return null;

        var cost = costs[0];
        if (cost.CalculationStatus == "Finalized")
        {
            var snapshot = await ReadSnapshotAsync(ride.RideShareId, booking.BookingId, token);
            return snapshot is not null && cost.FinalAmount is { } final && SettlementAllocation.Money(final) &&
                snapshot.FinalAmount == final && final <= locked ? snapshot : null;
        }

        if (cost.CalculationStatus != "Locked" || cost.FinalAmount is not null || cost.FinalizedAt is not null)
            return null;

        // Cancellation ya allocation changes accepted/locked fare ko upar nahi le ja sakti.
        cost.FinalAmount = Math.Min(plan.Calculated, locked);
        cost.CurrentAmount = cost.FinalAmount;
        cost.CalculationStatus = "Finalized";
        cost.FinalizedAt = now;
        var settlement = ToFare(ride.RideShareId, booking.BookingId, cost, plan.Segments) with
        {
            EligibleJourneyCost = ride.JourneyCost
        };
        Record(settlement, userId, now);
        return settlement;
    }

    private static bool HasApprovedQuote(string? json, decimal cap)
    {
        if (json is null)
            return false;
        try
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.ValueKind == JsonValueKind.Object &&
                document.RootElement.TryGetProperty("quote", out var quote) && quote.ValueKind == JsonValueKind.Object &&
                quote.TryGetProperty("Amount", out var amount) && amount.ValueKind == JsonValueKind.Number &&
                amount.TryGetDecimal(out var approved) && approved == cap;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private void Record(FareSettlement settlement, int actor, DateTime now) =>
        db.RideEvents.Add(new RideEvent
        {
            RideShareId = settlement.RideId, BookingId = settlement.BookingId, UserId = actor,
            EventType = settlement.BookingId.HasValue ? RiderEvent : RideEventType,
            OccurredAt = now, EventDataJson = JsonSerializer.Serialize(settlement)
        });

    private async Task<FareSettlement?> ReadSnapshotAsync(int rideId, int? bookingId, CancellationToken token)
    {
        var eventType = bookingId.HasValue ? RiderEvent : RideEventType;
        var json = await db.RideEvents.AsNoTracking().Where(item => item.RideShareId == rideId &&
            item.BookingId == bookingId && item.EventType == eventType).OrderBy(item => item.EventId)
            .Select(item => item.EventDataJson).FirstOrDefaultAsync(token);
        if (json is null)
            return null;
        try
        {
            return JsonSerializer.Deserialize<FareSettlement>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private async Task<Target?> FindTargetAsync(int id, int userId, bool bookingScoped, CancellationToken token)
    {
        if (!bookingScoped)
            return await db.RideShares.AsNoTracking().Where(ride => ride.RideShareId == id && ride.DriverUserId == userId)
                .Select(ride => new Target(ride.RideShareId, null, null)).SingleOrDefaultAsync(token);

        return await (from booking in db.RideBookings.AsNoTracking()
            join ride in db.RideShares.AsNoTracking() on booking.RideShareId equals ride.RideShareId
            where booking.BookingId == id && (booking.RiderUserId == userId || ride.DriverUserId == userId)
            select new Target(ride.RideShareId, booking.BookingId, booking.RequestId)).SingleOrDefaultAsync(token);
    }

    private static FareSettlement ToFare(int rideId, int bookingId, RideCostCalculation cost,
        IReadOnlyList<SettlementSegment>? segments) =>
        new(rideId, bookingId, cost.CalculationStatus ?? "Unknown", cost.EstimatedAmount, cost.MaximumAcceptedAmount,
            cost.LockedAmount, cost.FinalAmount, null, null, null,
            (cost.FinalizedAt ?? cost.LastCalculatedAt) is { } date ? AsUtc(date) : null, segments);

    private static DateTimeOffset AsUtc(DateTime time) => new(DateTime.SpecifyKind(time, DateTimeKind.Utc));

    private sealed record Target(int RideId, int? BookingId, int? RequestId);
}
