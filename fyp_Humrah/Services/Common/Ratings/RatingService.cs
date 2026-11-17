
using fyp_Humrah.Data;
using fyp_Humrah.DTOs.Ratings;
using fyp_Humrah.Models;
using fyp_Humrah.Services.Common.Ratings;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace fyp_Humrah.Services.Common.Ratings;

public class RideRatingService : IRideRatingService
{
    private readonly customDbContext _db;

    // Figma ke actual Rider-to-Driver feedback options
    private static readonly string[] DriverFeedbackOptions =
    {
        "Safe driving",
        "On time",
        "Friendly"
    };

    public RideRatingService(customDbContext db)
    {
        _db = db;
    }

    // ===========================================
    // 1. CHECK MY RATING STATUS
    // ===========================================

    public async Task<RatingStatusDto?> GetMyRatingStatusAsync(
        int userId,
        int bookingId)
    {
        // Step 1: Booking database se retrieve karo
        var booking = await _db.RideBookings
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.BookingId == bookingId);

        if (booking == null ||
            !booking.RiderUserId.HasValue ||
            !booking.RideShareId.HasValue)
        {
            return null;
        }

        // Step 2: Booking ki original ride retrieve karo
        var ride = await _db.RideShares
            .AsNoTracking()
            .FirstOrDefaultAsync(r =>
                r.RideShareId == booking.RideShareId.Value);

        if (ride == null || !ride.DriverUserId.HasValue)
            return null;

        int riderId = booking.RiderUserId.Value;
        int driverId = ride.DriverUserId.Value;

        // Step 3: Self-rating ya inconsistent booking reject
        if (riderId == driverId)
            return null;

        // Step 4: Sirf actual Rider/Driver rating access kar sakte
        bool isRider = userId == riderId;
        bool isDriver = userId == driverId;

        if (!isRider && !isDriver)
            return null;

        // Step 5: Kisko rate karna hai? Backend decide karega
        int reviewedUserId = isRider
            ? driverId
            : riderId;

        string reviewerRole = isRider
            ? "Rider"
            : "Driver";

        // Step 6: Reviewed user ka name lo
        string? reviewedName = await _db.Users
            .AsNoTracking()
            .Where(u => u.UserId == reviewedUserId)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync();

        // Step 7: Check karo pehle rating submit ho chuki?
        var existingRating = await _db.Ratings
            .AsNoTracking()
            .FirstOrDefaultAsync(r =>
                r.BookingId == bookingId &&
                r.ReviewerUserId == userId);

        bool alreadyRated = existingRating != null;

        // Step 8: Rider ki booking complete honi chahiye
        bool bookingCompleted = string.Equals(
            booking.BookingStatus,
            "Completed",
            StringComparison.OrdinalIgnoreCase);

        // Step 9: Driver apni journey finish kar chuka ho
        bool rideCompleted = string.Equals(
            ride.RideStatus,
            "Completed",
            StringComparison.OrdinalIgnoreCase);

        // Rider apne drop-off ke baad rate kar sakta hai
        // Driver apni overall ride completion ke baad rate karega
        bool completedForReviewer =
            bookingCompleted && (isRider || rideCompleted);

        bool canRate =
            completedForReviewer && !alreadyRated;

        // Step 10: Flutter ke liye unavailability reason
        string? reason = null;

        if (alreadyRated)
            reason = "AlreadyRated";
        else if (!bookingCompleted)
            reason = "BookingNotCompleted";
        else if (isDriver && !rideCompleted)
            reason = "RideNotCompleted";

        // Step 11: Saved rating ko response DTO mein convert karo
        MySubmittedRatingDto? myRating = null;

        if (existingRating != null)
        {
            // JSON feedback tags ko List mein convert karo
            var savedTags = string.IsNullOrWhiteSpace(
                existingRating.FeedbackTagsJson)
                ? new List<string>()
                : JsonSerializer.Deserialize<List<string>>(
                    existingRating.FeedbackTagsJson)
                    ?? new List<string>();

            myRating = new MySubmittedRatingDto
            {
                RatingId = existingRating.RatingId,
                Score = existingRating.Score ?? 0,
                ReviewText = existingRating.ReviewText,
                FeedbackTags = savedTags,
                CreatedAt = existingRating.CreatedAt
            };
        }

