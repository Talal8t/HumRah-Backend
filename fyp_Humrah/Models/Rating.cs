using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class Rating
{
    public int RatingId { get; set; }

    public int? BookingId { get; set; }

    public int? ReviewerUserId { get; set; }

    public int? ReviewedUserId { get; set; }

    public int? Score { get; set; }

    public string? ReviewText { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual RideBooking? Booking { get; set; }

    public virtual User? ReviewedUser { get; set; }

    public virtual User? ReviewerUser { get; set; }
    public string? FeedbackTagsJson { get; set; }
}
