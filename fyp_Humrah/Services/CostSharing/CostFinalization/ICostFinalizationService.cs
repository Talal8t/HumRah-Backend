namespace fyp_Humrah.Services.CostSharing.CostFinalization;

public sealed record SettlementSegment(int Order, decimal RoadDistanceKm, decimal EligibleCost, int Occupants,
    int BookingSeats);
public sealed record FareSettlement(int RideId, int? BookingId, string Status, decimal? Estimated,
    decimal? ApprovedMaximum, decimal? Locked, decimal? FinalAmount, decimal? EligibleJourneyCost,
    decimal? DriverResidual, decimal? RiderTotal, DateTimeOffset? CalculatedAt,
    IReadOnlyList<SettlementSegment>? Segments = null);
public sealed record SettlementResult(FareSettlement? Settlement, int Status, string? Error = null);

public interface ICostFinalizationService
{
    Task<SettlementResult> GetAsync(int id, int userId, bool bookingScoped, CancellationToken token);
    Task<SettlementResult> FinalizeAsync(int id, int userId, bool bookingScoped, CancellationToken token);
}
