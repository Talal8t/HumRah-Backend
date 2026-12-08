using fyp_Humrah.Infrastructure;
using System.Data;
using System.Text.Json;

using fyp_Humrah.Data;
using fyp_Humrah.Models;

using fyp_Humrah.DTOs.RideRequest;
using fyp_Humrah.DTOs.Matching;

using fyp_Humrah.Services.Matching.RouteMatching;
using fyp_Humrah.Services.Common.RealTime;
using fyp_Humrah.Services.Common.Notifications;
using fyp_Humrah.Services.Groups;
using fyp_Humrah.Services.Matching.MatchingFilters;
using fyp_Humrah.Services.CostSharing.CostFinalization;
using fyp_Humrah.Services.RideManagement.DriverRide;

using HumRah.Routing;

using Microsoft.EntityFrameworkCore;

// Model aur namespace ke same naam ka conflict avoid karna
using RequestEntity = fyp_Humrah.Models.RideRequest;

namespace fyp_Humrah.Services.Booking.RideRequest
{
    public class RideRequestService : IRideRequestService
    {
        private readonly customDbContext _db;
        private readonly TimeProvider _clock;
        private DateTime Now => _clock.GetUtcNow().UtcDateTime;

        private readonly IRouteMatchingService _matching;
        private readonly IRoutingService _routing;

        private readonly ICostFinalizationService _costService;

        // IRealtimeService: transaction ke baad refresh event bhejne wali service.
        private readonly IRealtimeService _realtime;

        // Existing class mein field add karna.
        private readonly RideNotificationService _rideNotifications;
        private readonly GroupRideAccessService _groupAccess;
        private readonly IMatchingFilterService _filters;

        public RideRequestService(
            customDbContext db,
            IRouteMatchingService matching,
            IRoutingService routing,
            ICostFinalizationService costService,
            IRealtimeService realtime,
            RideNotificationService rideNotifications,
            GroupRideAccessService groupAccess,
            IMatchingFilterService filters, TimeProvider? clock = null)
        {
            _db = db;
            _clock = clock ?? TimeProvider.System;
            _matching = matching;
            _routing = routing;
            _costService = costService;
            _realtime = realtime;
            _rideNotifications = rideNotifications;
            _groupAccess = groupAccess;
            _filters = filters;
        }


        // ==========================================
        // 1. CREATE REQUEST OR INVITATION
        // ==========================================

        public async Task<RideRequestResponseDto> CreateAsync(
            int userId,
            CreateRideRequestDto request,
            CancellationToken cancellationToken = default)
        {
            // Request ki basic information validate karna
            if (request.RideShareId <= 0 ||
                request.TripPlanId <= 0 ||
                request.RideRowVersion == null ||
                request.RideRowVersion.Length != 8 ||
                request.AcceptedPreferenceAgreement == null)
            {
                throw new RideOperationException(
                    400,
                    "Invalid ride request information."
                );
            }

            // Group ka reference pehle read karna; transaction mein dobara verify hoga.
            var rideReference = await _db.Set<RideShare>().AsNoTracking()
                .Where(r => r.RideShareId == request.RideShareId)
                .Select(r => new { r.GroupId, r.DriverUserId }).SingleOrDefaultAsync(cancellationToken);
            if (rideReference == null)
                throw new RideOperationException(404, "Ride not available.");
            var groupMatch = rideReference.GroupId.HasValue
                ? await _groupAccess.PrepareMatchAsync(request.RideShareId,
                    request.TripPlanId, userId, null, _matching, cancellationToken)
                : null;

            var planOwnerId = await _db.Set<RiderTripPlan>().AsNoTracking()
                .Where(p => p.TripPlanId == request.TripPlanId)
                .Select(p => p.UserId).SingleOrDefaultAsync(cancellationToken);
            var publicRoutes = !rideReference.GroupId.HasValue
                ? await _groupAccess.PreparePublicRoutesAsync(request.RideShareId,
                    request.TripPlanId, userId, _matching, _routing, cancellationToken)
                : new();

            // Request aur fare aik transaction mein save hon
            using var transaction =
                await _db.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken
                );
            // Pehle account keys, phir group, ride aur plan. Rows us ke baad dobara parho.
            var locks = new List<(HumrahWriteCoordinator.ResourceKind, int)>
            {
                (HumrahWriteCoordinator.ResourceKind.User, userId),
                (HumrahWriteCoordinator.ResourceKind.Ride, request.RideShareId)
            };
            if (rideReference.DriverUserId is int driverLockId && driverLockId > 0)
                locks.Add((HumrahWriteCoordinator.ResourceKind.User, driverLockId));
            if (rideReference.GroupId is int groupLockId && groupLockId > 0)
                locks.Add((HumrahWriteCoordinator.ResourceKind.Group, groupLockId));
            if ((int?)request.TripPlanId is int planLockId && planLockId > 0)
                locks.Add((HumrahWriteCoordinator.ResourceKind.TripPlan, planLockId));
            if (planOwnerId is int riderLockId && riderLockId > 0)
                locks.Add((HumrahWriteCoordinator.ResourceKind.User, riderLockId));
            await HumrahWriteCoordinator.AcquireResourcesAsync(_db, locks, cancellationToken);

