using fyp_Humrah.DTOs.Ratings;
using fyp_Humrah.Services.Common.Ratings;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace fyp_Humrah.Controllers;

[ApiController]
[Route("api/ratings")]
[Authorize(AuthenticationSchemes =
    JwtBearerDefaults.AuthenticationScheme)]
public class RideRatingsController : ControllerBase
{
    private readonly IRideRatingService _ratingService;

    public RideRatingsController(
        IRideRatingService ratingService)
    {
        _ratingService = ratingService;
    }

    // ===========================================
    // GET CURRENT USER'S RATING STATUS
    // ===========================================

    [HttpGet("bookings/{bookingId:int}/mine")]
    public async Task<IActionResult> GetMyRatingStatus(
        int bookingId)
    {
        // JWT se UserId retrieve karo
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        if (bookingId <= 0)
            return BadRequest("Invalid booking ID.");

        // Rating form ka current state retrieve karo
        var status = await _ratingService
            .GetMyRatingStatusAsync(userId, bookingId);

        if (status == null)
        {
            return NotFound(new
            {
                Message = "Booking not found."
            });
        }

        return Ok(status);
    }

    // ===========================================
    // POST SUBMIT RATING
    // ===========================================

    [HttpPost("bookings/{bookingId:int}")]
    public async Task<IActionResult> SubmitRating(
        int bookingId,
        [FromBody] SubmitRideRatingDto request)
    {
        // JWT se logged-in user identify karo
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        if (bookingId <= 0)
            return BadRequest("Invalid booking ID.");

        // Rider ya Driver rating submit karo
        var result = await _ratingService.SubmitRatingAsync(
            userId,
            bookingId,
            request);

        return result.Outcome switch
        {
            SubmitRatingOutcome.Created =>
                CreatedAtAction(
                    nameof(GetMyRatingStatus),
                    new { bookingId },
                    result.Data),

            SubmitRatingOutcome.NotFound =>
                NotFound(new
                {
                    Message = "Booking not found or access denied."
                }),

            SubmitRatingOutcome.AlreadyRated =>
                Conflict(new
                {
                    Message = "You have already rated this booking."
                }),

            SubmitRatingOutcome.NotEligible =>
                Conflict(new
                {
                    Message = "This ride is not completed for rating yet."
                }),

            SubmitRatingOutcome.InvalidFeedback =>
                BadRequest(new
                {
                    Message = "Invalid rating or feedback."
                }),

            _ => StatusCode(500)
        };
    }
}
