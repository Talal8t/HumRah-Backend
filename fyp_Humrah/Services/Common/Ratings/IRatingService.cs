using fyp_Humrah.DTOs.Ratings;

namespace fyp_Humrah.Services.Common.Ratings;

public enum SubmitRatingOutcome
{
    Created,
    NotFound,
    NotEligible,
    AlreadyRated,
    InvalidFeedback
}

public record SubmitRatingResult(
    SubmitRatingOutcome Outcome,
    RatingStatusDto? Data = null);

public interface IRideRatingService
{
    // Current user rating de sakta hai ya pehle de chuka?
    Task<RatingStatusDto?> GetMyRatingStatusAsync(
        int userId,
        int bookingId);

    // Rider ya Driver ki rating save karo
    Task<SubmitRatingResult> SubmitRatingAsync(
        int userId,
        int bookingId,
        SubmitRideRatingDto request);
}