            // Group lock ride lock se pehle lena.
            if (rideReference.GroupId is int groupId)
                await _groupAccess.LockGroupRowAsync(groupId, requireActive: false);

            // Driver ki published ride retrieve karna
            var ride = await _db.Set<RideShare>()
                .FromSqlInterpolated($@"SELECT * FROM dbo.RideShare WITH (UPDLOCK,HOLDLOCK)
                    WHERE RideShareId = {request.RideShareId}")
                .AsNoTracking()
                .FirstOrDefaultAsync(r =>
                    r.RideShareId == request.RideShareId,
                    cancellationToken
                );

            // Rider ka trip plan retrieve karna
            var plan = await _db.Set<RiderTripPlan>()
                .AsNoTracking()
                .FirstOrDefaultAsync(p =>
                    p.TripPlanId == request.TripPlanId,
                    cancellationToken
                );

            if (ride == null ||
                plan == null ||
                !ride.DriverUserId.HasValue ||
                !plan.UserId.HasValue)
            {
                throw new RideOperationException(
                    404,
                    "Ride or trip plan not found."
                );
            }

            int driverId = ride.DriverUserId.Value;

            int riderId = plan.UserId.Value;

            // Logged-in user driver ya rider hona chahiye
            if (userId != driverId &&
                userId != riderId)
            {
                throw new RideOperationException(
                    404,
                    "Ride or trip plan not found."
                );
            }

            // User apne aap ko request nahi bhej sakta
            if (driverId == riderId)
            {
                throw new RideOperationException(
                    400,
                    "You cannot request your own ride."
                );
            }

            bool riderInitiated = userId == riderId;

            if (ride.GroupId != rideReference.GroupId)
                throw new RideOperationException(409, "Ride group has changed.");
            await _groupAccess.RequireVisibleAsync(
                ride.RideShareId, riderId, Now, cancellationToken);

            // Ride preview ke baad change toh nahi hui
            if (ride.RowVersion == null ||
                !ride.RowVersion.SequenceEqual(
                    request.RideRowVersion))
            {
                throw new RideOperationException(
                    409,
                    "Ride has changed. Refresh your matches."
                );
            }

            // Duplicate pending request prevent karna
            bool duplicate = await _db.Set<RequestEntity>()
                .AnyAsync(r =>
                    r.RideShareId == ride.RideShareId &&
                    r.RiderUserId == riderId &&
                    (
                        r.RequestStatus == "Pending" ||
                        r.RequestStatus == "Accepted"
                    ),
                    cancellationToken
                );

            if (duplicate)
            {
                throw new RideOperationException(
                    409,
                    "A request or booking already exists."
                );
            }

            // Fresh matching algorithm run karna
            var match = rideReference.GroupId.HasValue
                ? await _groupAccess.RecheckMatchAsync(groupMatch, ride, plan, _filters)
                : await _groupAccess.RecheckPublicMatchAsync(publicRoutes, ride, plan, _matching, cancellationToken);

            if (match == null ||
                match.Fare == null)
            {
                throw new RideOperationException(
                    409,
                    "Ride and trip plan are no longer compatible."
                );
            }

            // Frontend ki accepted preferences aur
            // server agreement exactly same honi chahiye
            if (!SameAgreement(
                    request.AcceptedPreferenceAgreement,
                    match.PreferenceAgreement))
            {
                throw new RideOperationException(
                    409,
                    "Journey preferences have changed."
                );
            }

            // Rider ki fare consent validate karna
            if (riderInitiated)
            {
                if (!request.MaximumAcceptedAmount.HasValue)
                {
                    throw new RideOperationException(
                        400,
                        "Rider must accept a maximum contribution."
                    );
                }

                decimal maximum =
                    request.MaximumAcceptedAmount.Value;

                if (maximum < match.Fare.EstimatedAmount ||
                    maximum > match.Fare.MaximumAmount ||
                    maximum != Math.Round(maximum, 2))
                {
                    throw new RideOperationException(
                        409,
                        "Fare has changed or accepted maximum is invalid."
                    );
                }
            }
            else
            {
                // Driver rider ki taraf se fare accept nahi kar sakta
                if (request.MaximumAcceptedAmount.HasValue)
                {
                    throw new RideOperationException(
                        400,
                        "Only the rider can accept the fare."
                    );
                }
            }

            // Request save karne se pehle expiry dobara check karna
            DateTime now = Now;

            if (ride.DepartureTime <= now ||
                plan.ExpiresAt <= now ||
                plan.DepartureWindowEnd <= now)
            {
                throw new RideOperationException(
                    409,
                    "Ride or trip plan has expired."
                );
            }

            // New request entity banana
            RequestEntity entity = new RequestEntity();

            entity.RideShareId =
                ride.RideShareId;

            entity.TripPlanId =
                plan.TripPlanId;

            entity.RiderUserId =
                riderId;

            entity.InitiatedByUserId =
                userId;

            // Rider trip plan ki actual locations
            entity.PickupLocation =
                plan.Origin;

            entity.DropoffLocation =
                plan.Destination;

            entity.PickupLatitude =
                plan.OriginLatitude;

            entity.PickupLongitude =
                plan.OriginLongitude;

            entity.DropoffLatitude =
                plan.DestinationLatitude;

            entity.DropoffLongitude =
                plan.DestinationLongitude;

            // Original driver route par pickup position
            entity.PickupRouteKm =
                Math.Round(
                    (decimal)match.PickupRouteKm,
                    3
                );

            // Original driver route par dropoff position
            entity.DropoffRouteKm =
                Math.Round(
                    (decimal)match.DropOffRouteKm,
                    3
                );

            entity.RequestedSeats =
                plan.RequiredSeats!.Value;

            entity.LuggageBags =
                plan.LuggageBags ?? 0;

            // Server ka confirmed proposal save karna
            entity.PreferenceAgreementJson =
                JsonSerializer.Serialize(
                    match.PreferenceAgreement
                );

            entity.RequestStatus =
                "Pending";

            entity.RequestedAt =
                now;

            // Request database mein add karna
            _db.Set<RequestEntity>().Add(entity);

            // RequestId generate karne ke liye save karna
            await _db.SaveChangesAsync(cancellationToken);

            // Dono directions ka authoritative estimate save karo.
            // Driver invitation mein rider ki accepted maximum abhi null rahegi.
            var calculation = await _costService.CreateEstimateAsync(
                entity.RequestId, match.Fare,
                riderInitiated ? request.MaximumAcceptedAmount : null);
            await _db.SaveChangesAsync(cancellationToken);

            // Request aur notification dono same transaction mein commit hon.
            await _rideNotifications.RequestAsync(entity, ride, "created");
            await _db.SaveChangesAsync();
            // Existing CommitAsync follows; do not add a duplicate commit.
            // Dono database operations commit karna
            await transaction.CommitAsync(
                cancellationToken
            );

            // Request database mein commit ho gayi, ab dono users ko hint.
            await _realtime.RequestChangedAsync(entity.RequestId);

            return await GetByIdAsync(userId, entity.RequestId);
        }


