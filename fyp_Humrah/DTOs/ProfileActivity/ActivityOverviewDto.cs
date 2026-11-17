
namespace fyp_Humrah.DTOs.ProfileActivity;

// Complete activity screen ka response
public class ActivityOverviewDto
{
    public string Role { get; set; } = string.Empty;

    public int TotalRides { get; set; }

    public int CompletedRides { get; set; }

    public int RatingCount { get; set; }

    public double? AverageRating { get; set; }

    public List<RideHistoryItemDto> History { get; set; } = new();

    public List<ReceivedRatingDto> ReceivedRatings { get; set; } = new();
}

// Rider ya Driver ki ride history
public class RideHistoryItemDto
{
    public int RideShareId { get; set; }

    public int? BookingId { get; set; }

    public string? Origin { get; set; }

    public string? Destination { get; set; }

    public DateTime? DepartureTime { get; set; }

    public string? Status { get; set; }
}

// User ko milne wali rating
public class ReceivedRatingDto
{
    public int RatingId { get; set; }

    public int? BookingId { get; set; }

    public int? Score { get; set; }

    public string? ReviewText { get; set; }

    public DateTime? CreatedAt { get; set; }
}
