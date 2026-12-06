using fyp_Humrah.Infrastructure;
using HumRah.Routing;
using System.Data;
using System.Text.Json;

using fyp_Humrah.Data;
using fyp_Humrah.Models;

using fyp_Humrah.DTOs.Booking;
using fyp_Humrah.DTOs.Matching;
using fyp_Humrah.DTOs.CostSharing;

using fyp_Humrah.Services.Booking.SeatAllocation;
using fyp_Humrah.Services.Common.RealTime;
using fyp_Humrah.Services.Common.RideTracking;
using fyp_Humrah.Services.Common.Notifications;
using fyp_Humrah.Services.Groups;
using fyp_Humrah.Services.Matching.MatchingFilters;
using fyp_Humrah.Services.Matching.RouteMatching;
using fyp_Humrah.Services.CostSharing.CostAllocation;
using fyp_Humrah.Services.CostSharing.CostFinalization;
using fyp_Humrah.Services.UserManagement.Profile;
using fyp_Humrah.Services.RideManagement.DriverRide;
using fyp_Humrah.Services.RideManagement.RideLifecycle;

using Microsoft.EntityFrameworkCore;

// Namespace conflict avoid karna
using RequestEntity = fyp_Humrah.Models.RideRequest;

namespace fyp_Humrah.Services.Booking.BookingManagement
{
    public class BookingService : IBookingService
    {
        private readonly customDbContext _db;

        private readonly IRouteMatchingService _matching;
        private readonly IRoutingService _routing;

        private readonly ISeatAllocationService _seats;

        private readonly ICostAllocationService _allocation;

        private readonly ICostFinalizationService _cost;

        private readonly IProfileService _profile;

        // IRealtimeService: transaction ke baad refresh event bhejne wali service.
        private readonly IRealtimeService _realtime;

        // Existing class mein field add karna.
        private readonly RideNotificationService _rideNotifications;
        private readonly GroupRideAccessService _groupAccess;
        private readonly IMatchingFilterService _filters;
        private readonly IRideLifecycleService _lifecycle;

        public BookingService(
            customDbContext db,
            IRouteMatchingService matching,
            IRoutingService routing,
            ISeatAllocationService seats,
            ICostAllocationService allocation,
            ICostFinalizationService cost,
            IProfileService profile,
            IRealtimeService realtime,
            RideNotificationService rideNotifications,
            GroupRideAccessService groupAccess,
            IMatchingFilterService filters,
            IRideLifecycleService lifecycle)
        {
            _db = db;
            _matching = matching;
            _routing = routing;
            _seats = seats;
            _allocation = allocation;
            _cost = cost;
            _profile = profile;
            _realtime = realtime;
            _rideNotifications = rideNotifications;
            _groupAccess = groupAccess;
            _filters = filters;
            _lifecycle = lifecycle;
        }


        // ==========================================
        // 1. ACCEPT REQUEST AND CREATE BOOKING
        // ==========================================