        // ==========================================
        // 2. GET ALL MY REQUESTS
        // ==========================================

        public async Task<List<RideRequestResponseDto>>
    GetMyRequestsAsync(int userId)
        {
            var requests = await _db.Set<RequestEntity>()
                .AsNoTracking()

                // Sirf logged-in user ki requests
                .Where(r =>
                    r.RiderUserId == userId ||
                    _db.Set<RideShare>().Any(ride =>
                        ride.RideShareId == r.RideShareId &&
                        ride.DriverUserId == userId
                    )
                )

                // Incomplete historical accepted/rejected
                // requests ko current list se exclude karo
                .Where(r =>
                    r.TripPlanId != null ||
                    (r.RequestStatus != "Accepted" &&
                     r.RequestStatus != "Rejected")
                )

                .OrderByDescending(r => r.RequestedAt)
                .ThenByDescending(r => r.RequestId)
                .ToListAsync();

            List<RideRequestResponseDto> result =
                new List<RideRequestResponseDto>();

            foreach (var request in requests)
            {
                result.Add(
                    await GetByIdAsync(
                        userId,
                        request.RequestId
                    )
                );
            }

            return result;
        }


        // ==========================================
        // 3. GET SPECIFIC REQUEST
        // ==========================================

        public async Task<RideRequestResponseDto> GetByIdAsync(
            int userId,
            int requestId)
        {
            var data =
                await LoadAuthorizedRequestAsync(
                    userId,
                    requestId
                );

            // Request ki saved fare information
            var calculation =
                await _db.Set<RideCostCalculation>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(c =>
                        c.RequestId == requestId
                    );

            var response = MapResponse(data.Request, data.Ride, data.Plan, calculation, userId);
            // Sirf authorized journey participants ke public display names chahiye.
            var names = await _db.Set<User>().AsNoTracking()
                .Where(u => u.UserId == data.Request.RiderUserId || u.UserId == data.Ride.DriverUserId)
                .Select(u => new { u.UserId, u.FullName }).ToDictionaryAsync(u => u.UserId);
            if (names.TryGetValue(data.Request.RiderUserId!.Value, out var rider))
                response.RiderName = rider.FullName ?? "";
            if (names.TryGetValue(data.Ride.DriverUserId!.Value, out var driver))
                response.DriverName = driver.FullName ?? "";
            response.BookingId = await _db.Set<RideBooking>().AsNoTracking()
                .Where(b => b.RequestId == requestId).Select(b => (int?)b.BookingId).FirstOrDefaultAsync();
            return response;
        }


