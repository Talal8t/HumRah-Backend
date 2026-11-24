using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using fyp_Humrah.Controllers;
using fyp_Humrah.DTOs.Rides;
using fyp_Humrah.Services.Booking.RideRequest;
using fyp_Humrah.Services.RideManagement.DriverRide;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using fyp_Humrah.Services.CostSharing.CostAllocation;
using fyp_Humrah.Services.CostSharing.CostFinalization;
using fyp_Humrah.Services.Common.RideTracking;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using fyp_Humrah.Services.ProfileActivity;
using fyp_Humrah.Services.Common.Ratings;
using fyp_Humrah.Services.RideManagement.RideLifecycle;
using System.Data.Common;
using System.Text.Json;
using fyp_Humrah.Data;
using fyp_Humrah.DTOs.Routing;
using fyp_Humrah.Models;
using fyp_Humrah.Services.Booking.BookingManagement;
using fyp_Humrah.Services.Booking.SeatAllocation;
using fyp_Humrah.Services.CostSharing.CostEstimation;
using fyp_Humrah.Services.Matching.RouteMatching;
using fyp_Humrah.Services.Routing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace Humrah.Backend.Tests;

public sealed class SqlBookingAcceptanceTests
{
    [BookingSqlFact]
    public async Task PersistsBookingAndReturnsSameBookingOnRepeat()
    {
        await using var fixture = await Fixture.CreateAsync();
        var result = await fixture.AcceptAsync(0);
        Assert.Equal(201, result.Status);
        var repeated = await fixture.AcceptAsync(0);
        Assert.Equal(200, repeated.Status);
        Assert.Equal(result.Booking!.BookingId, repeated.Booking!.BookingId);
        Assert.Equal(120m, result.Booking.LockedFare);
        Assert.Equal(new[] { 1 }, result.Booking.SeatNumbers);
        await fixture.AssertCommittedAsync(result.Booking.RequestId, result.Booking.BookingId);
    }

    [BookingSqlFact]
    public async Task OnlyOneConcurrentRequestGetsTheLastSeat()
    {
        await using var fixture = await Fixture.CreateAsync();
        var barrier = new SynchronizeRideClaim();
        var results = await Task.WhenAll(fixture.AcceptAsync(0, interceptor: barrier), fixture.AcceptAsync(1, interceptor: barrier));
        Assert.Equal(2, barrier.Arrivals);
        var success = Assert.Single(results, result => result.Status == 201);
        Assert.Single(results, result => result.Status == 409);
        await fixture.AssertCommittedAsync(success.Booking!.RequestId, success.Booking.BookingId);
    }

    [BookingSqlFact]
    public async Task RollsBackAllChangesWhenARequiredWriteFails()
    {
        await using var fixture = await Fixture.CreateAsync();
        var failure = new FailEventWrite();
        await Assert.ThrowsAsync<DbUpdateException>(() => fixture.AcceptAsync(0, interceptor: failure));
        Assert.True(failure.PreviousWrites > 0);
        await using var db = fixture.Open();
        Assert.Empty(await db.RideBookings.Where(row => row.RideShareId == fixture.RideId).ToListAsync());
        Assert.Empty(await db.Stopovers.Where(row => row.RideShareId == fixture.RideId).ToListAsync());
        Assert.Empty(await db.RideEvents.Where(row => row.RideShareId == fixture.RideId).ToListAsync());
        Assert.Null((await db.RideSeats.SingleAsync(row => row.RideShareId == fixture.RideId)).BookingId);
        Assert.Equal("Pending", (await db.RideRequests.FindAsync(fixture.RequestIds[0]))!.RequestStatus);
        var cost = await db.RideCostCalculations.SingleAsync(row => row.RequestId == fixture.RequestIds[0]);
        Assert.Equal("RiderApproved", cost.CalculationStatus);
        Assert.Null(cost.LockedAmount);
        Assert.Equal(fixture.OriginalVersion, (await db.RideShares.FindAsync(fixture.RideId))!.RowVersion);
    }

    [BookingSqlFact]
    public async Task CancellationReleasesSeatAndStopsAndIsIdempotent()
    {
        await using var fixture = await Fixture.CreateAsync();
        var accepted = (await fixture.AcceptAsync(0)).Booking!;
        Assert.Equal(404, (await fixture.CancelAsync(accepted.BookingId, 2)).Status);
        Assert.Equal(200, (await fixture.CancelAsync(accepted.BookingId, 1)).Status);
        Assert.Equal(200, (await fixture.CancelAsync(accepted.BookingId, 0)).Status);

        await using (var db = fixture.Open())
        {
            Assert.Equal("Cancelled", (await db.RideBookings.FindAsync(accepted.BookingId))!.BookingStatus);
            Assert.Equal("Cancelled", (await db.RideRequests.FindAsync(accepted.RequestId))!.RequestStatus);
            Assert.Empty(await db.Stopovers.Where(stop => stop.RideShareId == fixture.RideId).ToListAsync());
            var seat = await db.RideSeats.SingleAsync(row => row.RideShareId == fixture.RideId);
            Assert.Equal(1, seat.SeatNumber);
            Assert.Null(seat.BookingId);
            var cost = await db.RideCostCalculations.SingleAsync(row => row.RequestId == accepted.RequestId);
            Assert.Equal("Cancelled", cost.CalculationStatus);
            Assert.Equal(120m, cost.LockedAmount);
            Assert.Equal(0m, cost.CurrentAmount);
            Assert.Equal(1, await db.RideEvents.CountAsync(row => row.RideShareId == fixture.RideId &&
                row.EventType == "BookingCancelled"));
        }

        Assert.Equal(201, (await fixture.AcceptAsync(1)).Status);
    }