        public async Task<BookingResponseDto>
            AcceptRequestAsync(
                int userId,
                int requestId,
                AcceptBookingDto input,
                CancellationToken cancellationToken = default)
        {
            // Booking acceptance information validate karo
            if (input.RideRowVersion == null ||
                input.RideRowVersion.Length != 8 ||
                input.AcceptedPreferenceAgreement == null)
            {
                throw new RideOperationException(
                    400,
                    "Invalid booking acceptance information."
                );
            }

            // Request kis ride ki hai
            var requestReference =
                await _db.Set<RequestEntity>()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(r =>
                        r.RequestId == requestId,
                        cancellationToken
                    );

            if (requestReference == null ||
                !requestReference.RideShareId.HasValue)
            {
                throw new RideOperationException(
                    404,
                    "Ride request not found."
                );
            }

            var rideReference = await _db.Set<RideShare>().AsNoTracking()
                .Where(r => r.RideShareId == requestReference.RideShareId.Value)
                .Select(r => new { r.GroupId, r.DriverUserId }).SingleOrDefaultAsync(cancellationToken);
            if (rideReference == null)
                throw new RideOperationException(404, "Ride not available.");
            var groupMatch = rideReference.GroupId.HasValue &&
                requestReference.RequestStatus == "Pending" &&
                requestReference.InitiatedByUserId != userId &&
                requestReference.TripPlanId.HasValue && requestReference.RiderUserId.HasValue
                ? await _groupAccess.PrepareMatchAsync(requestReference.RideShareId.Value,
                    requestReference.TripPlanId.Value, userId, requestReference.RiderUserId,
                    _matching, cancellationToken)
                : null;

            var publicRoutes = !rideReference.GroupId.HasValue &&
                requestReference.RequestStatus == "Pending" &&
                requestReference.InitiatedByUserId != userId &&
                requestReference.TripPlanId is int publicPlanId
                ? await _groupAccess.PreparePublicRoutesAsync(requestReference.RideShareId.Value,
                    publicPlanId, userId, _matching, _routing, cancellationToken)
                : new();

            using var transaction =
                await _db.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken
                );
            // Pehle account keys, phir group, ride aur plan. Rows us ke baad dobara parho.
            var locks = new List<(HumrahWriteCoordinator.ResourceKind, int)>
            {
                (HumrahWriteCoordinator.ResourceKind.User, userId),
                (HumrahWriteCoordinator.ResourceKind.Ride, requestReference.RideShareId.Value)
            };
            if (rideReference.DriverUserId is int driverLockId && driverLockId > 0)
                locks.Add((HumrahWriteCoordinator.ResourceKind.User, driverLockId));
            if (rideReference.GroupId is int groupLockId && groupLockId > 0)
                locks.Add((HumrahWriteCoordinator.ResourceKind.Group, groupLockId));
            if ((int?)requestReference.TripPlanId is int planLockId && planLockId > 0)
                locks.Add((HumrahWriteCoordinator.ResourceKind.TripPlan, planLockId));
            if (requestReference.RiderUserId is int riderLockId && riderLockId > 0)
                locks.Add((HumrahWriteCoordinator.ResourceKind.User, riderLockId));
            await HumrahWriteCoordinator.AcquireResourcesAsync(_db, locks, cancellationToken);

            // Group lock ride lock se pehle lena.
            if (rideReference.GroupId is int groupId)
                await _groupAccess.LockGroupRowAsync(groupId, requireActive: false);

            // Ride row par update lock lena
            // Same ride ki competing acceptances serialize hongi
            var ride = await LockRideAsync(
                requestReference.RideShareId.Value,
                cancellationToken
            );

            // Transaction ke andar fresh request read karna
            var request =
                await _db.Set<RequestEntity>()
                    .FirstOrDefaultAsync(r =>
                        r.RequestId == requestId &&
                        r.RideShareId == ride.RideShareId,
                        cancellationToken
                    );

            if (request == null ||
                !request.RiderUserId.HasValue ||
                !request.TripPlanId.HasValue ||
                !ride.DriverUserId.HasValue)
            {
                throw new RideOperationException(
                    404,
                    "Ride request not found."
                );
            }

            int driverId = ride.DriverUserId.Value;

            int riderId = request.RiderUserId.Value;

            // Sirf involved users request access kar sakte hain
            if (userId != driverId && userId != riderId)
            {
                throw new RideOperationException(
                    404,
                    "Ride request not found."
                );
            }

            if (ride.DriverUserId != rideReference.DriverUserId ||
                request.RiderUserId != requestReference.RiderUserId ||
                request.TripPlanId != requestReference.TripPlanId)
                throw new RideOperationException(409, "Ride request participants or trip plan have changed.");

            if (driverId == riderId ||
                (request.InitiatedByUserId != driverId &&
                 request.InitiatedByUserId != riderId))
            {
                throw new RideOperationException(
                    409,
                    "Invalid request participants."
                );
            }

            // Kis participant ne request bheji thi
            bool riderInitiated =
                request.InitiatedByUserId == riderId;

            int recipientId = riderInitiated
                ? driverId
                : riderId;

            // Sirf receiver accept kar sakta hai
            if (userId != recipientId)
            {
                throw new RideOperationException(
                    403,
                    "Only the recipient can accept this request."
                );
            }