        // ==========================================
        // 4. GET FRESH ACCEPTANCE PREVIEW
        // ==========================================

        public async Task<RideMatchDto> PreviewAsync(
            int userId,
            int requestId,
            CancellationToken cancellationToken = default)
        {
            var data =
                await LoadAuthorizedRequestAsync(
                    userId,
                    requestId
                );

            // Sirf valid pending request preview karna
            if (GetEffectiveStatus(
                    data.Request,
                    data.Ride,
                    data.Plan) != "Pending")
            {
                throw new RideOperationException(
                    409,
                    "Request is no longer pending."
                );
            }

            // Preview sirf actual rider ki current audience eligibility par.
            await _groupAccess.RequireVisibleAsync(data.Ride.RideShareId,
                data.Plan.UserId!.Value, Now, cancellationToken);

            // Latest route, seats, preferences aur fare
            var match = await _matching.EvaluateAsync(
                data.Ride,
                data.Plan,
                cancellationToken
            );

            await _groupAccess.RequireVisibleAsync(data.Ride.RideShareId,
                data.Plan.UserId.Value, Now, cancellationToken);

            if (match == null ||
                match.Fare == null)
            {
                throw new RideOperationException(
                    409,
                    "Request is no longer compatible."
                );
            }

            // Original proposed preference agreement
            var savedAgreement = ReadAgreement(
                data.Request.PreferenceAgreementJson
            );

            // Agreement change ho toh silently accept nahi karna
            if (!SameAgreement(
                    savedAgreement,
                    match.PreferenceAgreement))
            {
                throw new RideOperationException(
                    409,
                    "Journey agreement has changed. Create a new request."
                );
            }

            // Rider initiated request ki fare limit
            if (data.Request.InitiatedByUserId ==
                data.Request.RiderUserId)
            {
                var cost =
                    await _db.Set<RideCostCalculation>()
                        .AsNoTracking()
                        .SingleOrDefaultAsync(c =>
                            c.RequestId == requestId
                        );

                if (cost == null ||
                    !cost.MaximumAcceptedAmount.HasValue ||
                    match.Fare.EstimatedAmount >
                        cost.MaximumAcceptedAmount.Value)
                {
                    throw new RideOperationException(
                        409,
                        "Latest fare exceeds rider consent."
                    );
                }

                // Pehle se accepted maximum bhi respect karna
                match.Fare.MaximumAmount =
                    Math.Min(
                        match.Fare.MaximumAmount,
                        cost.MaximumAcceptedAmount.Value
                    );
            }

            return match;
        }


