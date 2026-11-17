using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class RideCostCalculation
{
    public int CostCalculationId { get; set; }

    public int? RequestId { get; set; }

    public string? CalculationStatus { get; set; }

    public decimal? JourneyCostSnapshot { get; set; }

    public decimal? EstimatedAmount { get; set; }

    public decimal? LockedAmount { get; set; }

    public decimal? MaximumAcceptedAmount { get; set; }

    public decimal? CurrentAmount { get; set; }

    public decimal? FinalAmount { get; set; }

    public decimal? SharedDistanceKm { get; set; }

    public decimal? EligibleDetourAmount { get; set; }

    public decimal? PlatformFeeAmount { get; set; }

    public decimal? CapAdjustmentAmount { get; set; }

    public string? SegmentBreakdownJson { get; set; }

    public DateTime? LastCalculatedAt { get; set; }

    public DateTime? FinalizedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual RideRequest? Request { get; set; }
}