        // Step 12: Final status response
        return new RatingStatusDto
        {
            BookingId = bookingId,
            ReviewerRole = reviewerRole,
            ReviewedUserId = reviewedUserId,

            ReviewedUserName = string.IsNullOrWhiteSpace(
                reviewedName)
                ? (isRider ? "Driver" : "Rider")
                : reviewedName,

            CanRate = canRate,
            AlreadyRated = alreadyRated,
            UnavailableReason = reason,

            // Abhi Figma tags sirf Driver rating ke liye hain
            FeedbackOptions = isRider
                ? DriverFeedbackOptions.ToList()
                : new List<string>(),

            MyRating = myRating
        };
    }

    // ===========================================
    // 2. SUBMIT RIDE RATING
    // ===========================================

    public async Task<SubmitRatingResult> SubmitRatingAsync(
        int userId,
        int bookingId,
        SubmitRideRatingDto request)
    {
        // Step 1: Rating score validate karo
        if (request.Score < 1 || request.Score > 5)
        {
            return new SubmitRatingResult(
                SubmitRatingOutcome.InvalidFeedback);
        }

        // Step 2: Current user ki rating eligibility check karo
        var status = await GetMyRatingStatusAsync(
            userId,
            bookingId);

        if (status == null)
        {
            return new SubmitRatingResult(
                SubmitRatingOutcome.NotFound);
        }

        // Step 3: Ek booking par dobara rating nahi
        if (status.AlreadyRated)
        {
            return new SubmitRatingResult(
                SubmitRatingOutcome.AlreadyRated,
                status);
        }

        // Step 4: Incomplete booking/ride ko rate nahi kar sakte
        if (!status.CanRate)
        {
            return new SubmitRatingResult(
                SubmitRatingOutcome.NotEligible,
                status);
        }

        // Step 5: Optional comment validate karo
        string? comment = request.ReviewText?.Trim();

        if (comment?.Length > 1000)
        {
            return new SubmitRatingResult(
                SubmitRatingOutcome.InvalidFeedback);
        }

        // Step 6: Figma feedback tags validate karo
        var selectedTags = request.FeedbackTags
            ?? new List<string>();

        if (selectedTags.Count > 3 ||
            selectedTags.Any(string.IsNullOrWhiteSpace))
        {
            return new SubmitRatingResult(
                SubmitRatingOutcome.InvalidFeedback);
        }

        // Same tag multiple times allowed nahi
        var tags = selectedTags
            .Select(t => t.Trim())
            .ToList();

        if (tags.Distinct(
            StringComparer.OrdinalIgnoreCase).Count() != tags.Count)
        {
            return new SubmitRatingResult(
                SubmitRatingOutcome.InvalidFeedback);
        }

        // Rider Driver ko rate kar raha hai:
        // sirf Figma ke approved tags allow karo
        if (status.ReviewerRole == "Rider")
        {
            if (tags.Any(t => !DriverFeedbackOptions.Contains(
                t,
                StringComparer.OrdinalIgnoreCase)))
            {
                return new SubmitRatingResult(
                    SubmitRatingOutcome.InvalidFeedback);
            }

            // Tags ki capitalization consistent rakho
            tags = tags.Select(t =>
                DriverFeedbackOptions.First(option =>
                    string.Equals(
                        option,
                        t,
                        StringComparison.OrdinalIgnoreCase)))
                .ToList();
        }
        else
        {
            // Driver-to-Rider feedback chips abhi Figma mein
            // defined nahi; stars aur comment available hain
            if (tags.Count > 0)
            {
                return new SubmitRatingResult(
                    SubmitRatingOutcome.InvalidFeedback);
            }
        }

        // Step 7: Rating record create karo
        // ReviewedUserId frontend se nahi, booking se mila
        var rating = new Rating
        {
            BookingId = bookingId,
            ReviewerUserId = userId,
            ReviewedUserId = status.ReviewedUserId,
            Score = request.Score,
            ReviewText = string.IsNullOrWhiteSpace(comment)
                ? null
                : comment,

            FeedbackTagsJson = tags.Count == 0
                ? null
                : JsonSerializer.Serialize(tags),

            CreatedAt = DateTime.UtcNow
        };

        // Step 8: Database mein save karo
        _db.Ratings.Add(rating);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException sql &&
                  (sql.Number == 2601 || sql.Number == 2627))
        {
            // Agar two requests same time par aayen,
            // SQL unique index duplicate prevent karega
            return new SubmitRatingResult(
                SubmitRatingOutcome.AlreadyRated);
        }

        // Step 9: Newly saved read-only status return karo
        var updatedStatus = await GetMyRatingStatusAsync(
            userId,
            bookingId);

        return new SubmitRatingResult(
            SubmitRatingOutcome.Created,
            updatedStatus);
    }
}