    [BookingSqlFact]
    public async Task FailedCancellationRollsBackReleasedSeatsAndStops()
    {
        await using var fixture = await Fixture.CreateAsync();
        var accepted = (await fixture.AcceptAsync(0)).Booking!;
        await Assert.ThrowsAsync<DbUpdateException>(() => fixture.CancelAsync(accepted.BookingId, 0, new FailEventWrite()));
        await fixture.AssertCommittedAsync(accepted.RequestId, accepted.BookingId);
    }

    [BookingSqlFact]
    public async Task PendingRequestClosesOnlyForAuthorizedActors()
    {
        await using var fixture = await Fixture.CreateAsync();
        Assert.Equal(404, (await fixture.CloseRequestAsync(0, 2, true)).Status);
        Assert.Equal(404, (await fixture.CloseRequestAsync(1, 1, false)).Status);
        Assert.Equal("Withdrawn", (await fixture.CloseRequestAsync(0, 1, true)).Request!.Status);
        Assert.Equal("Withdrawn", (await fixture.CloseRequestAsync(0, 1, true)).Request!.Status);
        Assert.Equal("Rejected", (await fixture.CloseRequestAsync(1, 0, false)).Request!.Status);
        Assert.Equal(409, (await fixture.CloseRequestAsync(1, 2, true)).Status);
        await using var db = fixture.Open();
        Assert.Null((await db.RideSeats.SingleAsync(seat => seat.RideShareId == fixture.RideId)).BookingId);
        Assert.Equal(2, await db.RideEvents.CountAsync(row => row.RideShareId == fixture.RideId));
    }

    [BookingSqlFact]
    public async Task LifecycleEnforcesOwnershipAndOrderAndKeepsRiderCompletionSeparate()
    {
        await using var fixture = await Fixture.CreateAsync(seatCount: 2);
        var first = (await fixture.AcceptAsync(0)).Booking!;
        var second = (await fixture.AcceptAsync(1)).Booking!;
        Assert.Equal(404, (await fixture.LifecycleAsync(RideLifecycleAction.Start, actor: 1)).Status);
        Assert.Equal(409, (await fixture.LifecycleAsync(RideLifecycleAction.Start)).Status);
        Assert.Equal(409, (await fixture.LifecycleAsync(RideLifecycleAction.Arrive, first.BookingId)).Status);
        await fixture.SetDepartureDueAsync();

        var start = await fixture.LifecycleAsync(RideLifecycleAction.Start);
        Assert.Equal("InProgress", start.Transition!.RideStatus);
        Assert.Equal(start.Transition, (await fixture.LifecycleAsync(RideLifecycleAction.Start)).Transition);
        Assert.Equal(409, (await fixture.CancelAsync(first.BookingId, 1)).Status);
        Assert.Equal(404, (await fixture.LifecycleAsync(RideLifecycleAction.Arrive, int.MaxValue)).Status);
        Assert.Equal(404, (await fixture.LifecycleAsync(RideLifecycleAction.Board, first.BookingId, actor: 1)).Status);
        Assert.Equal(409, (await fixture.LifecycleAsync(RideLifecycleAction.Board, first.BookingId)).Status);
        Assert.Equal(409, (await fixture.LifecycleAsync(RideLifecycleAction.Dropoff, first.BookingId)).Status);

        var arrived = (await fixture.LifecycleAsync(RideLifecycleAction.Arrive, first.BookingId)).Transition!;
        Assert.Equal("PickupArrived", arrived.BookingStatus);
        Assert.Equal(arrived, (await fixture.LifecycleAsync(RideLifecycleAction.Arrive, first.BookingId)).Transition);
        var boarded = (await fixture.LifecycleAsync(RideLifecycleAction.Board, first.BookingId)).Transition!;
        Assert.Equal("Onboard", boarded.BookingStatus);
        Assert.Equal(boarded, (await fixture.LifecycleAsync(RideLifecycleAction.Board, first.BookingId)).Transition);
        var dropped = (await fixture.LifecycleAsync(RideLifecycleAction.Dropoff, first.BookingId)).Transition!;
        Assert.Equal("Completed", dropped.BookingStatus);
        Assert.Equal("InProgress", dropped.RideStatus);
        Assert.Equal(dropped, (await fixture.LifecycleAsync(RideLifecycleAction.Dropoff, first.BookingId)).Transition);
        Assert.Equal(409, (await fixture.LifecycleAsync(RideLifecycleAction.Complete)).Status);

        await using (var db = fixture.Open())
        {
            var untouched = await db.RideBookings.FindAsync(second.BookingId);
            Assert.Equal("Confirmed", untouched!.BookingStatus);
            Assert.Null(untouched.PickupTime);
            var activity = new ProfileActivityService(db);
            Assert.Equal(1, (await activity.GetRiderActivityAsync(fixture.UserId(1)))!.CompletedRides);
            Assert.Equal(0, (await activity.GetDriverActivityAsync(fixture.UserId(0)))!.CompletedRides);
            var ratings = new RideRatingService(db);
            Assert.True((await ratings.GetMyRatingStatusAsync(fixture.UserId(1), first.BookingId))!.CanRate);
            Assert.False((await ratings.GetMyRatingStatusAsync(fixture.UserId(0), first.BookingId))!.CanRate);
        }

        foreach (var action in new[] { RideLifecycleAction.Arrive, RideLifecycleAction.Board, RideLifecycleAction.Dropoff })
            Assert.Equal(200, (await fixture.LifecycleAsync(action, second.BookingId)).Status);
        var complete = (await fixture.LifecycleAsync(RideLifecycleAction.Complete)).Transition!;
        Assert.Equal("Completed", complete.RideStatus);
        Assert.Equal(complete, (await fixture.LifecycleAsync(RideLifecycleAction.Complete)).Transition);

        await using var inspection = fixture.Open();
        var booking = (await inspection.RideBookings.FindAsync(first.BookingId))!;
        Assert.Equal(boarded.OccurredAt.UtcDateTime, booking.PickupTime);
        Assert.Equal(dropped.OccurredAt.UtcDateTime, booking.DropoffTime);
        Assert.Equal(2, await inspection.RideSeats.CountAsync(seat => seat.RideShareId == fixture.RideId && seat.BookingId != null));
        Assert.Equal(10, await inspection.RideEvents.CountAsync(entry => entry.RideShareId == fixture.RideId));
        Assert.Equal(120m, (await inspection.RideCostCalculations.SingleAsync(fare => fare.RequestId == first.RequestId)).LockedAmount);
        var afterActivity = new ProfileActivityService(inspection);
        Assert.Equal(1, (await afterActivity.GetDriverActivityAsync(fixture.UserId(0)))!.CompletedRides);
        var afterRatings = new RideRatingService(inspection);
        Assert.True((await afterRatings.GetMyRatingStatusAsync(fixture.UserId(0), first.BookingId))!.CanRate);
        Assert.Null(await afterRatings.GetMyRatingStatusAsync(fixture.UserId(2), first.BookingId));
    }

