
using fyp_Humrah.Data;
using fyp_Humrah.DTOs.ProfileActivity;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Services.ProfileActivity;

public class ProfileActivityService : IProfileActivityService
{
    private readonly customDbContext _db;

    public ProfileActivityService(customDbContext db)
    {
        _db = db;
    }

    // ==========================================
    // 1. RIDER ACTIVITY
    // ==========================================

    public async Task<ActivityOverviewDto?> GetRiderActivityAsync(
        int userId)
    {
        // 1. Logged-in user exist karta hai?
        bool userExists = await _db.Users
            .AnyAsync(u => u.UserId == userId);

        if (!userExists)
            return null;

        // 2. Rider bookings ko rides ke saath join karo
        var bookings =
            from booking in _db.RideBookings.AsNoTracking()
            join ride in _db.RideShares.AsNoTracking()
                on booking.RideShareId equals (int?)ride.RideShareId
            where booking.RiderUserId == userId
            select new { booking, ride };

        // 3. Total booked rides count karo
        int totalRides = await bookings.CountAsync();

        // 4. Completed bookings count karo
        int completedRides = await bookings.CountAsync(x =>
            x.booking.BookingStatus == "Completed");

        // 5. Latest 50 rides ki history
        var history = await bookings
            .OrderByDescending(x => x.ride.DepartureTime)
            .ThenByDescending(x => x.booking.BookingId)
            .Take(50)
            .Select(x => new RideHistoryItemDto
            {
                RideShareId = x.ride.RideShareId,
                BookingId = x.booking.BookingId,
                Origin = x.ride.Origin,
                Destination = x.ride.Destination,
                DepartureTime = x.ride.DepartureTime,
                Status = x.booking.BookingStatus
            })
            .ToListAsync();

        // 6. Sirf Rider role mein received ratings lo
        var ratingData = await GetReceivedRatingsAsync(
            userId, false);

        // 7. Flutter ke liye final response
        return new ActivityOverviewDto
        {
            Role = "Rider",
            TotalRides = totalRides,
            CompletedRides = completedRides,
            History = history,
            RatingCount = ratingData.Count,
            AverageRating = ratingData.Average,
            ReceivedRatings = ratingData.Items
        };
    }

    // ==========================================
    // 2. DRIVER ACTIVITY
    // ==========================================

    public async Task<ActivityOverviewDto?> GetDriverActivityAsync(
        int userId)
    {
        // 1. Logged-in user check karo
        bool userExists = await _db.Users
            .AnyAsync(u => u.UserId == userId);

        if (!userExists)
            return null;

        // 2. Sirf user ki offered rides retrieve karo
        var rides = _db.RideShares
            .AsNoTracking()
            .Where(r => r.DriverUserId == userId);

        // 3. Total ride records count karo
        int totalRides = await rides.CountAsync();

        // 4. Completed driver rides count karo
        int completedRides = await rides.CountAsync(r =>
            r.RideStatus == "Completed");

        // 5. Latest 50 rides ki history
        var history = await rides
            .OrderByDescending(r => r.DepartureTime)
            .ThenByDescending(r => r.RideShareId)
            .Take(50)
            .Select(r => new RideHistoryItemDto
            {
                RideShareId = r.RideShareId,
                BookingId = null,
                Origin = r.Origin,
                Destination = r.Destination,
                DepartureTime = r.DepartureTime,
                Status = r.RideStatus
            })
            .ToListAsync();

        // 6. Sirf Driver role mein received ratings
        var ratingData = await GetReceivedRatingsAsync(
            userId, true);

        // 7. Final driver response
        return new ActivityOverviewDto
        {
            Role = "Driver",
            TotalRides = totalRides,
            CompletedRides = completedRides,
            History = history,
            RatingCount = ratingData.Count,
            AverageRating = ratingData.Average,
            ReceivedRatings = ratingData.Items
        };
    }

    // ==========================================
    // 3. SHARED RECEIVED RATINGS LOGIC
    // ==========================================

    private async Task<(
        int Count,
        double? Average,
        List<ReceivedRatingDto> Items)>
        GetReceivedRatingsAsync(int userId, bool asDriver)
    {
        // 1. Rating ko booking aur ride se link karo
        var ratings =
            from rating in _db.Ratings.AsNoTracking()
            join booking in _db.RideBookings.AsNoTracking()
                on rating.BookingId equals (int?)booking.BookingId
            join ride in _db.RideShares.AsNoTracking()
                on booking.RideShareId equals (int?)ride.RideShareId
            where rating.ReviewedUserId == userId
                  && rating.Score >= 1
                  && rating.Score <= 5
            select new { rating, booking, ride };

        // 2. Rider aur Driver ratings separate karo
        if (asDriver)
        {
            ratings = ratings.Where(x =>
                x.ride.DriverUserId == userId);
        }
        else
        {
            ratings = ratings.Where(x =>
                x.booking.RiderUserId == userId);
        }

        // 3. Total valid ratings count karo
        int count = await ratings.CountAsync();

        // 4. Average rating calculate karo
        double? average = await ratings
            .AverageAsync(x => (double?)x.rating.Score);

        // 5. Latest 20 received reviews retrieve karo
        var items = await ratings
            .OrderByDescending(x => x.rating.CreatedAt)
            .ThenByDescending(x => x.rating.RatingId)
            .Take(20)
            .Select(x => new ReceivedRatingDto
            {
                RatingId = x.rating.RatingId,
                BookingId = x.rating.BookingId,
                Score = x.rating.Score,
                ReviewText = x.rating.ReviewText,
                CreatedAt = x.rating.CreatedAt
            })
            .ToListAsync();

        // 6. Average ko one decimal place tak round karo
        if (average.HasValue)
            average = Math.Round(average.Value, 1);

        return (count, average, items);
    }
}