            // Accepted request repeat hone par new booking na banana
            if (request.RequestStatus == "Accepted")
            {
                var existingBooking =
                    await _db.Set<RideBooking>()
                        .AsNoTracking()
                        .SingleOrDefaultAsync(b =>
                            b.RequestId == requestId,
                            cancellationToken
                        );

                if (existingBooking == null)
                {
                    throw new RideOperationException(
                        409,
                        "Accepted request has no booking."
                    );
                }

                await transaction.CommitAsync(
                    cancellationToken
                );

                return await GetByIdAsync(
                    userId,
                    existingBooking.BookingId
                );
            }

            if (request.RequestStatus != "Pending")
            {
                throw new RideOperationException(
                    409,
                    "Request is no longer pending."
                );
            }

            // Confirmed retry pehle handle ho chuki hai; ab nayi booking ki audience check.
            if (ride.GroupId != rideReference.GroupId)
                throw new RideOperationException(409, "Ride group has changed.");
            await _groupAccess.RequireVisibleAsync(
                ride.RideShareId, riderId, DateTime.UtcNow, cancellationToken);

            // Latest ride version compare karna
            if (!ride.RowVersion.SequenceEqual(
                input.RideRowVersion))
            {
                throw new RideOperationException(
                    409,
                    "Ride has changed. Refresh the request preview."
                );
            }

            // Rider ka original trip plan
            var plan = await _db.Set<RiderTripPlan>()
                .FirstOrDefaultAsync(p =>
                    p.TripPlanId == request.TripPlanId &&
                    p.UserId == riderId,
                    cancellationToken
                );

            if (plan == null)
            {
                throw new RideOperationException(
                    409,
                    "Associated trip plan is unavailable."
                );
            }

            ValidateActiveJourney(ride, plan);

            // Same request se duplicate booking prevent karna
            bool bookingExists =
                await _db.Set<RideBooking>()
                    .AnyAsync(b =>
                        b.RequestId == requestId,
                        cancellationToken
                    );

            if (bookingExists)
            {
                throw new RideOperationException(
                    409,
                    "Booking already exists."
                );
            }

            // Driver verification dobara check karna
            await ValidateDriverAsync(ride);

            int requiredSeats =
                Convert.ToInt32(request.RequestedSeats);

            int luggage =
                Convert.ToInt32(request.LuggageBags);

            // Original request aur current plan same hone chahiye
            if (requiredSeats <= 0 ||
                requiredSeats != plan.RequiredSeats ||
                luggage < 0 ||
                luggage != (plan.LuggageBags ?? 0) ||
                request.PickupLatitude != plan.OriginLatitude ||
                request.PickupLongitude != plan.OriginLongitude ||
                request.DropoffLatitude != plan.DestinationLatitude ||
                request.DropoffLongitude != plan.DestinationLongitude)
            {
                throw new RideOperationException(
                    409,
                    "Trip information has changed."
                );
            }

            // Available seats dobara check karna
            int availableSeats =
                await _seats.GetAvailableSeatsAsync(
                    ride.RideShareId
                );

            if (availableSeats < requiredSeats)
            {
                throw new RideOperationException(
                    409,
                    "Not enough available seats."
                );
            }

            // Driver, rider aur existing passengers
            // ka complete matching algorithm run karna
            var match = rideReference.GroupId.HasValue
                ? await _groupAccess.RecheckMatchAsync(groupMatch, ride, plan, _filters)
                : await _groupAccess.RecheckPublicMatchAsync(publicRoutes, ride, plan, _matching, cancellationToken);

            if (match == null || match.Fare == null)
            {
                throw new RideOperationException(
                    409,
                    "Ride is no longer compatible."
                );
            }

            // Request ka original agreement read karna
            var savedAgreement = ReadAgreement(
                request.PreferenceAgreementJson
            );

            // Sender aur receiver dono ka agreement
            // latest server agreement ke equal hona chahiye
            if (!SameAgreement(
                    savedAgreement,
                    match.PreferenceAgreement) ||
                !SameAgreement(
                    input.AcceptedPreferenceAgreement,
                    match.PreferenceAgreement))
            {
                throw new RideOperationException(
                    409,
                    "Journey agreement has changed."
                );
            }

            // Fare aur route positions request se consistent hon
            ValidateRoutePositions(request, match);

