
namespace fyp_Humrah.DTOs.Ratings;

public class RatingStatusDto
{
    public int BookingId { get; set; }

    public string ReviewerRole { get; set; } = string.Empty;

    public int ReviewedUserId { get; set; }

    public string ReviewedUserName { get; set; } = string.Empty;

    public bool CanRate { get; set; }

    public bool AlreadyRated { get; set; }

    public string? UnavailableReason { get; set; }

    public List<string> FeedbackOptions { get; set; } = new();

    public MySubmittedRatingDto? MyRating { get; set; }
}

public class MySubmittedRatingDto
{
    public int RatingId { get; set; }

    public int Score { get; set; }

    public string? ReviewText { get; set; }

    public List<string> FeedbackTags { get; set; } = new();

    public DateTime? CreatedAt { get; set; }
}