        // ==========================================
        // 5. REJECT REQUEST
        // ==========================================

        public async Task RejectAsync(
            int userId,
            int requestId)
        {
            await ChangePendingStatusAsync(
                userId,
                requestId,
                "Rejected"
            );
        }


        // ==========================================
        // 6. CANCEL REQUEST
        // ==========================================

        public async Task CancelAsync(
            int userId,
            int requestId)
        {
            await ChangePendingStatusAsync(
                userId,
                requestId,
                "Cancelled"
            );
        }


        // ==========================================
        // 7. CHANGE PENDING REQUEST STATUS
        // ==========================================

        private async Task ChangePendingStatusAsync(
            int userId,
            int requestId,
            string newStatus)
        {
            // Request ki keys transaction se pehle jama karo.
            var reference = await _db.Set<RequestEntity>().AsNoTracking()
                .Where(r => r.RequestId == requestId)
                .Select(r => new { r.RideShareId, r.TripPlanId }).SingleOrDefaultAsync();
            var keys = new List<(HumrahWriteCoordinator.ResourceKind, int)>
            {
                (HumrahWriteCoordinator.ResourceKind.User, userId)
            };
            int? groupId = null;
            if (reference?.RideShareId is int rideId && rideId > 0)
            {
                keys.Add((HumrahWriteCoordinator.ResourceKind.Ride, rideId));
                groupId = await _db.Set<RideShare>().AsNoTracking().Where(r => r.RideShareId == rideId)
                    .Select(r => r.GroupId).SingleOrDefaultAsync();
                if (groupId is int id && id > 0)
                    keys.Add((HumrahWriteCoordinator.ResourceKind.Group, id));
            }
            if (reference?.TripPlanId is int planId && planId > 0)
                keys.Add((HumrahWriteCoordinator.ResourceKind.TripPlan, planId));
            using var transaction =
                await _db.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable
                );
            await HumrahWriteCoordinator.AcquireResourcesAsync(_db, keys);

            // Request aur participants retrieve karna
            var data =
                await LoadAuthorizedRequestAsync(
                    userId,
                    requestId,
                    tracking: true
                );

            var request = data.Request;
            if (reference == null || request.RideShareId != reference.RideShareId ||
                request.TripPlanId != reference.TripPlanId || data.Ride.GroupId != groupId)
                throw new RideOperationException(409, "Ride request changed. Refresh and try again.");

            int recipientId = GetRecipientId(
                request,
                data.Ride
            );

            // Sirf receiver reject kar sakta hai
            if (newStatus == "Rejected" &&
                userId != recipientId)
            {
                throw new RideOperationException(
                    403,
                    "Only the recipient can reject this request."
                );
            }

            // Sirf sender pending request cancel kar sakta hai
            if (newStatus == "Cancelled" &&
                userId != request.InitiatedByUserId)
            {
                throw new RideOperationException(
                    403,
                    "Only the sender can cancel this request."
                );
            }

            // Same operation repeat ho toh duplicate change nahi
            if (request.RequestStatus == newStatus)
            {
                return;
            }

            // Accepted booking ko is method se cancel nahi karna
            if (request.RequestStatus != "Pending" ||
                GetEffectiveStatus(request, data.Ride, data.Plan) != "Pending")
            {
                throw new RideOperationException(
                    409,
                    "Only pending requests can be changed."
                );
            }

            // Request delete nahi karni
            // Sirf status update karna
            request.RequestStatus = newStatus;

            // Request aur notification dono same transaction mein commit hon.
            await _rideNotifications.RequestAsync(
                request, data.Ride,
                newStatus == "Rejected" ? "rejected" : "cancelled");
            await _db.SaveChangesAsync();

            await transaction.CommitAsync();

            // Request reject/cancel hone ke baad sender aur receiver refresh.
            await _realtime.RequestChangedAsync(requestId);
        }


        // ==========================================
        // 8. LOAD AUTHORIZED REQUEST
        // ==========================================

