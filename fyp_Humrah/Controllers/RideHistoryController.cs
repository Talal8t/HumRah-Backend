using fyp_Humrah.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Controllers;

[ApiController]
[Authorize]
public sealed class RideHistoryController(customDbContext db) : ControllerBase
{
    [HttpGet("api/rider/ride-history")]
    public async Task<IActionResult> RiderHistory(CancellationToken token)
    {
        if (!GetUser(out var userId)) return Unauthorized();

        return Ok(await Requests().Where(item => item.RiderUserId == userId)
            .OrderByDescending(item => item.RequestId).ToListAsync(token));
    }

    [HttpGet("api/rider/ride-history/{rideId:int}/{requestId:int}")]
    public async Task<IActionResult> RiderBooking(int rideId, int requestId, CancellationToken token)
    {
        if (!GetUser(out var userId)) return Unauthorized();

        var row = await Requests().SingleOrDefaultAsync(item => item.RiderUserId == userId &&
            item.RideShareId == rideId && item.RequestId == requestId, token);
        return row == null ? NotFound() : Ok(row);
    }

    [HttpGet("api/driver/ride-history")]
    public async Task<IActionResult> DriverHistory(CancellationToken token)
    {
        if (!GetUser(out var userId)) return Unauthorized();

        var rides = await db.RideShares.AsNoTracking().Where(ride => ride.DriverUserId == userId)
            .OrderByDescending(ride => ride.RideShareId)
            .Select(ride => new
            {
                ride.RideShareId, ride.VehicleId, ride.Origin, ride.Destination,
                ride.OriginLatitude, ride.OriginLongitude, ride.DestinationLatitude, ride.DestinationLongitude,
                ride.RouteGeometryJson, ride.RouteDistanceKm, ride.DepartureTime, ride.CreatedAt,
                ride.JourneyCost, ride.LuggageCapacity, ride.RideStatus,
                VehicleName = ride.Vehicle == null ? null : ride.Vehicle.Make + " " + ride.Vehicle.Model,
                RegistrationNumber = ride.Vehicle == null ? null : ride.Vehicle.RegistrationNumber,
                ModelYear = ride.Vehicle == null ? null : ride.Vehicle.ModelYear,
                PassengerCapacity = ride.Vehicle == null ? null : ride.Vehicle.PassengerCapacity,
                SeatNumbers = ride.RideSeats.OrderBy(seat => seat.SeatNumber).Select(seat => seat.SeatNumber).ToList(),
                Stops = ride.Stopovers.Where(stop => stop.BookingId == null).OrderBy(stop => stop.StopOrder)
                    .Select(stop => new { stop.LocationName, stop.Latitude, stop.Longitude }).ToList(),
                StartedAt = ride.RideEvents.Where(entry => entry.EventType == "RideStarted")
                    .OrderBy(entry => entry.EventId).Select(entry => entry.OccurredAt).FirstOrDefault(),
                CompletedAt = ride.RideEvents.Where(entry => entry.EventType == "RideCompleted")
                    .OrderBy(entry => entry.EventId).Select(entry => entry.OccurredAt).FirstOrDefault()
            }).AsSplitQuery().ToListAsync(token);
        return Ok(rides);
    }

    [HttpGet("api/driver/ride-history/{rideId:int}/requests")]
    public async Task<IActionResult> DriverRequests(int rideId, CancellationToken token)
    {
        if (!GetUser(out var userId)) return Unauthorized();

        if (!await db.RideShares.AnyAsync(ride => ride.RideShareId == rideId && ride.DriverUserId == userId, token))
            return NotFound();

        return Ok(await Requests().Where(item => item.RideShareId == rideId && item.DriverUserId == userId)
            .OrderByDescending(item => item.RequestId).ToListAsync(token));
    }

