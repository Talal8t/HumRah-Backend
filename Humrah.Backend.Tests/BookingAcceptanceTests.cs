using System.Text.Json;
using fyp_Humrah.Data;
using fyp_Humrah.Models;
using fyp_Humrah.Services.Booking.BookingManagement;
using fyp_Humrah.Services.CostSharing.CostEstimation;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Humrah.Backend.Tests;

public sealed class BookingAcceptanceTests
{
    [Fact]
    public void ConfirmsOnlyThePersistedApprovedRoute()
    {
        var quote = new RideFareQuote("version", "route-a", 250m, 4m);
        var snapshot = JsonSerializer.Serialize(new { quote });

        Assert.True(BookingService.MatchesApprovedRoute(snapshot, "route-a"));
        Assert.False(BookingService.MatchesApprovedRoute(snapshot, "route-b"));
        Assert.False(BookingService.MatchesApprovedRoute("broken", "route-a"));
        Assert.False(BookingService.MatchesApprovedRoute(null, "route-a"));
    }

    [Fact]
    public void EfAssociatesTheBookingWithThePendingRequestAndExistingSeat()
    {
        var options = new DbContextOptionsBuilder<customDbContext>()
            .UseSqlServer("Server=localhost;Database=Unused;Integrated Security=true").Options;
        using var db = new customDbContext(options);
        var pending = new RideRequest { RequestId = 5, RideShareId = 4, RiderUserId = 3 };
        var seat = new RideSeat { RideSeatId = 2, RideShareId = 4, SeatNumber = 1 };
        db.AttachRange(pending, seat);
        var booking = new RideBooking { RideRequest = pending, RideShareId = 4, RiderUserId = 3 };
        db.Add(booking);
        seat.RideBooking = booking;
        var stop = new Stopover { RideShareId = 4, RideBooking = booking };
        db.Add(stop);
        db.ChangeTracker.DetectChanges();

        Assert.Equal(5, booking.RequestId);
        Assert.Contains(seat, booking.RideSeats);
        Assert.Contains(stop, booking.Stopovers);
        Assert.Equal(EntityState.Modified, db.Entry(seat).State);
        Assert.Equal(EntityState.Added, db.Entry(booking).State);
    }
}