            // Rider ki accepted maximum validate karna
            if (riderInitiated)
            {
                // Driver rider ki fare limit change nahi kar sakta
                if (input.MaximumAcceptedAmount.HasValue)
                {
                    throw new RideOperationException(
                        400,
                        "Driver cannot change rider fare consent."
                    );
                }
            }
            else
            {
                // Driver invitation accept karte waqt
                // rider apni maximum contribution accept karega
                if (!input.MaximumAcceptedAmount.HasValue)
                {
                    throw new RideOperationException(
                        400,
                        "Rider must accept a maximum contribution."
                    );
                }

                await _cost.CreateEstimateAsync(
                    requestId,
                    match.Fare,
                    input.MaximumAcceptedAmount.Value
                );

                // Cost record same transaction mein save karna
                await _db.SaveChangesAsync(
                    cancellationToken
                );
            }

            // Latest fare rider ki consent ke andar lock karna
            await _cost.LockAsync(
                requestId,
                match.Fare
            );

            // Routing mein time laga ho toh expiry dobara check karna
            ValidateActiveJourney(ride, plan);

            // New booking create karna
            RideBooking booking = new RideBooking
            {
                RequestId = requestId,

                RideShareId = ride.RideShareId,

                RiderUserId = riderId,

                BookingStatus = "Confirmed",

                ConfirmedAt = DateTime.UtcNow,

                ScheduledPickupAt =
                    match.EstimatedPickupAt.UtcDateTime,

                PickupTime = null,

                DropoffTime = null
            };

            _db.Set<RideBooking>().Add(booking);

            // SQL Server se booking ID generate karna
            await _db.SaveChangesAsync(
                cancellationToken
            );

            // Booking ko required seats allocate karna
            await _seats.AllocateAsync(
                ride.RideShareId,
                booking.BookingId,
                requiredSeats
            );

            // Passenger pickup aur dropoff stops save karna
            AddPassengerStops(
                request,
                booking,
                match
            );

            // Request aur rider plan ki states update karna
            request.RequestStatus = "Accepted";

            plan.PlanStatus = "Matched";

            // Isi trip plan ki doosri pending requests close karna
            var otherRequests =
                await _db.Set<RequestEntity>()
                    .Where(r =>
                        r.TripPlanId == plan.TripPlanId &&
                        r.RequestId != requestId &&
                        r.RequestStatus == "Pending"
                    )
                    .ToListAsync(cancellationToken);

            foreach (var other in otherRequests)
            {
                other.RequestStatus = "Cancelled";
            }

            // Parent ride ki rowversion update karna
            TouchRide(ride);

            await _db.SaveChangesAsync(
                cancellationToken
            );

            // Stops ko original route position ke mutabiq arrange karna
            await RemainingRideStops.ReorderAsync(_db,
                ride.RideShareId
            );

            // Tamam confirmed passengers ki contribution recalculate
            await RecalculateCostsAsync(
                ride,
                (decimal)match.TotalDetourKm
            );

            // Final database changes save karna
            await _db.SaveChangesAsync(
                cancellationToken
            );

            // Booking confirmed hone par driver aur rider ko inbox item.
            await _rideNotifications.BookingConfirmedAsync(ride, booking);
            await _db.SaveChangesAsync();

            // Puri booking aik saath confirm karna
            await transaction.CommitAsync(
                cancellationToken
            );

            // Booking, seats aur fares aik transaction mein confirm ho gaye.
            await _realtime.BookingChangedAsync(booking.BookingId);

            return await GetByIdAsync(
                userId,
                booking.BookingId
            );
        }


        // ==========================================
        // 2. GET MY BOOKINGS
        // ==========================================

        public async Task<List<BookingResponseDto>>
            GetMyBookingsAsync(int userId)
        {
            // Driver aur rider dono ki bookings
            var ids = await _db.Set<RideBooking>()
                .AsNoTracking()
                .Where(b =>
                    b.RiderUserId == userId ||
                    _db.Set<RideShare>().Any(r =>
                        r.RideShareId == b.RideShareId &&
                        r.DriverUserId == userId
                    )
                )
                .OrderByDescending(b => b.ConfirmedAt)
                .ThenByDescending(b => b.BookingId)
                .Select(b => b.BookingId)
                .ToListAsync();

            List<BookingResponseDto> result =
                new List<BookingResponseDto>();

            foreach (int id in ids)
            {
                result.Add(
                    await GetByIdAsync(userId, id)
                );
            }

            return result;
        }