    // Booking na bani ho to ID aur status null hi rahte hain.
    private IQueryable<RequestSnapshot> Requests() =>
        db.RideRequests.AsNoTracking().Select(request => new RequestSnapshot
        {
            RequestId = request.RequestId, RideShareId = request.RideShareId,
            RiderUserId = request.RiderUserId, DriverUserId = request.RideShare.DriverUserId,
            RiderName = request.RiderUser.FullName, DriverName = request.RideShare.DriverUser!.FullName,
            RequestStatus = request.RequestStatus, RideStatus = request.RideShare.RideStatus,
            VehicleName = request.RideShare.Vehicle == null ? null : request.RideShare.Vehicle.Make + " " + request.RideShare.Vehicle.Model,
            RegistrationNumber = request.RideShare.Vehicle == null ? null : request.RideShare.Vehicle.RegistrationNumber,
            Pickup = request.PickupLocation, Dropoff = request.DropoffLocation,
            PickupLatitude = request.PickupLatitude, PickupLongitude = request.PickupLongitude,
            DropoffLatitude = request.DropoffLatitude, DropoffLongitude = request.DropoffLongitude,
            RequestedAt = request.RequestedAt, DepartureAt = request.RideShare.DepartureTime,
            Seats = request.RequestedSeats, LuggageBags = request.LuggageBags,
            ApprovedFare = request.RideCostCalculations.Where(fare => fare.MaximumAcceptedAmount != null)
                .OrderByDescending(fare => fare.CostCalculationId).Select(fare => fare.MaximumAcceptedAmount).FirstOrDefault(),
            Booking = request.RideBookings.OrderByDescending(booking => booking.BookingId).Select(booking => new BookingSnapshot
            {
                BookingId = booking.BookingId, Status = booking.BookingStatus,
                PickupTime = booking.PickupTime, DropoffTime = booking.DropoffTime,
                ArrivedAt = booking.RideEvents.Where(entry => entry.EventType == "PickupArrived")
                    .OrderBy(entry => entry.EventId).Select(entry => entry.OccurredAt).FirstOrDefault(),
                SeatNumbers = booking.RideSeats.OrderBy(seat => seat.SeatNumber).Select(seat => seat.SeatNumber).ToList(),
                LockedFare = request.RideCostCalculations.Where(fare => fare.LockedAmount != null)
                    .OrderByDescending(fare => fare.CostCalculationId).Select(fare => fare.LockedAmount).FirstOrDefault(),
                FinalFare = request.RideCostCalculations.Where(fare => fare.FinalAmount != null)
                    .OrderByDescending(fare => fare.CostCalculationId).Select(fare => fare.FinalAmount).FirstOrDefault()
            }).FirstOrDefault()
        });

    private bool GetUser(out int userId) =>
        int.TryParse(User.FindFirst("sub")?.Value, out userId) && userId > 0;

    private sealed class RequestSnapshot
    {
        public int RequestId { get; init; }
        public int? RideShareId { get; init; }
        public int? RiderUserId { get; init; }
        public int? DriverUserId { get; init; }
        public string? RiderName { get; init; }
        public string? DriverName { get; init; }
        public string? RequestStatus { get; init; }
        public string? RideStatus { get; init; }
        public string? VehicleName { get; init; }
        public string? RegistrationNumber { get; init; }
        public string? Pickup { get; init; }
        public string? Dropoff { get; init; }
        public decimal? PickupLatitude { get; init; }
        public decimal? PickupLongitude { get; init; }
        public decimal? DropoffLatitude { get; init; }
        public decimal? DropoffLongitude { get; init; }
        public DateTime? RequestedAt { get; init; }
        public DateTime? DepartureAt { get; init; }
        public int? Seats { get; init; }
        public short? LuggageBags { get; init; }
        public decimal? ApprovedFare { get; init; }
        public BookingSnapshot? Booking { get; init; }
    }

    private sealed class BookingSnapshot
    {
        public int BookingId { get; init; }
        public string? Status { get; init; }
        public DateTime? PickupTime { get; init; }
        public DateTime? DropoffTime { get; init; }
        public DateTime? ArrivedAt { get; init; }
        public List<int?> SeatNumbers { get; init; } = [];
        public decimal? LockedFare { get; init; }
        public decimal? FinalFare { get; init; }
    }
}
