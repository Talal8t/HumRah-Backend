using fyp_Humrah.DTOs.Booking;
using fyp_Humrah.DTOs.Matching;
using fyp_Humrah.Services.Booking.BookingManagement;
using fyp_Humrah.Services.Groups;
using fyp_Humrah.Services.Matching.RouteMatching;
using fyp_Humrah.Services.UserManagement.Profile;
using fyp_Humrah.Services.CostSharing.CostEstimation;
using System.Text.Json;
using fyp_Humrah.Data;
using fyp_Humrah.DTOs.CostSharing;
using fyp_Humrah.DTOs.RideLifecycle;
using fyp_Humrah.DTOs.RideTracking;
using fyp_Humrah.DTOs.Vehicle;
using fyp_Humrah.Models;
using fyp_Humrah.Services.Booking.SeatAllocation;
using fyp_Humrah.Services.Common.Notifications;
using fyp_Humrah.Services.Common.RealTime;
using fyp_Humrah.Services.Common.RideTracking;
using fyp_Humrah.Services.CostSharing.CostAllocation;
using fyp_Humrah.Services.CostSharing.CostFinalization;
using fyp_Humrah.Services.RideManagement.DriverRide;
using fyp_Humrah.Services.RideManagement.RideLifecycle;
using HumRah.Routing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;

namespace HumRah.Tests.Completion;

[CollectionDefinition("Optional waypoints SQL", DisableParallelization = true)]
public class OptionalWaypointsSqlCollection { }

