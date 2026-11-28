using System;

namespace fyp_Humrah.Models;

public class RideNavigationState
{
    // Har ride ki sirf aik active navigation row
    public int RideShareId { get; set; }
    public Guid? RouteId { get; set; }
    public byte[]? RideVersion { get; set; }
    public string? RouteJson { get; set; }
    public string Status { get; set; } = "WaitingForRoute";

    // Active polyline par driver ki progress metres mein
    public double GeometryProgressMeters { get; set; }
    public double GeometryLengthMeters { get; set; }
    public double? DistanceFromRouteMeters { get; set; }
    public int ConsecutiveOffRoute { get; set; }
    public DateTime? LastProcessedCapturedAt { get; set; }
    public DateTime? LastOnRouteCapturedAt { get; set; }
    public DateTime? LastOffRouteCapturedAt { get; set; }
    public DateTime? LastAttemptAt { get; set; }
    public DateTime? CalculatedAt { get; set; }
    public byte[] StateVersion { get; set; } = null!;
}
