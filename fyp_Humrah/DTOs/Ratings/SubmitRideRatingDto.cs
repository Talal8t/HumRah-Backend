
using System.ComponentModel.DataAnnotations;

namespace fyp_Humrah.DTOs.Ratings;

public class SubmitRideRatingDto
{
    // Rating 1 se 5 stars tak ho sakti hai
    [Range(1, 5)]
    public int Score { get; set; }

    // Figma ke optional review text ke liye
    [MaxLength(1000)]
    public string? ReviewText { get; set; }

    // Figma feedback chips: Safe driving, On time, Friendly
    [MaxLength(3)]
    public List<string> FeedbackTags { get; set; } = new();
}