        private async Task<(
            RequestEntity Request,
            RideShare Ride,
            RiderTripPlan Plan
        )> LoadAuthorizedRequestAsync(
            int userId,
            int requestId,
            bool tracking = false)
        {
            IQueryable<RequestEntity> query =
                _db.Set<RequestEntity>();

            if (!tracking)
            {
                query = query.AsNoTracking();
            }

            var request = await query
                .FirstOrDefaultAsync(r =>
                    r.RequestId == requestId
                );

            if (request == null)
            {
                throw new RideOperationException(
                    404,
                    "Ride request not found."
                );
            }

            // Associated driver ride retrieve karna
            var ride = await _db.Set<RideShare>()
                .AsNoTracking()
                .FirstOrDefaultAsync(r =>
                    r.RideShareId == request.RideShareId
                );

            if (ride == null ||
                !ride.DriverUserId.HasValue ||
                !request.RiderUserId.HasValue)
            {
                throw new RideOperationException(
                    404,
                    "Ride request not found."
                );
            }

            // Request sirf involved driver ya rider dekh sakta hai
            if (userId != ride.DriverUserId &&
                userId != request.RiderUserId)
            {
                throw new RideOperationException(
                    404,
                    "Ride request not found."
                );
            }

            // Rider ka associated plan retrieve karna
            var plan = await _db.Set<RiderTripPlan>()
                .AsNoTracking()
                .FirstOrDefaultAsync(p =>
                    p.TripPlanId == request.TripPlanId &&
                    p.UserId == request.RiderUserId
                );

            if (plan == null)
            {
                throw new RideOperationException(
                    409,
                    "Associated trip plan is unavailable."
                );
            }

            // Sender actual driver ya rider hona chahiye
            if (request.InitiatedByUserId !=
                    ride.DriverUserId &&
                request.InitiatedByUserId !=
                    request.RiderUserId)
            {
                throw new RideOperationException(
                    409,
                    "Invalid request ownership."
                );
            }

            return (request, ride, plan);
        }


        // ==========================================
        // 9. COMPARE PREFERENCE AGREEMENTS
        // ==========================================

        private static bool SameAgreement(
            Dictionary<int, bool> first,
            Dictionary<int, bool> second)
        {
            // Dono agreements mein same conditions honi chahiye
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


        // JSON se agreement retrieve karna
        private static Dictionary<int, bool> ReadAgreement(
            string? json)
        {
            // Missing agreement aur empty agreement alag hain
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

                // JSON null valid agreement nahi hai
                if (result == null)
                {
                    throw new RideOperationException(
                        409,
                        "Saved journey agreement is invalid."
                    );
                }

                // Empty dictionary {} bhi valid agreement hai
                return result;
            }
            catch (JsonException)
            {
                throw new RideOperationException(
                    409,
                    "Saved journey agreement is invalid."
                );
            }
        }
        // Purane requests display karne ke liye
        private static Dictionary<int, bool> ReadAgreementForDisplay(
            string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new Dictionary<int, bool>();
            }