[Collection("Optional waypoints SQL")]
public class OptionalDriverWaypointTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(9)]
    public async Task OptionalWaypointNeverBlocksPassengerActionsOrCompletion(int waypointKm)
    {
        await using var f = await Fixture.Create([(2, 6), (4, 8)], [waypointKm]);
        string commitments = await f.Commitments();
        var initial = await f.State();
        Assert.True(initial.Passengers.Single(p => p.BookingId == f.Bookings[0]).CanArrive);
        if (waypointKm == 1)
        {
            Assert.Equal("DriverStop", initial.NextStopType);
            Assert.True(initial.CanCompleteDriverStop);
        }
        await f.RunAll();
        Assert.True((await f.State()).CanComplete);
        await f.Complete();
        Assert.Empty(await f.Remaining());
        Assert.Equal(commitments, await f.Commitments());
        Assert.Equal(0, await f.Db.RideEvents.CountAsync(e =>
            e.RideShareId == f.RideId && e.EventType == "DriverStopCompleted"));
        Assert.Equal(5, await f.Db.Stopovers.CountAsync(s => s.RideShareId == f.RideId));
        // Original stop rows history aur fare commitments ke liye barqarar rehti hain.
    }

    [Fact]
    public async Task ZeroPassengersAndRepeatedCompletionRetireOptionalStopsWithoutVisitClaims()
    {
        await using var f = await Fixture.Create([], [1, 7]);
        Assert.True((await f.State()).CanComplete);
        await f.Complete();
        await f.Complete();
        Assert.Empty(await f.Remaining());
        Assert.Equal(1, await f.Db.RideEvents.CountAsync(e =>
            e.RideShareId == f.RideId && e.EventType == "RideCompleted"));
        Assert.Equal(0, await f.Db.RideEvents.CountAsync(e =>
            e.RideShareId == f.RideId && e.EventType == "DriverStopCompleted"));
    }

    [Fact]
    public async Task FourReverseInsertedBookingsFollowInterleavedGeographicOrder()
    {
        // Confirmed bookings reverse order mein seed hain; production wala reorder helper use hota hai.
        await using var f = await Fixture.Create([(1, 4), (2, 9), (5, 10), (6, 11)], [0, 3, 7], reverse: true);
        var actions = await f.RunAll();
        Assert.Equal(new[] {
            (0, "arrive"), (0, "pickup"), (1, "arrive"), (1, "pickup"), (0, "dropoff"),
            (2, "arrive"), (2, "pickup"), (3, "arrive"), (3, "pickup"),
            (1, "dropoff"), (2, "dropoff"), (3, "dropoff")
        }, actions);
        await f.Complete();
        Assert.Equal(4, await f.Db.RideBookings.CountAsync(b =>
            b.RideShareId == f.RideId && b.BookingStatus == "Completed"));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task IdenticalLocationsKeepTheExistingStableTieBreaker(bool samePickup, bool sameDropoff)
    {
        await using var f = await Fixture.Create([(2, 8), (samePickup ? 2 : 4, sameDropoff ? 8 : 10)], [1], reverse: true);
        var ordered = await f.Db.Stopovers.AsNoTracking().Where(s =>
            s.RideShareId == f.RideId && s.BookingId != null).OrderBy(s => s.RouteKm)
            .ThenBy(s => s.StopoverId).ToListAsync();
        var actions = await f.RunAll();
        var actualStops = actions.Where(a => a.Action != "pickup")
            .Select(a => (f.Bookings[a.Rider], a.Action == "arrive" ? "Pickup" : "Dropoff"));
        Assert.Equal(ordered.Select(s => (s.BookingId!.Value, s.StopType!)), actualStops);
        await f.Complete();
    }

    [Fact]
    public async Task CancellationDoesNotPretendToReachOrRetireAWaypoint()
    {
        await using var f = await Fixture.Create([(2, 6), (4, 8)], [1, 3], scheduled: true);
        await f.Action(0, "cancel", asRider: true);
        Assert.Contains(await f.Remaining(), s => s.StopoverId == f.OptionalIds[0]);
        Assert.Equal(1, await f.Db.RideSeats.CountAsync(s =>
            s.RideShareId == f.RideId && s.BookingId == null));
        await f.Start();
        Assert.True((await f.State()).Passengers.Single(p => p.BookingId == f.Bookings[1]).CanArrive);
        await f.Action(1, "arrive");
        Assert.DoesNotContain(await f.Remaining(), s => f.OptionalIds.Contains(s.StopoverId));
        await f.RunAll();
        await f.Complete();
    }

    [Fact]
    public async Task NoShowKeepsRetirementAfterPassengerStopsAreRemoved()
    {
        await using var f = await Fixture.Create([(2, 6), (4, 8)], [1, 3]);
        await f.Action(0, "arrive");
        await f.Action(0, "no-show");
        Assert.Equal("NoShow", (await f.State()).Passengers.Single(p => p.BookingId == f.Bookings[0]).BookingStatus);
        Assert.DoesNotContain(await f.Remaining(), s => s.StopoverId == f.OptionalIds[0]);
        Assert.Contains(await f.Remaining(), s => s.StopoverId == f.OptionalIds[1]);
        Assert.Empty(await f.Db.Stopovers.Where(s => s.BookingId == f.Bookings[0]).ToListAsync());
        await f.RunAll();
        await f.Complete();
    }

    [Fact]
    public async Task ManualCompletionRemainsOptionalAndCannotCompleteARetiredStop()
    {
        await using var f = await Fixture.Create([(2, 8)], [1, 3]);
        await f.Eta().CompleteDriverStopAsync(f.DriverId, f.RideId, f.OptionalIds[0]);
        await f.Action(0, "arrive");
        await f.Action(0, "pickup");
        await f.Action(0, "dropoff");
        var error = await Assert.ThrowsAsync<RideOperationException>(() =>
            f.Eta().CompleteDriverStopAsync(f.DriverId, f.RideId, f.OptionalIds[1]));
        Assert.Equal(409, error.StatusCode);
        Assert.Equal(1, await f.Db.RideEvents.CountAsync(e =>
            e.RideShareId == f.RideId && e.EventType == "DriverStopCompleted"));
        await f.Complete();
    }

    [Fact]
    public async Task OptionalStopsDoNotWeakenAuthorizationPassengerOrderOrNoShowWait()
    {
        await using var f = await Fixture.Create([(2, 6), (4, 8)], [1]);
        Assert.Equal(403, (await Assert.ThrowsAsync<RideOperationException>(() =>
            f.Lifecycle().ChangePassengerAsync(f.RiderIds[0], f.RideId, f.Bookings[0], "arrive"))).StatusCode);
        Assert.Equal(409, (await Assert.ThrowsAsync<RideOperationException>(() => f.Action(1, "arrive"))).StatusCode);
        Assert.Equal(409, (await Assert.ThrowsAsync<RideOperationException>(() => f.Action(0, "dropoff"))).StatusCode);
        Assert.Contains(await f.Remaining(), s => s.StopoverId == f.OptionalIds[0]);
        await f.Action(0, "arrive");
        Assert.Equal(409, (await Assert.ThrowsAsync<RideOperationException>(() =>
            f.Lifecycle(waitMinutes: 5).ChangePassengerAsync(f.DriverId, f.RideId, f.Bookings[0], "no-show"))).StatusCode);
    }

    [Fact]
    public async Task OptionalRetirementPreservesFaresSeatsDistancesAndCompletionIdempotency()
    {
        await using var plain = await Fixture.Create([(2, 6), (4, 8)], []);
        await using var optional = await Fixture.Create([(2, 6), (4, 8)], [1, 3, 7, 9]);
        string commitments = await optional.Commitments();
        await plain.RunAll();
        await optional.RunAll();
        Assert.Equal(commitments, await optional.Commitments());
        await plain.Complete();
        await optional.Complete();
        var first = await optional.FinalAmounts();
        Assert.Equal(await plain.FinalAmounts(), first);
        await optional.Complete();
        Assert.Equal(first, await optional.FinalAmounts());
        Assert.Equal(commitments, await optional.Commitments());
        Assert.Equal(2, await optional.Db.RideSeats.CountAsync(s =>
            s.RideShareId == optional.RideId && s.BookingId != null));
        Assert.Equal(1, await optional.Db.RideEvents.CountAsync(e =>
            e.RideShareId == optional.RideId && e.EventType == "RideCompleted"));
    }

    [Fact]
    public async Task NavigationAndEtaExcludeRetiredStopsAndInvalidateOldPredictions()
    {
        await using var f = await Fixture.Create([(2, 5), (4, 8), (7, 10)], [1, 3]);
        await f.Gps(0);
        var old = await f.Navigation().ProcessAsync(f.DriverId, f.RideId);
        Assert.True(old.IsRouteUsable);
        Assert.Contains(f.Router.Requests.Last().Stopovers!, p => p!.Longitude == Fixture.Longitude(1));
        await f.Eta().RefreshAsync(f.DriverId, f.RideId);
        Assert.Equal(3, await f.Db.BookingPickupEstimates.CountAsync(e =>
            f.Bookings.Contains(e.BookingId)));
        await f.Action(0, "arrive");
        Assert.Empty(await f.Db.BookingPickupEstimates.Where(e => f.Bookings.Contains(e.BookingId)).ToListAsync());
        Assert.False((await f.Navigation().GetAsync(f.DriverId, f.RideId)).IsRouteUsable);
        await f.Action(0, "pickup");
        await f.Gps(2);
        var updated = await f.Navigation().ProcessAsync(f.DriverId, f.RideId);
        Assert.True(updated.IsRouteUsable);
        Assert.NotEqual(old.RouteId, updated.RouteId);
        Assert.DoesNotContain(f.Router.Requests.Last().Stopovers!, p => p!.Longitude == Fixture.Longitude(1));
        Assert.Contains(f.Router.Requests.Last().Stopovers!, p => p!.Longitude == Fixture.Longitude(3));
        var eta = await f.Eta().RefreshAsync(f.DriverId, f.RideId);
        Assert.DoesNotContain(f.Router.Requests.Last().Stopovers!, p => p!.Longitude == Fixture.Longitude(1));
        Assert.Contains(f.Router.Requests.Last().Stopovers!, p => p!.Longitude == Fixture.Longitude(3));
        Assert.True(eta.Passengers.Single(p => p.BookingId == f.Bookings[1]).IsEstimateAvailable);
        await f.Action(1, "arrive");
        await f.Action(1, "pickup");
        await f.Gps(4);
        await f.Navigation().ProcessAsync(f.DriverId, f.RideId);
        Assert.All(f.Router.Requests.Last().Stopovers!, p => Assert.True(p!.Longitude >= Fixture.Longitude(4)));
        var finalEta = await f.Eta().RefreshAsync(f.DriverId, f.RideId);
        Assert.All(f.Router.Requests.Last().Stopovers!, p => Assert.True(p!.Longitude >= Fixture.Longitude(4)));
        Assert.True(finalEta.Passengers.Single(p => p.BookingId == f.Bookings[2]).IsEstimateAvailable);
    }

    [Fact]
    public async Task RealBookingAcceptanceInReverseOrderStillUsesGeographicPassengerSequence()
    {
        await using var f = await Fixture.Create([(1, 4), (2, 9), (5, 10), (6, 11)],
            [0, 3, 7], scheduled: true, pending: true);
        for (int i = 3; i >= 0; i--)
        {
            f.Db.ChangeTracker.Clear();
            var ride = await f.Db.RideShares.AsNoTracking().SingleAsync(r => r.RideShareId == f.RideId);
            int request = await f.Db.RideRequests.Where(r => r.RideShareId == f.RideId &&
                r.RiderUserId == f.RiderIds[i]).Select(r => r.RequestId).SingleAsync();
            var lifecycle = f.Lifecycle();
            var realtime = new Realtime();
            var service = new BookingService(f.Db, new AcceptedMatch(f.Db), f.Router,
                new SeatAllocationService(f.Db), new CostAllocationService(), new CostFinalizationService(f.Db),
                new ProfileService(f.Db, null!, null!), realtime,
                new RideNotificationService(f.Db, new NotificationService(f.Db, realtime)),
                new GroupRideAccessService(f.Db), null!, lifecycle);
            var accepted = await service.AcceptRequestAsync(f.DriverId, request,
                new AcceptBookingDto { RideRowVersion = ride.RowVersion, AcceptedPreferenceAgreement = [] });
            f.Bookings[i] = accepted.BookingId;
        }
        Assert.True(f.Bookings[0] > f.Bookings[1] && f.Bookings[1] > f.Bookings[2] && f.Bookings[2] > f.Bookings[3]);
        Assert.Equal(4, await f.Db.RideSeats.CountAsync(s => s.RideShareId == f.RideId && s.BookingId != null));
        await f.Start();
        string commitments = await f.Commitments();
        var actions = await f.RunAll();
        Assert.True(actions.IndexOf((0, "dropoff")) < actions.IndexOf((2, "arrive")));
        Assert.Equal((0, "arrive"), actions.First());
        await f.Complete();
        Assert.Equal(commitments, await f.Commitments());
    }


    [Fact]
    public async Task ReliableGpsPassesWaypointsWithoutButtonsAndKeepsRetirementAfterNavigationReset()
    {
        await using var f = await Fixture.Create([(2, 6), (4, 8)], [1, 1, 3]);
        await f.Start();
        string commitments = await f.Commitments();
        await f.Gps(0);
        await f.Navigation().ProcessAsync(f.DriverId, f.RideId);
        for (int i = 1; i <= 12; i++)
        {
            await f.Gps(i / 10m);
            Assert.True((await f.Navigation().ProcessAsync(f.DriverId, f.RideId)).IsRouteUsable);
        }
        var remaining = await f.Remaining();
        Assert.DoesNotContain(remaining, s => f.OptionalIds.Take(2).Contains(s.StopoverId));
        Assert.Contains(remaining, s => s.StopoverId == f.OptionalIds[2]);
        var retired = await f.Db.RideEvents.AsNoTracking().Where(e =>
            e.RideShareId == f.RideId && e.EventType == "DriverWaypointRetired").ToListAsync();
        Assert.Single(retired);
        using (var json = JsonDocument.Parse(retired[0].EventDataJson!))
            Assert.Equal(f.OptionalIds.Take(2), json.RootElement.GetProperty("retiredDriverStopIds")
                .EnumerateArray().Select(v => v.GetInt32()));
        Assert.False(await f.Db.RideEvents.AnyAsync(e =>
            e.RideShareId == f.RideId && e.EventType == "DriverStopCompleted"));
        Assert.True((await f.State()).Passengers.Single(p => p.BookingId == f.Bookings[0]).CanArrive);
        Assert.All(f.Router.Requests.Last().Stopovers!, p =>
            Assert.True(p!.Longitude >= Fixture.Longitude(2)));

        // Navigation cache mitne par bhi retired waypoint wapas nahin aana chahiye.
        f.Db.ChangeTracker.Clear();
        await RemainingRideStops.RemoveNavigationAsync(f.Db, f.RideId);
        await f.Db.SaveChangesAsync();
        await f.Navigation().ProcessAsync(f.DriverId, f.RideId);
        await f.Eta().RefreshAsync(f.DriverId, f.RideId);
        Assert.All(f.Router.Requests.Last().Stopovers!, p =>
            Assert.True(p!.Longitude >= Fixture.Longitude(2)));
        Assert.Equal(0.8m, (await f.Db.BookingPickupEstimates.AsNoTracking()
            .SingleAsync(e => e.BookingId == f.Bookings[0])).DriverDistanceToPickupKm);
        await f.RunAll();
        await f.Complete();
        Assert.Equal(commitments, await f.Commitments());
    }

    [Fact]
    public async Task WaypointsAddNoDwellButPassengerBoardingTimeRemains()
    {
        await using var f = await Fixture.Create([(2, 6), (4, 8)], [1, 3]);
        await f.Start();
        await f.Gps(0);
        var eta = await f.Eta(driverDwell: 600).RefreshAsync(f.DriverId, f.RideId);
        Assert.Equal((short)4, eta.Passengers.Single(p => p.BookingId == f.Bookings[0]).DriverEtaToPickupMinutes);
        Assert.Equal((short)8, eta.Passengers.Single(p => p.BookingId == f.Bookings[1]).DriverEtaToPickupMinutes);
    }

    [Theory]
    [InlineData("inaccurate")]
    [InlineData("stale")]
    [InlineData("offroute")]
    [InlineData("jump")]
    public async Task UnreliableGpsDoesNotRetireWaypoints(string kind)
    {
        await using var f = await Fixture.Create([(2, 6)], [1]);
        await f.Start();
        await f.Gps(0);
        await f.Navigation().ProcessAsync(f.DriverId, f.RideId);
        if (kind != "jump")
            for (int i = 1; i <= 9; i++)
            {
                await f.Gps(i / 10m);
                await f.Navigation().ProcessAsync(f.DriverId, f.RideId);
            }
        await f.Gps(1.1m);
        var gps = await f.Db.RideLiveStatuses.SingleAsync(s => s.RideShareId == f.RideId && s.BookingId == null);
        if (kind == "inaccurate") gps.LocationAccuracyMeters = 100;
        if (kind == "stale") gps.LocationCapturedAt = DateTime.UtcNow.AddMinutes(-2);
        if (kind == "offroute") gps.Latitude += 0.01m;
        await f.Db.SaveChangesAsync();
        await f.Navigation().ProcessAsync(f.DriverId, f.RideId);
        Assert.Contains(await f.Remaining(), s => s.StopoverId == f.OptionalIds[0]);
        Assert.False(await f.Db.RideEvents.AnyAsync(e =>
            e.RideShareId == f.RideId && e.EventType == "DriverWaypointRetired"));
    }

    [Fact]
    public async Task GpsNeverCompletesPassengerActionsOrRetiresWaypointsBeyondPendingPassenger()
    {
        await using var f = await Fixture.Create([(1, 6)], [2]);
        await f.Start();
        await f.Gps(0);
        await f.Navigation().ProcessAsync(f.DriverId, f.RideId);
        for (int i = 1; i <= 23; i++)
        {
            await f.Gps(i / 10m);
            await f.Navigation().ProcessAsync(f.DriverId, f.RideId);
        }
        Assert.Contains(await f.Remaining(), s => s.StopoverId == f.OptionalIds[0]);
        Assert.Equal("Confirmed", (await f.State()).Passengers.Single().BookingStatus);
        Assert.True((await f.State()).Passengers.Single().CanArrive);
    }

    [Fact]
    public async Task RetiredWaypointCannotReturnDuringRerouteCooldown()
    {
        await using var f = await Fixture.Create([], [1, 9]);
        await f.Start();
        await f.Gps(0);
        await f.Navigation(cooldown: 3600).ProcessAsync(f.DriverId, f.RideId);
        for (int i = 1; i <= 12; i++)
        {
            await f.Gps(i / 10m);
            await f.Navigation(cooldown: 3600).ProcessAsync(f.DriverId, f.RideId);
        }
        Assert.DoesNotContain(await f.Remaining(), s => s.StopoverId == f.OptionalIds[0]);
        Assert.False((await f.Navigation(cooldown: 3600).GetAsync(f.DriverId, f.RideId)).IsRouteUsable);
        Assert.True((await f.State()).CanComplete);
        await f.Complete();
    }

    private sealed class Fixture : IAsyncDisposable
    {
        public customDbContext Db = null!;
        public int DriverId, RideId;
        public int[] RiderIds = [], Bookings = [], OptionalIds = [];
        public Router Router = new();
        private readonly Realtime realtime = new();
        public static double Longitude(decimal km) => 73 + (double)km / 100;
        private static Stopover Stop(int ride, decimal km, string type, int? booking = null) =>
            new() { RideShareId = ride, BookingId = booking, RouteKm = km, StopType = type,
                StopOrder = 1, LocationName = "T02 synthetic stop", Latitude = 33,
                Longitude = (decimal)Longitude(km) };

        public static async Task<Fixture> Create((int Pickup, int Dropoff)[] passengers,
            int[] waypoints, bool reverse = false, bool scheduled = false, bool pending = false)
        {
            var connection = Environment.GetEnvironmentVariable("HUMRAH_TEST_CONNECTION");
            Assert.False(string.IsNullOrWhiteSpace(connection));
            var settings = new SqlConnectionStringBuilder(connection);
            Assert.Equal("fyp_humrah_test", settings.InitialCatalog.ToLowerInvariant());
            var f = new Fixture {
                Db = new customDbContext(new DbContextOptionsBuilder<customDbContext>()
                    .UseSqlServer(connection).Options, vehicles: Options.Create(new VehicleManagementOptions { Enabled = true }))
            };
            await f.Db.Database.OpenConnectionAsync();
            await using (var command = f.Db.Database.GetDbConnection().CreateCommand())
            {
                // Main database ya privileged login par fixture ki aik row bhi nahin likhni.
                command.CommandText = """
                    SELECT CASE WHEN DB_NAME()='fyp_Humrah_Test' AND ORIGINAL_LOGIN()='humrah_test_user'
                      AND ISNULL(HAS_DBACCESS('fyp_Humrah'),0)=0 AND IS_SRVROLEMEMBER('sysadmin')=0
                      AND IS_MEMBER('db_owner')=0 AND ISNULL(HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','ALTER'),0)=0
                      THEN 1 ELSE 0 END
                    """;
                Assert.Equal(1, Convert.ToInt32(await command.ExecuteScalarAsync()));
            }
            string tag = Guid.NewGuid().ToString("N");
            var users = Enumerable.Range(0, passengers.Length + 1).Select(i => new User {
                FullName = "T02 synthetic participant", UserName = $"t02-{tag}-{i}",
                Email = $"t02-{tag}-{i}@example.test", CurrentMode = i == 0 ? "Driver" : "Rider",
                DriverVerified = i == 0, CreatedAt = DateTime.UtcNow }).ToArray();
            f.Db.Users.AddRange(users); await f.Db.SaveChangesAsync();
            f.DriverId = users[0].UserId; f.RiderIds = users.Skip(1).Select(u => u.UserId).ToArray();
            var vehicle = new Vehicle { UserId = f.DriverId, VehicleType = "Car", PassengerCapacity = 4,
                IsVerified = true, IsActive = true, RegistrationNumber = tag[..12], Make = "Synthetic", Model = "Fixture" };
            f.Db.Vehicles.Add(vehicle);
            f.Db.EmergencyContacts.Add(new EmergencyContact { UserId = f.DriverId, ContactName = "T02 synthetic contact",
                PhoneNumber = "03000000000", IsActive = true, IsPrimary = true });
            f.Db.DriverDocuments.Add(new DriverDocument { UserId = f.DriverId, DocumentType = "LICENSE",
                VerificationStatus = "Approved", ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(1)) });
            await f.Db.SaveChangesAsync();
            var ride = new RideShare { DriverUserId = f.DriverId, VehicleId = vehicle.VehicleId,
                RideStatus = scheduled ? "Scheduled" : "InProgress", RideMode = "Scheduled", Visibility = "Public",
                Origin = "T02 origin", Destination = "T02 destination", OriginLatitude = 33, OriginLongitude = 73,
                DestinationLatitude = 33, DestinationLongitude = 73.12m, RouteDistanceKm = 12, JourneyCost = 260,
                RouteGeometryJson = JsonSerializer.Serialize(new RouteGeometryDto { Coordinates = [[73,33],[73.12,33]] }),
                DepartureTime = DateTime.UtcNow.AddMinutes(1), DetourToleranceKm = 0, CreatedAt = DateTime.UtcNow };
            f.Db.RideShares.Add(ride); await f.Db.SaveChangesAsync(); f.RideId = ride.RideShareId;
            f.Bookings = new int[passengers.Length];
            var order = Enumerable.Range(0, passengers.Length);
            if (reverse) order = order.Reverse();
            foreach (int i in order)
            {
                var (pickup, dropoff) = passengers[i];
                var plan = new RiderTripPlan { UserId = f.RiderIds[i], Origin = "T02 pickup", Destination = "T02 dropoff",
                    OriginLatitude = 33, OriginLongitude = (decimal)Longitude(pickup),
                    DestinationLatitude = 33, DestinationLongitude = (decimal)Longitude(dropoff),
                    PlanStatus = pending ? "Active" : "Matched", RequiredSeats = 1, DepartureWindowStart = DateTime.UtcNow.AddMinutes(-1),
                    DepartureWindowEnd = DateTime.UtcNow.AddHours(1), ExpiresAt = DateTime.UtcNow.AddHours(1) };
                f.Db.RiderTripPlans.Add(plan); await f.Db.SaveChangesAsync();
                var request = new RideRequest { RideShareId = f.RideId, RiderUserId = f.RiderIds[i],
                    InitiatedByUserId = f.RiderIds[i], TripPlanId = plan.TripPlanId, RequestStatus = pending ? "Pending" : "Accepted",
                    PickupLatitude = plan.OriginLatitude, PickupLongitude = plan.OriginLongitude,
                    DropoffLatitude = plan.DestinationLatitude, DropoffLongitude = plan.DestinationLongitude,
                    PickupLocation = "T02 pickup", DropoffLocation = "T02 dropoff", PickupRouteKm = pickup,
                    DropoffRouteKm = dropoff, RequestedSeats = 1, PreferenceAgreementJson = "{}" };
                f.Db.RideRequests.Add(request); await f.Db.SaveChangesAsync();
                if (pending)
                {
                    f.Db.RideSeats.Add(new RideSeat { RideShareId = f.RideId, SeatNumber = i + 1 });
                    f.Db.RideCostCalculations.Add(new RideCostCalculation { RequestId = request.RequestId,
                        CalculationStatus = "Estimated", JourneyCostSnapshot = 260, EstimatedAmount = 130,
                        MaximumAcceptedAmount = 130, CurrentAmount = 130, SharedDistanceKm = dropoff - pickup });
                    await f.Db.SaveChangesAsync();
                    continue;
                }
                var booking = new RideBooking { RideShareId = f.RideId, RiderUserId = f.RiderIds[i],
                    RequestId = request.RequestId, BookingStatus = "Confirmed", ConfirmedAt = DateTime.UtcNow,
                    ScheduledPickupAt = DateTime.UtcNow.AddMinutes(-1) };
                f.Db.RideBookings.Add(booking); await f.Db.SaveChangesAsync(); f.Bookings[i] = booking.BookingId;
                f.Db.RideSeats.Add(new RideSeat { RideShareId = f.RideId, BookingId = booking.BookingId, SeatNumber = i + 1 });
                f.Db.RideCostCalculations.Add(new RideCostCalculation { RequestId = request.RequestId, CalculationStatus = "Locked",
                    JourneyCostSnapshot = 260, EstimatedAmount = 130, LockedAmount = 130,
                    MaximumAcceptedAmount = 130, CurrentAmount = 130, SharedDistanceKm = dropoff - pickup, SegmentBreakdownJson = "{}" });
                f.Db.Stopovers.AddRange(Stop(f.RideId, pickup, "Pickup", booking.BookingId),
                    Stop(f.RideId, dropoff, "Dropoff", booking.BookingId));
                await f.Db.SaveChangesAsync();
            }
            var optional = waypoints.Select(km => Stop(f.RideId, km, "DriverStop")).ToArray();
            f.Db.Stopovers.AddRange(optional); await f.Db.SaveChangesAsync();
            f.OptionalIds = optional.Select(s => s.StopoverId).ToArray();
            await RemainingRideStops.ReorderAsync(f.Db, f.RideId); await f.Db.SaveChangesAsync();
            f.Db.ChangeTracker.Clear(); return f;
        }

        public RideLifecycleService Lifecycle(int waitMinutes = 0)
        {
            Db.ChangeTracker.Clear();
            var notifications = new RideNotificationService(Db, new NotificationService(Db, realtime));
            var settlement = new RideFareSettlementService(Db, new CostAllocationService(), new CostFinalizationService(Db));
            return new RideLifecycleService(Db, new SeatAllocationService(Db), settlement,
                Options.Create(new JourneyTimingOptions { NoShowWaitMinutes = waitMinutes }), realtime, notifications);
        }
        public Task<RideLifecycleDto> State() => Lifecycle().GetStateAsync(DriverId, RideId);
        public Task<RideLifecycleDto> Action(int rider, string action, bool asRider = false) =>
            Lifecycle().ChangePassengerAsync(asRider ? RiderIds[rider] : DriverId, RideId, Bookings[rider], action);
        public Task<RideLifecycleDto> Start() => Lifecycle().ChangeRideAsync(DriverId, RideId, "start");
        public Task<RideLifecycleDto> Complete() => Lifecycle().ChangeRideAsync(DriverId, RideId, "complete");
        public async Task<List<Stopover>> Remaining() { Db.ChangeTracker.Clear(); return await RemainingRideStops.LoadAsync(Db, RideId); }
        public async Task<List<(int Rider, string Action)>> RunAll()
        {
            var actions = new List<(int, string)>();
            for (int n = 0; n < Bookings.Length * 3; n++)
            {
                var state = await State();
                var next = state.Passengers.FirstOrDefault(p => p.CanArrive || p.CanPickup || p.CanDropoff);
                if (next == null) break;
                string action = next.CanArrive ? "arrive" : next.CanPickup ? "pickup" : "dropoff";
                int rider = Array.IndexOf(Bookings, next.BookingId);
                actions.Add((rider, action)); await Action(rider, action);
            }
            Assert.True((await State()).CanComplete);
            return actions;
        }
        public async Task<string> Commitments()
        {
            Db.ChangeTracker.Clear();
            var ride = await Db.RideShares.AsNoTracking().SingleAsync(r => r.RideShareId == RideId);
            var requests = await Db.RideRequests.AsNoTracking().Where(r => r.RideShareId == RideId).OrderBy(r => r.RequestId)
                .Select(r => new { r.PickupRouteKm, r.DropoffRouteKm, r.RequestedSeats }).ToListAsync();
            var fares = await Db.RideCostCalculations.AsNoTracking().Where(c => Db.RideRequests.Any(r =>
                r.RideShareId == RideId && r.RequestId == c.RequestId)).OrderBy(c => c.RequestId)
                .Select(c => new { c.LockedAmount, c.MaximumAcceptedAmount, c.JourneyCostSnapshot }).ToListAsync();
            return JsonSerializer.Serialize(new { ride.RouteDistanceKm, ride.JourneyCost, ride.RouteGeometryJson, requests, fares });
        }
        public async Task<decimal?[]> FinalAmounts() => await Db.RideCostCalculations.AsNoTracking()
            .Where(c => Db.RideRequests.Any(r => r.RideShareId == RideId && r.RequestId == c.RequestId))
            .OrderBy(c => c.RequestId).Select(c => c.FinalAmount).ToArrayAsync();
        public PickupEtaService Eta(int driverDwell = 60)
        {
            Db.ChangeTracker.Clear();
            return new PickupEtaService(Db, Router, Options.Create(new PickupEtaOptions { DriverStopDwellSeconds = driverDwell }),
                Options.Create(new TrackingOptions()), realtime,
                new RideNotificationService(Db, new NotificationService(Db, realtime)));
        }
        public RideNavigationService Navigation(int cooldown = 0)
        {
            Db.ChangeTracker.Clear();
            return new RideNavigationService(Db, Router, Options.Create(new NavigationOptions { RerouteCooldownSeconds = cooldown }),
                Options.Create(new TrackingOptions()), realtime);
        }
        public async Task Gps(decimal km)
        {
            Db.ChangeTracker.Clear();
            var gps = await Db.RideLiveStatuses.SingleOrDefaultAsync(s => s.RideShareId == RideId && s.BookingId == null);
            if (gps == null) { gps = new RideLiveStatus { RideShareId = RideId, UserId = DriverId, ParticipantRole = "Driver" }; Db.Add(gps); }
            gps.TravelStatus = "InProgress"; gps.LocationSharingEnabled = true; gps.Latitude = 33;
            gps.Longitude = (decimal)Longitude(km); gps.LocationAccuracyMeters = 5;
            gps.LocationCapturedAt = DateTime.UtcNow; gps.LocationReceivedAt = DateTime.UtcNow;
            gps.TrackingEndedAt = null; await Db.SaveChangesAsync(); Db.ChangeTracker.Clear();
        }
        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }

    // Sirf tests mein deterministic route engine: production routing service change nahin hoti.
    private sealed class Router : IRoutingService
    {
        public List<RouteRequestDto> Requests = [];
        public Task<RouteResponseDto> GetRoutesAsync(RouteRequestDto input, CancellationToken ct = default)
        {
            Requests.Add(input);
            var points = new[] { input.Pickup! }.Concat((input.Stopovers ?? []).Select(p => p!)).Append(input.Destination!).ToList();
            var route = new RouteOptionDto { Geometry = new RouteGeometryDto {
                Coordinates = points.Select(p => new[] { p.Longitude, p.Latitude }).ToList() } };
            for (int i = 1; i < points.Count; i++)
            {
                double[] a = [points[i-1].Longitude, points[i-1].Latitude], b = [points[i].Longitude, points[i].Latitude];
                double distance = Math.Abs(b[0] - a[0]) * 100000;
                route.Legs.Add(new RouteLegDto { DistanceMeters = distance, DurationSeconds = distance / 10,
                    Steps = [new RouteStepDto { ManeuverType = "depart", ManeuverLocation = a.ToList(),
                        Geometry = new RouteGeometryDto { Coordinates = [a,b] }, DistanceMeters = distance, DurationSeconds = distance / 10 },
                        new RouteStepDto { ManeuverType = "arrive", ManeuverLocation = b.ToList(),
                        Geometry = new RouteGeometryDto { Coordinates = [b] } }] });
            }
            route.DistanceMeters = route.Legs.Sum(l => l.DistanceMeters); route.DurationSeconds = route.Legs.Sum(l => l.DurationSeconds);
            return Task.FromResult(new RouteResponseDto { Routes = [route], Waypoints = points.Select(p =>
                new RouteWaypointDto { Latitude = p.Latitude, Longitude = p.Longitude, SnapDistanceMeters = 0 }).ToList() });
        }
    }
    // Booking service, seats aur fare services asli hain; sirf geographic match deterministic hai.
    private sealed class AcceptedMatch(customDbContext db) : IRouteMatchingService
    {
        public Task<RideMatchDto?> EvaluateWithRoutesAsync(RideShare ride, RiderTripPlan plan,
            Func<RouteRequestDto, CancellationToken, Task<RouteResponseDto>> route, CancellationToken ct) =>
            EvaluateAsync(ride, plan, ct);

        public async Task<RideMatchDto?> EvaluateAsync(RideShare ride, RiderTripPlan plan, CancellationToken ct = default)
        {
            var match = new RideMatchDto {
                RideShareId = ride.RideShareId, TripPlanId = plan.TripPlanId,
                DriverUserId = ride.DriverUserId!.Value, RiderUserId = plan.UserId!.Value,
                PickupRouteKm = (double)((plan.OriginLongitude!.Value - 73) * 100),
                DropOffRouteKm = (double)((plan.DestinationLongitude!.Value - 73) * 100),
                TotalDetourKm = 0, PreferenceAgreement = [],
                EstimatedPickupAt = DateTimeOffset.UtcNow.AddMinutes(1),
                EstimatedDropOffAt = DateTimeOffset.UtcNow.AddMinutes(10)
            };
            match.Fare = await new CostEstimationService(db, Options.Create(new CostSharingOptions()),
                new CostAllocationService()).QuoteAsync(ride, plan, match, ct);
            return match;
        }
    }

    private sealed class Realtime : IRealtimeService
    {
        public Task UserChangedAsync(int id, string resource) => Task.CompletedTask;
        public Task RequestChangedAsync(int id) => Task.CompletedTask;
        public Task BookingChangedAsync(int id) => Task.CompletedTask;
        public Task LifecycleChangedAsync(int id, int? bookingId = null) => Task.CompletedTask;
        public Task TrackingChangedAsync(int id, int? bookingId) => Task.CompletedTask;
        public Task PickupEtaChangedAsync(int id) => Task.CompletedTask;
        public Task NavigationChangedAsync(int id) => Task.CompletedTask;
    }
}