        // ==========================================
        // 3. GET SPECIFIC BOOKING
        // ==========================================

        public async Task<BookingResponseDto>
            GetByIdAsync(
                int userId,
                int bookingId)
        {
            var booking = await _db.Set<RideBooking>()
                .AsNoTracking()
                .FirstOrDefaultAsync(b =>
                    b.BookingId == bookingId
                );

            if (booking == null)
            {
                throw new RideOperationException(
                    404,
                    "Booking not found."
                );
            }

            var ride = await _db.Set<RideShare>()
                .AsNoTracking()
                .FirstOrDefaultAsync(r =>
                    r.RideShareId == booking.RideShareId
                );

            // Unrelated user booking access nahi kar sakta
            if (ride == null ||
                (ride.DriverUserId != userId &&
                 booking.RiderUserId != userId))
            {
                throw new RideOperationException(
                    404,
                    "Booking not found."
                );
            }

            var request = await _db.Set<RequestEntity>()
                .AsNoTracking()
                .FirstOrDefaultAsync(r =>
                    r.RequestId == booking.RequestId &&
                    r.RideShareId == booking.RideShareId &&
                    r.RiderUserId == booking.RiderUserId
                );

            if (request == null)
            {
                throw new RideOperationException(
                    409,
                    "Associated request is unavailable."
                );
            }

            var cost =
                await _db.Set<RideCostCalculation>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(c =>
                        c.RequestId == request.RequestId
                    );

            // Current allocated seats retrieve karna
            var seatNumbers =
                await _db.Set<RideSeat>()
                    .AsNoTracking()
                    .Where(s =>
                        s.RideShareId == ride.RideShareId &&
                        s.BookingId == bookingId &&
                        s.SeatNumber.HasValue
                    )
                    .OrderBy(s => s.SeatNumber)
                    .Select(s => s.SeatNumber!.Value)
                    .ToListAsync();

            return new BookingResponseDto
            {
                BookingId = booking.BookingId,

                RequestId = request.RequestId,

                RideShareId = ride.RideShareId,

                TripPlanId =
                    Convert.ToInt32(request.TripPlanId),

                DriverUserId =
                    Convert.ToInt32(ride.DriverUserId),

                RiderUserId =
                    Convert.ToInt32(booking.RiderUserId),

                BookingStatus =
                    booking.BookingStatus ?? "",

                PickupLocation =
                    request.PickupLocation ?? "",

                DropoffLocation =
                    request.DropoffLocation ?? "",

                ConfirmedAt =
                    AsUtc(booking.ConfirmedAt),

                ScheduledPickupAt =
                    AsUtc(booking.ScheduledPickupAt),

                PickupTime =
                    AsUtc(booking.PickupTime),

                DropoffTime =
                    AsUtc(booking.DropoffTime),

                SeatNumbers = seatNumbers,
                PreferenceAgreement = ReadAgreementForDisplay(
    request.PreferenceAgreementJson
),

                EstimatedAmount =
                    cost?.EstimatedAmount,

                MaximumAcceptedAmount =
                    cost?.MaximumAcceptedAmount,

                LockedAmount =
                    cost?.LockedAmount,

                CurrentAmount =
                    cost?.CurrentAmount,

                FinalAmount =
                    cost?.FinalAmount,

                CalculationStatus =
                    cost?.CalculationStatus,

                CanCancel =
                    booking.BookingStatus == "Confirmed" &&
                    booking.PickupTime == null &&
                    ride.RideStatus == "Scheduled" &&
                    ride.DepartureTime > DateTime.UtcNow
            };
        }


        // ==========================================
        // 4. CANCEL CONFIRMED BOOKING
        // ==========================================