            return ReadAgreement(json);
        }

        // ==========================================
        // 10. FIND REQUEST RECIPIENT
        // ==========================================

        private static int GetRecipientId(
            RequestEntity request,
            RideShare ride)
        {
            // Agar sender rider hai toh receiver driver hai
            if (request.InitiatedByUserId ==
                request.RiderUserId)
            {
                return ride.DriverUserId!.Value;
            }

            // Agar sender driver hai toh receiver rider hai
            return request.RiderUserId!.Value;
        }


        // ==========================================
        // 11. CALCULATE EFFECTIVE REQUEST STATUS
        // ==========================================

        private string GetEffectiveStatus(
            RequestEntity request,
            RideShare ride,
            RiderTripPlan plan)
        {
            DateTime now = Now;

            // Sirf pending request ki expiry check karna
            if (request.RequestStatus == "Pending")
            {
                if (ride.RideStatus != "Scheduled" ||
                    !ride.DepartureTime.HasValue ||
                    ride.DepartureTime.Value <= now ||

                    plan.PlanStatus != "Active" ||
                    !plan.ExpiresAt.HasValue ||
                    plan.ExpiresAt.Value <= now ||

                    !plan.DepartureWindowEnd.HasValue ||
                    plan.DepartureWindowEnd.Value <= now)
                {
                    return "Expired";
                }
            }

            return request.RequestStatus ?? "";
        }


        // ==========================================
        // 12. MAP RESPONSE
        // ==========================================

        private RideRequestResponseDto MapResponse(
            RequestEntity request,
            RideShare ride,
            RiderTripPlan plan,
            RideCostCalculation? calculation,
            int currentUserId)
        {
            int recipientId = GetRecipientId(
                request,
                ride
            );

            bool riderInitiated =
                request.InitiatedByUserId ==
                request.RiderUserId;

            string status = GetEffectiveStatus(
                request,
                ride,
                plan
            );

            bool pending = status == "Pending";

            return new RideRequestResponseDto
            {
                RequestId =
                    request.RequestId,

                RideShareId =
                    ride.RideShareId,

                TripPlanId =
                    plan.TripPlanId,

                DriverUserId =
                    ride.DriverUserId!.Value,

                RiderUserId =
                    request.RiderUserId!.Value,

                InitiatedByUserId =
                    request.InitiatedByUserId ?? 0,

                RecipientUserId =
                    recipientId,

                RequestType =
                    riderInitiated
                        ? "RiderRequest"
                        : "DriverInvitation",

                Direction =
                    currentUserId ==
                        request.InitiatedByUserId
                        ? "Outgoing"
                        : "Incoming",

                PickupLocation =
                    request.PickupLocation ?? "",

                DropoffLocation =
                    request.DropoffLocation ?? "",

                Pickup = ReadCoordinate(
                    request.PickupLatitude,
                    request.PickupLongitude
                ),

                DropOff = ReadCoordinate(
                    request.DropoffLatitude,
                    request.DropoffLongitude
                ),

                PickupRouteKm =
                    request.PickupRouteKm,

                DropoffRouteKm =
                    request.DropoffRouteKm,

                RequestedSeats =
                    Convert.ToInt32(
                        request.RequestedSeats
                    ),

                LuggageBags =
                    Convert.ToInt32(
                        request.LuggageBags
                    ),

                RequestStatus =
                    status,

                RequestedAt =
                    ReadUtcTime(request.RequestedAt),

                PreferenceAgreement = ReadAgreementForDisplay(
    request.PreferenceAgreementJson
),

                EstimatedAmount =
                    calculation?.EstimatedAmount,

                MaximumAmount = ReadQuotedMaximum(calculation),
                SharedDistanceKm = calculation?.SharedDistanceKm,
                ExpiresAt = ReadRequestExpiry(ride, plan),

                MaximumAcceptedAmount =
                    calculation?.MaximumAcceptedAmount,

                LockedAmount =
                    calculation?.LockedAmount,

                CurrentAmount =
                    calculation?.CurrentAmount,

                FinalAmount =
                    calculation?.FinalAmount,

                CalculationStatus =
                    calculation?.CalculationStatus,

                Currency = "PKR",

                CanAccept =
                    pending &&
                    currentUserId == recipientId,

                CanReject =
                    pending &&
                    currentUserId == recipientId,

                CanCancel =
                    pending &&
                    currentUserId ==
                        request.InitiatedByUserId
            };
        }


        // ==========================================
        // 13. READ COORDINATES
        // ==========================================

        private static DateTimeOffset? ReadRequestExpiry(RideShare ride, RiderTripPlan plan)
        {
            var deadlines = new[] { ride.DepartureTime, plan.ExpiresAt, plan.DepartureWindowEnd }
                .Where(t => t.HasValue).Select(t => t!.Value).ToArray();
            return deadlines.Length == 0 ? null : ReadUtcTime(deadlines.Min());
        }

        // Saved quote ka maximum proposal hai, rider ki consent ya locked fare nahi.
        private static decimal? ReadQuotedMaximum(RideCostCalculation? calculation)
        {
            if (string.IsNullOrWhiteSpace(calculation?.SegmentBreakdownJson)) return null;
            try
            {
                using var doc = JsonDocument.Parse(calculation.SegmentBreakdownJson);
                if ((doc.RootElement.TryGetProperty("maximumAmount", out var value) ||
                     doc.RootElement.TryGetProperty("MaximumAmount", out value)) &&
                    value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out var amount))
                    return amount;
            }
            catch (JsonException) { /* Purana invalid snapshot ho toh amount invent na karo. */ }
            return null;
        }

        private static CoordinateDto? ReadCoordinate(
            decimal? latitude,
            decimal? longitude)
        {
            if (!latitude.HasValue ||
                !longitude.HasValue)
            {
                return null;
            }

            return new CoordinateDto
            {
                Latitude = (double)latitude.Value,

                Longitude = (double)longitude.Value
            };
        }


        // SQL datetime2 ko UTC timestamp banana
        private static DateTimeOffset? ReadUtcTime(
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
