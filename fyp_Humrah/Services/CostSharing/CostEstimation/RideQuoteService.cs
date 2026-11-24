using System.Text.Json;
using fyp_Humrah.Data;
using fyp_Humrah.Models;
using fyp_Humrah.Services.Routing;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Services.CostSharing.CostEstimation;

public sealed record RideFareQuote(string RideVersion, string RouteId, decimal Amount, decimal SharedDistanceKm);
public sealed record RideFareApproval(string? RideVersion, string? RouteId, decimal? Amount);
public sealed record RideFareResult(RideFareQuote? Quote, int Status, string? Error = null, int? ApprovalId = null);

public sealed class RideQuoteService(customDbContext db, RequestItineraryPreviewService previews)
{
    private const string Approved = "RiderApproved";

    public async Task<RideFareResult> PreviewAsync(int rideId, int requestId, int riderId,
        CancellationToken cancellationToken)
    {
        var result = await previews.PreviewCoreAsync(rideId, requestId, riderId, true, cancellationToken);
        return result.Preview is { } preview && result.Fare is { } fare
            ? new(ToQuote(preview, fare), 200)
            : new(null, result.Status, result.Error);
    }

    public async Task<RideFareResult> ApproveAsync(int rideId, int requestId, int riderId, RideFareApproval approval,
        CancellationToken cancellationToken)
    {
        if (approval.RideVersion is not { Length: 12 } || approval.RouteId is not { Length: 64 } || approval.Amount is null)
            return new(null, 400, "invalid_quote_confirmation");

        var result = await previews.PreviewCoreAsync(rideId, requestId, riderId, true, cancellationToken);
        if (result.Preview is not { } preview || result.Fare is not { } fare)
            return new(null, result.Status, result.Error);

        var quote = ToQuote(preview, fare);
        if (quote.RideVersion != approval.RideVersion || quote.RouteId != approval.RouteId || quote.Amount != approval.Amount)
            return new(null, 409, "fare_quote_changed");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        // Route verify hone ke baad EF update ride ko lock karta hai aur purana quote reject karta hai.
        var expectedVersion = Convert.FromBase64String(quote.RideVersion);
        var claimed = await db.RideShares.Where(ride => ride.RideShareId == rideId && ride.RowVersion == expectedVersion &&
            ride.RideStatus == "Published" && ride.DepartureTime > DateTime.UtcNow &&
            ride.RideRequests.Any(request => request.RequestId == requestId &&
                request.RiderUserId == riderId && request.RequestStatus == "Pending"))
            .ExecuteUpdateAsync(properties => properties.SetProperty(ride => ride.RideStatus, ride => ride.RideStatus),
                cancellationToken);
        if (claimed != 1)
            return new(null, 409, "fare_quote_changed");

        if (await db.RideCostCalculations.AnyAsync(cost => cost.RequestId == requestId &&
            cost.CalculationStatus == Approved, cancellationToken))
            return new(null, 409, "fare_already_approved");

        var calculation = new RideCostCalculation
        {
            RequestId = requestId, CalculationStatus = Approved, JourneyCostSnapshot = fare.Breakdown.JourneyCost,
            EstimatedAmount = fare.Amount, CurrentAmount = fare.Amount, MaximumAcceptedAmount = fare.Amount,
            SharedDistanceKm = fare.SharedDistanceKm, EligibleDetourAmount = 0, PlatformFeeAmount = 0,
            SegmentBreakdownJson = JsonSerializer.Serialize(new { quote, segments = fare.Breakdown.Segments }),
            LastCalculatedAt = DateTime.UtcNow
        };

        db.RideCostCalculations.Add(calculation);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(quote, 201, ApprovalId: calculation.CostCalculationId);
    }

    private static RideFareQuote ToQuote(RequestItineraryPreview preview, ItineraryFare fare) =>
        new(preview.RideVersion, preview.RouteId, fare.Amount, fare.SharedDistanceKm);
}