    [BookingSqlFact]
    public async Task LifecycleRejectsCorruptItineraryAndRollsBackFailedEvents()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.SetDepartureDueAsync(invalidateGeometry: true);
        Assert.Equal("ride_itinerary_invalid", (await fixture.LifecycleAsync(RideLifecycleAction.Start)).Error);
        await fixture.SetDepartureDueAsync();
        await Assert.ThrowsAsync<DbUpdateException>(() =>
            fixture.LifecycleAsync(RideLifecycleAction.Start, interceptor: new FailEventWrite()));

        await using var db = fixture.Open();
        Assert.Equal("Published", (await db.RideShares.FindAsync(fixture.RideId))!.RideStatus);
        Assert.Empty(await db.RideEvents.Where(entry => entry.RideShareId == fixture.RideId).ToListAsync());
    }

    [BookingSqlFact]
    public async Task TrackingPersistsOneFixAndRestrictsBookingAccessAndEta()
    {
        await using var fixture = await Fixture.CreateAsync();
        var booking = (await fixture.AcceptAsync(0)).Booking!;
        var old = new DriverLocationInput(33.5, 73.01, 10, DateTimeOffset.UtcNow.AddSeconds(-60));
        Assert.Equal(409, (await fixture.TrackAsync(old)).Status);
        await fixture.SetDepartureDueAsync();
        Assert.Equal(200, (await fixture.LifecycleAsync(RideLifecycleAction.Start)).Status);
        Assert.Equal(404, (await fixture.TrackAsync(old, 1)).Status);
        Assert.Equal(200, (await fixture.TrackAsync(old)).Status);
        await using var db = fixture.Open();
        var settings = Options.Create(new TrackingOptions());
        var tracking = new RideTrackingService(db, new RouteProgressService(), settings);
        Assert.True((await tracking.ReadAsync(booking.BookingId, true, fixture.UserId(1), default)).Value!.Location!.IsStale);
        Assert.Equal(404, (await tracking.ReadAsync(booking.BookingId, true, fixture.UserId(2), default)).Status);
        Assert.Equal(404, (await tracking.ReadAsync(fixture.RideId, false, fixture.UserId(1), default)).Status);

        var fresh = old with { CapturedAt = DateTimeOffset.UtcNow };
        var duplicates = await Task.WhenAll(fixture.TrackAsync(fresh), fixture.TrackAsync(fresh));
        Assert.All(duplicates, result => Assert.Equal(200, result.Status));
        Assert.Equal(409, (await fixture.TrackAsync(old)).Status);
        Assert.Equal(422, (await fixture.TrackAsync(fresh with {
            Latitude = 34, CapturedAt = fresh.CapturedAt!.Value.AddSeconds(1) })).Status);
        Assert.Equal(1, await db.RideLiveStatuses.CountAsync(row => row.RideShareId == fixture.RideId));

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var provider = new FixtureRouting();
        var eta = new EtaService(tracking, provider, cache, settings);
        var estimate = (await eta.GetAsync(booking.BookingId, fixture.UserId(1), default)).Value!;
        Assert.Equal("RoadEstimate", estimate.Confidence);
        Assert.True(estimate.PickupEta < estimate.DropoffEta);
        Assert.NotNull(estimate.Tracking.ProgressFraction);
        await eta.GetAsync(booking.BookingId, fixture.UserId(0), default);
        Assert.Equal(1, provider.Calls);

        using var timeoutCache = new MemoryCache(new MemoryCacheOptions());
        var unavailable = new EtaService(tracking, new FixtureRouting { Error = RoutePreviewError.Timeout }, timeoutCache, settings);
        var timeout = (await unavailable.GetAsync(booking.BookingId, fixture.UserId(1), default)).Value!;
        Assert.Equal("routing_timeout", timeout.UnavailableReason);
        Assert.Null(timeout.RemainingJourneySeconds);
        using var noRouteCache = new MemoryCache(new MemoryCacheOptions());
        var noRoute = new EtaService(tracking, new FixtureRouting { Error = RoutePreviewError.NoRoute }, noRouteCache, settings);
        Assert.Equal("no_road_route", (await noRoute.GetAsync(booking.BookingId, fixture.UserId(1), default)).Value!.UnavailableReason);

        Assert.Equal(200, (await fixture.LifecycleAsync(RideLifecycleAction.Arrive, booking.BookingId)).Status);
        var refreshed = (await eta.GetAsync(booking.BookingId, fixture.UserId(1), default)).Value!;
        Assert.Null(refreshed.PickupEta);
        Assert.NotNull(refreshed.DropoffEta);
        Assert.Equal(2, provider.Calls);
        foreach (var step in new[] { RideLifecycleAction.Board, RideLifecycleAction.Dropoff })
            Assert.Equal(200, (await fixture.LifecycleAsync(step, booking.BookingId)).Status);
        Assert.Equal(404, (await tracking.ReadAsync(booking.BookingId, true, fixture.UserId(1), default)).Status);
        Assert.Equal(200, (await fixture.LifecycleAsync(RideLifecycleAction.Complete)).Status);
        Assert.Equal(409, (await fixture.TrackAsync(fresh)).Status);
        Assert.Equal(404, (await tracking.ReadAsync(fixture.RideId, false, fixture.UserId(0), default)).Status);
        Assert.NotNull((await db.RideLiveStatuses.SingleAsync(row => row.RideShareId == fixture.RideId)).TrackingEndedAt);
    }

    [BookingSqlFact]
    public async Task CancelledRiderCannotTrackAndFailedGpsInsertRollsBackClaim()
    {
        await using var fixture = await Fixture.CreateAsync();
        var booking = (await fixture.AcceptAsync(0)).Booking!;
        Assert.Equal(200, (await fixture.CancelAsync(booking.BookingId, 1)).Status);
        await fixture.SetDepartureDueAsync();
        Assert.Equal(200, (await fixture.LifecycleAsync(RideLifecycleAction.Start)).Status);

        await using var db = fixture.Open();
        var options = Options.Create(new TrackingOptions());
        var tracking = new RideTrackingService(db, new RouteProgressService(), options);
        var version = await db.RideShares.Where(ride => ride.RideShareId == fixture.RideId)
            .Select(ride => ride.RowVersion).SingleAsync();
        var fix = new DriverLocationInput(33.5, 73.01, 10, DateTimeOffset.UtcNow);
        await Assert.ThrowsAsync<DbUpdateException>(() => fixture.TrackAsync(fix, interceptor: new FailGpsWrite()));
        Assert.False(await db.RideLiveStatuses.AnyAsync(row => row.RideShareId == fixture.RideId));
        Assert.Equal(version, await db.RideShares.Where(ride => ride.RideShareId == fixture.RideId)
            .Select(ride => ride.RowVersion).SingleAsync());
        Assert.Equal(200, (await fixture.TrackAsync(fix)).Status);
        Assert.Equal(404, (await tracking.ReadAsync(booking.BookingId, true, fixture.UserId(1), default)).Status);
        Assert.Equal(404, (await tracking.ReadAsync(booking.BookingId, true, fixture.UserId(0), default)).Status);
    }

    private sealed class FailGpsWrite : DbCommandInterceptor
    {
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("INSERT INTO [RideLiveStatus]", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Injected GPS insert failure.");
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }

    [BookingSqlFact]
    public async Task SettlesRiderIndividuallyAndReconcilesCompletedJourney()
    {
        await using var fixture = await Fixture.CreateAsync(seatCount: 2);
        var first = (await fixture.AcceptAsync(0)).Booking!;
        var second = (await fixture.AcceptAsync(1)).Booking!;
        Assert.Equal(404, (await fixture.SettleAsync(first.BookingId, 2)).Status);
        Assert.Equal(409, (await fixture.SettleAsync(first.BookingId, 1)).Status);
        Assert.Equal(409, (await fixture.SettleAsync(null, 0)).Status);
        await fixture.SetDepartureDueAsync();
        await fixture.LifecycleAsync(RideLifecycleAction.Start);
        foreach (var step in new[] { RideLifecycleAction.Arrive, RideLifecycleAction.Board, RideLifecycleAction.Dropoff })
            await fixture.LifecycleAsync(step, first.BookingId);

        var simultaneous = await Task.WhenAll(fixture.SettleAsync(first.BookingId, 1),
            fixture.SettleAsync(first.BookingId, 0));
        Assert.All(simultaneous, result => Assert.Equal(200, result.Status));
        var rider = simultaneous[0].Settlement!;
        Assert.Equal(rider.CalculatedAt, simultaneous[1].Settlement!.CalculatedAt);
        Assert.Equal(120m, rider.FinalAmount);
        Assert.Equal(120m, rider.Locked);
        Assert.Equal(2, rider.Segments!.Count);
        Assert.Equal(409, (await fixture.SettleAsync(null, 0)).Status);

        foreach (var step in new[] { RideLifecycleAction.Arrive, RideLifecycleAction.Board, RideLifecycleAction.Dropoff })
            await fixture.LifecycleAsync(step, second.BookingId);
        await fixture.LifecycleAsync(RideLifecycleAction.Complete);
        Assert.Equal(404, (await fixture.SettleAsync(null, 1)).Status);
        var overall = (await fixture.SettleAsync(null, 0)).Settlement!;
        Assert.Equal(1000m, overall.EligibleJourneyCost);
        Assert.Equal(240m, overall.RiderTotal);
        Assert.Equal(760m, overall.DriverResidual);
        Assert.Equal(overall.CalculatedAt, (await fixture.SettleAsync(null, 0)).Settlement!.CalculatedAt);
        await using var db = fixture.Open();
        Assert.Equal(2, await db.RideEvents.CountAsync(row => row.RideShareId == fixture.RideId && row.EventType == "RiderCostFinalized"));
        Assert.Equal(1, await db.RideEvents.CountAsync(row => row.RideShareId == fixture.RideId && row.EventType == "RideCostsFinalized"));
        var cost = await db.RideCostCalculations.SingleAsync(row => row.RequestId == first.RequestId);
        Assert.Contains("quote", cost.SegmentBreakdownJson);
        Assert.Equal(120m, cost.LockedAmount);
        Assert.Equal("Finalized", cost.CalculationStatus);
    }

    [BookingSqlFact]
    public async Task ExcludesCancelledRiderAndRejectsMissingFareThenRollsBackWriteFailure()
    {
        await using var fixture = await Fixture.CreateAsync(seatCount: 2);
        var active = (await fixture.AcceptAsync(0)).Booking!;
        var cancelled = (await fixture.AcceptAsync(1)).Booking!;
        Assert.Equal(200, (await fixture.CancelAsync(cancelled.BookingId, 2)).Status);
        await fixture.SetDepartureDueAsync();
        await fixture.LifecycleAsync(RideLifecycleAction.Start);
        foreach (var step in new[] { RideLifecycleAction.Arrive, RideLifecycleAction.Board, RideLifecycleAction.Dropoff })
            await fixture.LifecycleAsync(step, active.BookingId);
        await fixture.LifecycleAsync(RideLifecycleAction.Complete);
        Assert.Equal(409, (await fixture.SettleAsync(cancelled.BookingId, 2)).Status);
        await using (var db = fixture.Open())
        {
            await db.RideCostCalculations.Where(cost => cost.RequestId == active.RequestId)
                .ExecuteUpdateAsync(change => change.SetProperty(cost => cost.LockedAmount, (decimal?)null));
        }
        Assert.Equal(409, (await fixture.SettleAsync(null, 0)).Status);
        await using (var db = fixture.Open())
        {
            await db.RideCostCalculations.Where(cost => cost.RequestId == active.RequestId)
                .ExecuteUpdateAsync(change => change.SetProperty(cost => cost.LockedAmount, 120m));
        }

        await using (var db = fixture.Open())
        {
            var cost = await db.RideCostCalculations.SingleAsync(row => row.RequestId == active.RequestId);
            var original = cost.SegmentBreakdownJson;
            cost.SegmentBreakdownJson = "{";
            await db.SaveChangesAsync();
            Assert.Equal(409, (await fixture.SettleAsync(null, 0)).Status);
            cost.SegmentBreakdownJson = original;
            await db.SaveChangesAsync();
        }

        await Assert.ThrowsAsync<DbUpdateException>(() => fixture.SettleAsync(null, 0, new FailEventWrite()));
        await using (var db = fixture.Open())
        {
            Assert.Null((await db.RideCostCalculations.SingleAsync(cost => cost.RequestId == active.RequestId)).FinalAmount);
            Assert.False(await db.RideEvents.AnyAsync(row => row.RideShareId == fixture.RideId && row.EventType == "RideCostsFinalized"));
        }
        var overall = (await fixture.SettleAsync(null, 0)).Settlement!;
        Assert.Equal(120m, overall.RiderTotal);
        Assert.Equal(880m, overall.DriverResidual);
    }

    [BookingSqlFact]
    public async Task TwoAccountHttpFlowPublishesBooksCompletesAndSettles()
    {
        await using var fixture = await Fixture.CreateAsync(seedWorkflow: false);
        var key = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32));
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddControllers().AddApplicationPart(typeof(FareSettlementController).Assembly);
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                IssuerSigningKey = key, ValidateIssuerSigningKey = true,
                ValidIssuer = "settlement-tests", ValidAudience = "settlement-tests"
            };
        });
        builder.Services.AddScoped(_ => fixture.Open());
        builder.Services.AddScoped<IRoutingService, FixtureRouting>();
        builder.Services.AddScoped<IDriverRideService, DriverRideService>();
        builder.Services.AddScoped<IRideRequestService, RideRequestService>();
        builder.Services.AddScoped<IBookingService, BookingService>();
        builder.Services.AddScoped<IRideLifecycleService, RideLifecycleService>();
        builder.Services.AddScoped<ICostFinalizationService, CostFinalizationService>();
        builder.Services.AddSingleton<ISeatAllocationService, SeatAllocationService>();
        builder.Services.AddSingleton<ICostAllocationService, CostAllocationService>();
        builder.Services.AddSingleton<IRouteMatchingService, RouteMatchingService>();
        builder.Services.AddScoped<RequestItineraryPreviewService>();
        builder.Services.AddScoped<RideQuoteService>();
        builder.Services.AddScoped<BookingItineraryService>();
        builder.Services.AddScoped<fyp_Humrah.Services.ProfileActivity.IProfileActivityService, ProfileActivityService>();

        await using var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        await app.StartAsync();
        using var driver = app.GetTestClient();
        using var rider = app.GetTestClient();
        SetJwt(driver, fixture.UserId(0), key);
        SetJwt(rider, fixture.UserId(1), key);

        var published = await Post<PublishedRideDto>(driver, "/api/driver/rides", HttpStatusCode.Created,
            new PublishRideRequest(fixture.VehicleId, new(fixture.Marker, new(33.5, 73)),
                new("Destination", new(33.5, 73.1)), [], FixtureRouting.RouteId,
                DateTimeOffset.UtcNow.AddHours(1), [1], 1000m));
        fixture.SetRideId(published.RideId);
        var path = $"/api/rides/{published.RideId}/requests";
        var request = await Post<RideRequestDto>(rider, path, HttpStatusCode.Created,
            new JoinRideRequest(new("Pickup", new(33.5, 73.04)), new("Drop-off", new(33.5, 73.09))));
        var farePath = $"{path}/{request.RequestId}/fare-quote";
        var quote = await Post<RideFareQuote>(rider, farePath, HttpStatusCode.OK);
        Assert.Equal(250m, quote.Amount);
        using var approval = await rider.PostAsJsonAsync(farePath + "/approve",
            new RideFareApproval(quote.RideVersion, quote.RouteId, quote.Amount));
        Assert.Equal(HttpStatusCode.Created, approval.StatusCode);
        var accepted = await Post<AcceptedBooking>(driver, $"{path}/{request.RequestId}/accept", HttpStatusCode.Created);
        Assert.Equal(250m, accepted.LockedFare);
        var fare = await rider.GetFromJsonAsync<FareSettlement>($"/api/bookings/{accepted.BookingId}/settlement");
        Assert.Equal(250m, fare!.Locked);
        Assert.Null(fare.FinalAmount);

        await fixture.SetDepartureDueAsync();
        var lifecycle = $"/api/driver/rides/{published.RideId}";
        await Post<RideLifecycleTransition>(driver, lifecycle + "/start", HttpStatusCode.OK);
        foreach (var step in new[] { "arrive", "board", "dropoff" })
            await Post<RideLifecycleTransition>(driver, $"{lifecycle}/bookings/{accepted.BookingId}/{step}", HttpStatusCode.OK);

        var settled = await Post<FareSettlement>(rider, $"/api/bookings/{accepted.BookingId}/settlement", HttpStatusCode.OK);
        Assert.Equal(250m, settled.FinalAmount);
        await Post<RideLifecycleTransition>(driver, lifecycle + "/complete", HttpStatusCode.OK);
        var overall = await Post<FareSettlement>(driver, lifecycle + "/settlement", HttpStatusCode.OK);
        Assert.Equal(750m, overall.DriverResidual);
        var activity = await driver.GetFromJsonAsync<fyp_Humrah.DTOs.ProfileActivity.ActivityOverviewDto>("/api/profile/driver/activity");
        Assert.Equal(1, activity!.CompletedRides);
    }

    private static void SetJwt(HttpClient client, int actor, SymmetricSecurityKey key)
    {
        var token = new JwtSecurityToken("settlement-tests", "settlement-tests",
            [new Claim("sub", actor.ToString(System.Globalization.CultureInfo.InvariantCulture))],
            expires: DateTime.UtcNow.AddMinutes(5), signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
    }

    private static async Task<T> Post<T>(HttpClient client, string path, HttpStatusCode expected, object? body = null)
    {
        using var response = body is null ? await client.PostAsync(path, null) : await client.PostAsJsonAsync(path, body);
        Assert.True(response.StatusCode == expected, $"{path}: {response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    private sealed class BookingSqlFactAttribute : FactAttribute
    {
        public BookingSqlFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("HUMRAH_SQL_BOOKING") != "1")
                Skip = "Opt in to the dedicated fyp_Humrah_BookingIntegration database.";
        }
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly string _connection;
        private readonly string _marker = "humrah-booking-test-" + Guid.NewGuid().ToString("N");
        private int[] _userIds = [];
        public int RideId { get; private set; }
        public int VehicleId { get; private set; }
        public string Marker => _marker;
        public void SetRideId(int id) => RideId = id;
        public int[] RequestIds { get; private set; } = [];
        public byte[] OriginalVersion { get; private set; } = [];

        private Fixture(string connection) => _connection = connection;

        public static async Task<Fixture> CreateAsync(int seatCount = 1, bool seedWorkflow = true)
        {
            var root = new DirectoryInfo(AppContext.BaseDirectory);
            while (root is not null && !File.Exists(Path.Combine(root.FullName, "fyp_Humrah.slnx")))
                root = root.Parent;
            Assert.NotNull(root);
            var project = Path.Combine(root.FullName, "fyp_Humrah");
            var configured = Connection(Path.Combine(project, "appsettings.Development.json")) ??
                Connection(Path.Combine(project, "appsettings.json"));
            Assert.False(string.IsNullOrWhiteSpace(configured));
            var settings = new SqlConnectionStringBuilder(configured) { ConnectTimeout = 5 };
            Assert.Equal("fyp_Humrah", settings.InitialCatalog);
            // Use the configured server and credentials, but never connect the write fixture to the app catalog.
            settings.InitialCatalog = "fyp_Humrah_BookingIntegration";
            var fixture = new Fixture(settings.ConnectionString);
            await using (var db = fixture.Open())
                await db.Database.EnsureCreatedAsync();
            await fixture.SeedAsync(seatCount, seedWorkflow);
            return fixture;
        }

        public customDbContext Open(DbCommandInterceptor? interceptor = null)
        {
            if (new SqlConnectionStringBuilder(_connection).InitialCatalog != "fyp_Humrah_BookingIntegration")
                throw new InvalidOperationException("Booking fixture requires the dedicated database.");
            var options = new DbContextOptionsBuilder<customDbContext>()
                .UseSqlServer(_connection, sql => sql.CommandTimeout(10).MaxBatchSize(1));
            if (interceptor is not null)
                options.AddInterceptors(interceptor);
            return new(options.Options);
        }

        private async Task SeedAsync(int seatCount, bool seedWorkflow)
        {
            await using var db = Open();
            await using var transaction = await db.Database.BeginTransactionAsync();
            var users = Enumerable.Range(0, 3).Select(index => new User
            {
                UserName = _marker + index, Email = _marker + index + "@example.invalid",
                FullName = _marker, CurrentMode = index == 0 ? "Driver" : "Rider", DriverVerified = index == 0
            }).ToArray();
            db.Users.AddRange(users);
            await db.SaveChangesAsync();
            _userIds = users.Select(user => user.UserId).ToArray();
            if (!seedWorkflow)
            {
                var vehicle = new Vehicle { UserId = _userIds[0], IsVerified = true, PassengerCapacity = 1 };
                db.Vehicles.Add(vehicle);
                await db.SaveChangesAsync();
                VehicleId = vehicle.VehicleId;
                await transaction.CommitAsync();
                return;
            }
            var ride = new RideShare
            {
                DriverUserId = _userIds[0], RideStatus = "Published", Visibility = "Public",
                Origin = _marker, Destination = "Fixture destination", OriginLatitude = 33.5m,
                OriginLongitude = 73.0m, DestinationLatitude = 33.5m, DestinationLongitude = 73.1m,
                RouteDistanceKm = 10m, JourneyCost = 1000m, DepartureTime = DateTime.UtcNow.AddHours(2),
                RouteGeometryJson = """{"type":"LineString","coordinates":[[73,33.5],[73.1,33.5]]}""",
                RideSeats = Enumerable.Range(1, seatCount).Select(number => new RideSeat { SeatNumber = number }).ToList()
            };
            db.RideShares.Add(ride);
            await db.SaveChangesAsync();
            RideId = ride.RideShareId;
            OriginalVersion = ride.RowVersion.ToArray();
            var requests = _userIds.Skip(1).Select((rider, index) => new RideRequest
            {
                RideShareId = RideId, RiderUserId = rider, InitiatedByUserId = rider,
                PickupLocation = "Fixture pickup", DropoffLocation = "Fixture drop-off",
                PickupLatitude = 33.5m, DropoffLatitude = 33.5m, PickupLongitude = 73.02m + (seatCount > 1 ? index * 0.02m : 0),
                DropoffLongitude = 73.06m + (seatCount > 1 ? index * 0.02m : 0), RequestedSeats = 1, RequestStatus = "Pending",
                RideCostCalculations = [new RideCostCalculation
                {
                    CalculationStatus = "RiderApproved", MaximumAcceptedAmount = 120m,
                    SegmentBreakdownJson = JsonSerializer.Serialize(new
                    {
                        quote = new RideFareQuote("", FixtureRouting.RouteId, 120m, 4m)
                    })
                }]
            }).ToArray();
            db.RideRequests.AddRange(requests);
            await db.SaveChangesAsync();
            RequestIds = requests.Select(request => request.RequestId).ToArray();
            await transaction.CommitAsync();
        }

        public async Task<BookingAcceptanceResult> AcceptAsync(int request, FixtureRouting? router = null,
            DbCommandInterceptor? interceptor = null)
        {
            await using var db = Open(interceptor);
            var previews = new RequestItineraryPreviewService(db, new RouteMatchingService(),
                new BookingItineraryService(router ?? new FixtureRouting()));
            var service = new BookingService(db, previews, new SeatAllocationService());
            return await service.AcceptAsync(RideId, RequestIds[request], _userIds[0], default);
        }

        public async Task<TrackingResult<DriverLocationDto>> TrackAsync(DriverLocationInput input, int actor = 0,
            DbCommandInterceptor? interceptor = null)
        {
            await using var db = Open(interceptor);
            var tracking = new RideTrackingService(db, new RouteProgressService(), Options.Create(new TrackingOptions()));
            return await tracking.UpdateAsync(RideId, _userIds[actor], input, default);
        }

        public async Task<SettlementResult> SettleAsync(int? bookingId, int actor, DbCommandInterceptor? interceptor = null)
        {
            await using var db = Open(interceptor);
            return await new CostFinalizationService(db, new CostAllocationService())
                .FinalizeAsync(bookingId ?? RideId, _userIds[actor], bookingId.HasValue, default);
        }

        public int UserId(int actor) => _userIds[actor];

        public async Task SetDepartureDueAsync(bool invalidateGeometry = false)
        {
            await using var db = Open();
            var ride = (await db.RideShares.FindAsync(RideId))!;
            ride.DepartureTime = DateTime.UtcNow.AddMinutes(-1);
            ride.RouteGeometryJson = invalidateGeometry ? "{}" :
                ride.RouteGeometryJson == "{}" ? """{"type":"LineString","coordinates":[[73,33.5],[73.1,33.5]]}""" :
                ride.RouteGeometryJson;
            await db.SaveChangesAsync();
        }

        public async Task<RideLifecycleResult> LifecycleAsync(RideLifecycleAction action, int? bookingId = null,
            int actor = 0, DbCommandInterceptor? interceptor = null)
        {
            await using var db = Open(interceptor);
            return await new RideLifecycleService(db).ApplyAsync(RideId, bookingId, _userIds[actor], action, default);
        }

        public async Task<BookingCancellationResult> CancelAsync(int bookingId, int actor,
            DbCommandInterceptor? interceptor = null)
        {
            await using var db = Open(interceptor);
            var previews = new RequestItineraryPreviewService(db, new RouteMatchingService(),
                new BookingItineraryService(new FixtureRouting()));
            return await new BookingService(db, previews, new SeatAllocationService())
                .CancelAsync(RideId, bookingId, _userIds[actor], default);
        }

        public async Task<fyp_Humrah.DTOs.Rides.RideRequestResult> CloseRequestAsync(int request, int actor, bool withdraw)
        {
            await using var db = Open();
            return await new fyp_Humrah.Services.Booking.RideRequest.RideRequestService(db, new RouteMatchingService())
                .CloseAsync(RideId, RequestIds[request], _userIds[actor], withdraw, default);
        }

        public async Task AssertCommittedAsync(int requestId, int bookingId)
        {
            await using var db = Open();
            var booking = Assert.Single(await db.RideBookings.Where(row => row.RideShareId == RideId).ToListAsync());
            Assert.Equal(bookingId, booking.BookingId);
            Assert.Equal(requestId, booking.RequestId);
            Assert.Equal(bookingId, (await db.RideSeats.SingleAsync(row => row.RideShareId == RideId)).BookingId);
            var stops = await db.Stopovers.Where(row => row.RideShareId == RideId).OrderBy(row => row.StopOrder).ToListAsync();
            Assert.Equal(new[] { "Pickup", "Dropoff" }, stops.Select(row => row.StopType));
            Assert.All(stops, row => Assert.Equal(bookingId, row.BookingId));
            var fare = await db.RideCostCalculations.SingleAsync(row => row.RequestId == requestId);
            Assert.Equal(120m, fare.LockedAmount);
            Assert.Equal("Locked", fare.CalculationStatus);
            var other = await db.RideRequests.SingleAsync(row => row.RideShareId == RideId && row.RequestId != requestId);
            Assert.Equal("Pending", other.RequestStatus);
            Assert.Null((await db.RideCostCalculations.SingleAsync(row => row.RequestId == other.RequestId)).LockedAmount);
            var entry = await db.RideEvents.SingleAsync(row => row.RideShareId == RideId);
            Assert.Equal(bookingId, entry.BookingId);
            Assert.Equal("RequestAccepted", entry.EventType);
        }

        public async ValueTask DisposeAsync()
        {
            await using var db = Open();
            await using var transaction = await db.Database.BeginTransactionAsync();
            if (RideId == 0)
                RideId = await db.RideShares.Where(ride => ride.Origin == _marker && ride.DriverUserId == _userIds[0])
                    .Select(ride => ride.RideShareId).SingleOrDefaultAsync();
            if (RideId > 0 && !await db.RideShares.AnyAsync(ride => ride.RideShareId == RideId && ride.Origin == _marker &&
                ride.DriverUserId == _userIds[0]))
                throw new InvalidOperationException("Fixture marker did not match; cleanup refused.");

            await db.RideLiveStatuses.Where(row => row.RideShareId == RideId).ExecuteDeleteAsync();
            await db.RideEvents.Where(row => row.RideShareId == RideId).ExecuteDeleteAsync();
            await db.Stopovers.Where(row => row.RideShareId == RideId).ExecuteDeleteAsync();
            await db.RideSeats.Where(row => row.RideShareId == RideId).ExecuteDeleteAsync();
            await db.RideBookings.Where(row => row.RideShareId == RideId).ExecuteDeleteAsync();
            await db.RideCostCalculations.Where(row => row.RequestId.HasValue &&
                db.RideRequests.Any(request => request.RequestId == row.RequestId && request.RideShareId == RideId))
                .ExecuteDeleteAsync();
            await db.RideRequests.Where(row => row.RideShareId == RideId).ExecuteDeleteAsync();
            await db.RideShares.Where(row => row.RideShareId == RideId && row.Origin == _marker).ExecuteDeleteAsync();
            if (VehicleId > 0)
                await db.Vehicles.Where(vehicle => vehicle.VehicleId == VehicleId && vehicle.UserId == _userIds[0]).ExecuteDeleteAsync();
            await db.Users.Where(user => _userIds.Contains(user.UserId) && user.FullName == _marker).ExecuteDeleteAsync();
            await transaction.CommitAsync();
        }

        private static string? Connection(string file)
        {
            if (!File.Exists(file))
                return null;
            using var settings = JsonDocument.Parse(File.ReadAllText(file));
            return settings.RootElement.TryGetProperty("ConnectionStrings", out var strings) &&
                strings.TryGetProperty("DefaultConnection", out var value) ? value.GetString() : null;
        }
    }

    private sealed class FixtureRouting : IRoutingService
    {
        public const string RouteId = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        public int Calls { get; private set; }
        public RoutePreviewError? Error { get; init; }

        public Task<RoutePreviewResult> PreviewAsync(RoutePreviewRequest request, CancellationToken cancellationToken)
        {
            Calls++;
            if (Error is not null)
                return Task.FromResult(new RoutePreviewResult(null, Error));
            RoutePointDto[] points = [request.Origin!, .. request.Stopovers!.Select(point => point!), request.Destination!];
            var legs = points.Zip(points.Skip(1), (from, to) =>
            {
                var meters = Math.Round((to.Longitude!.Value - from.Longitude!.Value) * 100000);
                return new RouteLegDto(meters, meters * 0.06);
            }).ToArray();
            var route = new RouteCandidateDto(RouteId, 10000, 600, points, legs);
            return Task.FromResult(new RoutePreviewResult(new("fixture", DateTimeOffset.UtcNow, RouteId, [route]), null));
        }
    }

    private sealed class SynchronizeRideClaim : DbCommandInterceptor
    {
        private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _arrivals;
        public int Arrivals => Volatile.Read(ref _arrivals);

        public override async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("UPDATE", StringComparison.OrdinalIgnoreCase) &&
                command.CommandText.Contains("[RideShare]", StringComparison.OrdinalIgnoreCase))
            {
                if (Interlocked.Increment(ref _arrivals) == 2)
                    _ready.TrySetResult();
                await _ready.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
            }

            return result;
        }
    }

    private sealed class FailEventWrite : DbCommandInterceptor
    {
        public int PreviousWrites { get; private set; }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("INSERT INTO [RideEvent]", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Injected RideEvent write failure.");
            if (command.CommandText.Contains("INSERT INTO [RideBooking]", StringComparison.OrdinalIgnoreCase) ||
                command.CommandText.Contains("UPDATE [RideShare]", StringComparison.OrdinalIgnoreCase))
                PreviousWrites++;
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }
}