        public async Task CancelAsync(int userId, int bookingId)
        {
            // Sirf ride ID resolve karni hai; lifecycle ownership aur transaction sambhalegi.
            var rideId = await _db.Set<RideBooking>().AsNoTracking()
                .Where(b => b.BookingId == bookingId)
                .Select(b => b.RideShareId)
                .SingleOrDefaultAsync();
            if (!rideId.HasValue)
                throw new RideOperationException(404, "Booking not found.");

            await _lifecycle.ChangePassengerAsync(userId, rideId.Value, bookingId, "cancel");
        }


        // ==========================================
        // 5. SQL SERVER RIDE LOCK
        // ==========================================

        private async Task<RideShare> LockRideAsync(
            int rideId,
            CancellationToken cancellationToken)
        {
            // UPDLOCK doosri competing update ko wait karwata hai
            // HOLDLOCK transaction complete hone tak lock rakhta hai
            var ride = await _db.Set<RideShare>()
                .FromSqlInterpolated($@"
                    SELECT *
                    FROM dbo.RideShare WITH (UPDLOCK, HOLDLOCK)
                    WHERE RideShareId = {rideId}
                ")
                .SingleOrDefaultAsync(
                    cancellationToken
                );

            if (ride == null)
            {
                throw new RideOperationException(
                    404,
                    "Ride not found."
                );
            }

            return ride;
        }


        // ==========================================
        // 6. DRIVER ELIGIBILITY RECHECK
        // ==========================================

        private async Task ValidateDriverAsync(
            RideShare ride)
        {
            if (!ride.DriverUserId.HasValue ||
                !ride.VehicleId.HasValue ||
                !ride.DepartureTime.HasValue)
            {
                throw new RideOperationException(
                    409,
                    "Invalid driver or vehicle."
                );
            }

            int driverId = ride.DriverUserId.Value;

            var profile =
                await _profile.GetMyProfileAsync(
                    driverId
                );

            // Existing ride ki booking mode par depend nahi karti. Vehicle neeche verify hoti hai.
            if (profile == null || !profile.DriverVerified || profile.EmergencyContactCount < 1)
            {
                throw new RideOperationException(
                    409,
                    "Driver is no longer eligible."
                );
            }

            // Selected vehicle verify karna
            var vehicle = await fyp_Humrah.Services.VehicleManagement.VehicleEligibility.Query(_db)
                .AsNoTracking()
                .FirstOrDefaultAsync(v =>
                    v.VehicleId == ride.VehicleId &&
                    v.UserId == driverId &&
                    v.IsVerified == true
                );

            if (vehicle == null ||
                !vehicle.PassengerCapacity.HasValue)
            {
                throw new RideOperationException(
                    409,
                    "Vehicle is unavailable or unverified."
                );
            }

            int offeredSeats =
                await _db.Set<RideSeat>()
                    .CountAsync(s =>
                        s.RideShareId == ride.RideShareId
                    );

            if (offeredSeats > vehicle.PassengerCapacity.Value)
            {
                throw new RideOperationException(
                    409,
                    "Ride exceeds verified vehicle capacity."
                );
            }

            // Pakistan date ke hisaab se licence expiry
            DateOnly departureDate =
                DateOnly.FromDateTime(
                    ride.DepartureTime.Value.AddHours(5)
                );

            bool validLicense =
                await _db.Set<DriverDocument>()
                    .AnyAsync(d =>
                        d.UserId == driverId &&
                        d.DocumentType == "LICENSE" &&
                        d.VerificationStatus == "Approved" &&
                        d.ExpiryDate.HasValue &&
                        d.ExpiryDate.Value >= departureDate
                    );

            if (!validLicense)
            {
                throw new RideOperationException(
                    409,
                    "Driver license is invalid for this journey."
                );
            }
        }


        // ==========================================
        // 7. VALIDATE ACTIVE JOURNEY
        // ==========================================

        private static void ValidateActiveJourney(
            RideShare ride,
            RiderTripPlan plan)
        {
            DateTime now = DateTime.UtcNow;

            if (ride.RideStatus != "Scheduled" ||
                !ride.DepartureTime.HasValue ||
                ride.DepartureTime.Value <= now ||
                plan.PlanStatus != "Active" ||
                !plan.ExpiresAt.HasValue ||
                plan.ExpiresAt.Value <= now ||
                !plan.DepartureWindowStart.HasValue ||
                !plan.DepartureWindowEnd.HasValue ||
                plan.DepartureWindowEnd.Value <= now)
            {
                throw new RideOperationException(
                    409,
                    "Ride or trip plan is no longer available."
                );
            }
        }


        // ==========================================
        // 8. VALIDATE ORIGINAL ROUTE POSITIONS
        // ==========================================

        private static void ValidateRoutePositions(
            RequestEntity request,
            RideMatchDto match)
        {
            if (!request.PickupRouteKm.HasValue ||
                !request.DropoffRouteKm.HasValue)
            {
                throw new RideOperationException(
                    409,
                    "Request route positions are unavailable."
                );
            }

            decimal pickup =
                (decimal)match.PickupRouteKm;

            decimal dropoff =
                (decimal)match.DropOffRouteKm;

            // Original agreement ki route positions preserve karna
            if (dropoff <= pickup ||
                Math.Abs(
                    request.PickupRouteKm.Value - pickup
                ) > 0.001m ||
                Math.Abs(
                    request.DropoffRouteKm.Value - dropoff
                ) > 0.001m)
            {
                throw new RideOperationException(
                    409,
                    "Route positions have changed. Create a new request."
                );
            }
        }


        // ==========================================
        // 9. ADD PASSENGER STOPS
        // ==========================================

        private void AddPassengerStops(
            RequestEntity request,
            RideBooking booking,
            RideMatchDto match)
        {
            // Passenger pickup stop
            Stopover pickup = new Stopover
            {
                RideShareId = booking.RideShareId,

                BookingId = booking.BookingId,

                LocationName = request.PickupLocation,

                Latitude = request.PickupLatitude,

                Longitude = request.PickupLongitude,

                RouteKm = request.PickupRouteKm,

                StopType = "Pickup",

                EstimatedArrivalTime =
                    match.EstimatedPickupAt.UtcDateTime
            };

            // Passenger dropoff stop
            Stopover dropoff = new Stopover
            {
                RideShareId = booking.RideShareId,

                BookingId = booking.BookingId,

                LocationName = request.DropoffLocation,

                Latitude = request.DropoffLatitude,

                Longitude = request.DropoffLongitude,

                RouteKm = request.DropoffRouteKm,

                StopType = "Dropoff",

                EstimatedArrivalTime =
                    match.EstimatedDropOffAt.UtcDateTime
            };

            _db.Set<Stopover>().Add(pickup);

            _db.Set<Stopover>().Add(dropoff);
        }


        // ==========================================
        // 10. REORDER JOURNEY STOPS
        // ==========================================



        // ==========================================
        // 11. RECALCULATE PASSENGER CONTRIBUTIONS
        // ==========================================

        private async Task RecalculateCostsAsync(
            RideShare ride,
            decimal totalDetourKm)
        {
            if (!ride.JourneyCost.HasValue ||
                !ride.RouteDistanceKm.HasValue ||
                !ride.DetourToleranceKm.HasValue)
            {
                throw new RideOperationException(
                    409,
                    "Journey cost information is missing."
                );
            }

            // Allocated seats ko booking ke hisaab se group karna
            var occupiedSeats =
                await _db.Set<RideSeat>()
                    .AsNoTracking()
                    .Where(s =>
                        s.RideShareId == ride.RideShareId &&
                        s.BookingId.HasValue
                    )
                    .ToListAsync();

            var groups = occupiedSeats
                .GroupBy(s => s.BookingId!.Value);

            List<PassengerCostInputDto> passengers =
                new List<PassengerCostInputDto>();

            Dictionary<int, int> requestIds =
                new Dictionary<int, int>();

            foreach (var group in groups)
            {
                var booking =
                    await _db.Set<RideBooking>()
                        .AsNoTracking()
                        .FirstOrDefaultAsync(b =>
                            b.BookingId == group.Key &&
                            b.RideShareId == ride.RideShareId &&
                            b.BookingStatus == "Confirmed"
                        );

                if (booking == null)
                {
                    throw new RideOperationException(
                        409,
                        "Invalid seat allocation."
                    );
                }

                var request =
                    await _db.Set<RequestEntity>()
                        .AsNoTracking()
                        .FirstOrDefaultAsync(r =>
                            r.RequestId == booking.RequestId &&
                            r.RideShareId == ride.RideShareId &&
                            r.RiderUserId == booking.RiderUserId &&
                            r.RequestStatus == "Accepted"
                        );

                if (request == null ||
                    !request.TripPlanId.HasValue ||
                    !request.PickupRouteKm.HasValue ||
                    !request.DropoffRouteKm.HasValue)
                {
                    throw new RideOperationException(
                        409,
                        "Invalid passenger cost information."
                    );
                }

                int planId = request.TripPlanId.Value;

                passengers.Add(
                    new PassengerCostInputDto
                    {
                        TripPlanId = planId,

                        PickupRouteKm =
                            request.PickupRouteKm.Value,

                        DropoffRouteKm =
                            request.DropoffRouteKm.Value,

                        Seats = group.Count()
                    }
                );

                if (!requestIds.TryAdd(
                    planId,
                    request.RequestId))
                {
                    throw new RideOperationException(
                        409,
                        "Duplicate booked trip plan."
                    );
                }
            }

            // Passenger related detour ki eligible distance
            decimal eligibleDetourKm = Math.Min(
                totalDetourKm,
                ride.DetourToleranceKm.Value
            );

            // Lecture 43 ka allocation algorithm reuse karna
            var result = _allocation.Allocate(
                ride.RouteDistanceKm.Value,
                ride.JourneyCost.Value,
                totalDetourKm,
                eligibleDetourKm,
                passengers
            );

            // Har passenger ka current amount update karna
            foreach (var passenger in result.Passengers)
            {
                await _cost.RecalculateCurrentAsync(
                    requestIds[passenger.TripPlanId],
                    passenger
                );
            }

            // Cost service khud locked price cap enforce karegi
        }


        // ==========================================
        // 12. UPDATE RIDE ROWVERSION
        // ==========================================

        private void TouchRide(RideShare ride)
        {
            // Child records change hone par parent rowversion
            // automatic change nahi hoti
            // Is liye parent row ko update karna zaroori hai

            _db.Entry(ride)
                .Property(r => r.DepartureTime)
                .IsModified = true;
        }


        // ==========================================
        // 13. PREFERENCE AGREEMENT HELPERS
        // ==========================================

        // Database mein saved agreement retrieve karo
        private static Dictionary<int, bool> ReadAgreement(
            string? json)
        {
            // Missing agreement reject karna
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new RideOperationException(
                    409,
                    "Journey agreement is missing."
                );
            }

            try
            {
                var result = JsonSerializer.Deserialize<
                    Dictionary<int, bool>>(json);

                // Null agreement invalid hai
                if (result == null)
                {
                    throw new RideOperationException(
                        409,
                        "Journey agreement is invalid."
                    );
                }

                // Empty dictionary bhi valid hai
                return result;
            }
            catch (JsonException)
            {
                throw new RideOperationException(
                    409,
                    "Journey agreement is invalid."
                );
            }
        }
        // Sirf existing booking display karne ke liye
        private static Dictionary<int, bool> ReadAgreementForDisplay(
            string? json)
        {
            // Purane records mein agreement missing ho sakta hai
            if (string.IsNullOrWhiteSpace(json))
            {
                return new Dictionary<int, bool>();
            }

            // Existing agreement validate karke return karo
            return ReadAgreement(json);
        }
        private static bool SameAgreement(
            Dictionary<int, bool> first,
            Dictionary<int, bool> second)
        {
            if (first.Count != second.Count)
            {
                return false;
            }

            foreach (var item in first)
            {
                if (!second.TryGetValue(
                    item.Key,
                    out bool value) ||
                    value != item.Value)
                {
                    return false;
                }
            }

            return true;
        }


        // ==========================================
        // 14. UTC TIMESTAMP HELPER
        // ==========================================

        private static DateTimeOffset? AsUtc(
            DateTime? value)
        {
            if (!value.HasValue)
            {
                return null;
            }

            return new DateTimeOffset(
                DateTime.SpecifyKind(
                    value.Value,
                    DateTimeKind.Utc
                )
            );
        }
    }
}
