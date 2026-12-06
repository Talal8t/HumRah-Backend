using fyp_Humrah.Infrastructure;
using fyp_Humrah.Data;
using fyp_Humrah.DTOs.DriverRide;
using fyp_Humrah.DTOs.Matching;
using fyp_Humrah.DTOs.RideLifecycle;
using fyp_Humrah.DTOs.RiderTripPlan;
using fyp_Humrah.Models;
using fyp_Humrah.Services.RideManagement.DriverRide;
using fyp_Humrah.Services.RideManagement.RideLifecycle;
using fyp_Humrah.Services.Common.Notifications;
using fyp_Humrah.Services.Common.RealTime;
using HumRah.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Data;
// Namespace aur model ke same naam ka conflict avoid karna
using TripPlanEntity = fyp_Humrah.Models.RiderTripPlan;

namespace fyp_Humrah.Services.RideManagement.RiderTripPlan
{
    public class RiderTripPlanService: IRiderTripPlanService
    {
        private readonly customDbContext _db;
        private readonly JourneyTimingOptions _timing;
        private readonly MatchingOptions _matching;

        private readonly RideLifecycleService _lifecycle;
        private readonly RideNotificationService _notifications;
        private readonly IRealtimeService _realtime;

        public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing,
            RideLifecycleService lifecycle, RideNotificationService notifications,
            IRealtimeService realtime, IOptions<MatchingOptions>? matching = null)
        {
            _db = db;
            _lifecycle = lifecycle;
            _notifications = notifications;
            _realtime = realtime;
            _timing = timing.Value;
            _matching = matching?.Value ?? new MatchingOptions();
        }


        // ==========================================
        // 1. CREATE TRIP PLAN
        // ==========================================

        public async Task<TripPlanResponseDto>
            CreateTripPlanAsync(
                int userId,
                CreateTripPlanDto request)
        {
            PrepareTripTiming(request);
            // Request ki information validate karna
            ValidateRequest(request);

            // Related database operations atomic rakhna
            using var transaction =
                await _db.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable
                );
            // Naye plan ka ID abhi nahin hai. Account key se create coordinate karo.
            await HumrahWriteCoordinator.AcquireResourcesAsync(_db,
                [(HumrahWriteCoordinator.ResourceKind.User, userId)]);

            // Check karna ke user database mein exist karta hai
            bool userExists = await _db.Users
                .AnyAsync(u => u.UserId == userId);

            if (!userExists)
            {
                throw new RideOperationException(
                    404,
                    "User not found."
                );
            }

            // Preferences validate karna
            await ValidatePreferencesAsync(
                userId,
                request
            );

            // New trip plan object banana
            TripPlanEntity plan =
                new TripPlanEntity();

            plan.UserId = userId;

            plan.CreatedAt = DateTime.UtcNow;

            plan.PlanStatus = "Active";

            // Request ki information entity mein set karna
            SetTripPlanDetails(plan, request);

            // Journey preferences attach karna
            AddPreferences(plan, request);

            // Database mein new plan add karna
            _db.Set<TripPlanEntity>().Add(plan);

            await _db.SaveChangesAsync();

            await transaction.CommitAsync();

            // Response DTO return karna
            return MapResponse(plan);
        }


        // ==========================================
        // 2. GET ALL MY TRIP PLANS
        // ==========================================

        public async Task<List<TripPlanResponseDto>>
            GetMyTripPlansAsync(int userId)
        {
            // Sirf logged-in rider ke plans retrieve karna
            var plans = await GetTripPlanQuery()
                .AsNoTracking()
                .Where(p => p.UserId == userId)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            List<TripPlanResponseDto> result =
                new List<TripPlanResponseDto>();

            foreach (var plan in plans)
            {
                result.Add(
                    MapResponse(plan)
                );
            }

            return result;
        }


        // ==========================================
        // 3. GET SPECIFIC TRIP PLAN
        // ==========================================

        public async Task<TripPlanResponseDto?>
            GetTripPlanByIdAsync(
                int userId,
                int tripPlanId)
        {
            // Trip plan ID aur ownership dono check karna
            var plan = await GetTripPlanQuery()
                .AsNoTracking()
                .FirstOrDefaultAsync(p =>
                    p.TripPlanId == tripPlanId &&
                    p.UserId == userId
                );

            if (plan == null)
            {
                return null;
            }

            return MapResponse(plan);
        }


        // ==========================================
        // 4. UPDATE TRIP PLAN
        // ==========================================

        public async Task<TripPlanResponseDto?>
            UpdateTripPlanAsync(
                int userId,
                int tripPlanId,
                CreateTripPlanDto request)
        {
            PrepareTripTiming(request);
            // New information validate karna
            ValidateRequest(request);

            using var transaction =
                await _db.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable
                );
            if (tripPlanId > 0)
                await HumrahWriteCoordinator.AcquireResourcesAsync(_db,
                    [(HumrahWriteCoordinator.ResourceKind.User, userId),
                     (HumrahWriteCoordinator.ResourceKind.TripPlan, tripPlanId)]);
            else
                await HumrahWriteCoordinator.AcquireResourcesAsync(_db,
                    [(HumrahWriteCoordinator.ResourceKind.User, userId)]);

            // Logged-in rider ka plan retrieve karna
            var plan = await GetTripPlanQuery()
                .FirstOrDefaultAsync(p =>
                    p.TripPlanId == tripPlanId &&
                    p.UserId == userId
                );

            if (plan == null)
            {
                return null;
            }

            // Sirf active aur unexpired plan edit karna
            ValidateActivePlan(plan);

            // Existing ride requests check karna
            await EnsureNoRideRequestsAsync(plan);

            // New preferences validate karna
            await ValidatePreferencesAsync(
                userId,
                request
            );

            // Purani journey preferences remove karna
            _db.Set<JourneyPreference>()
                .RemoveRange(
                    plan.JourneyPreferences.ToList()
                );

            plan.JourneyPreferences.Clear();

            // Updated information set karna
            SetTripPlanDetails(plan, request);

            // Purane preference records remove karna
            await _db.SaveChangesAsync();

            // Updated preferences add karna
            AddPreferences(plan, request);

            await _db.SaveChangesAsync();

            await transaction.CommitAsync();

            return MapResponse(plan);
        }


        // ==========================================
        // 5. CANCEL TRIP PLAN
        // ==========================================

        public async Task<bool>
            CancelTripPlanAsync(
                int userId,
                int tripPlanId)
        {
            if (tripPlanId <= 0 || !await _db.Set<TripPlanEntity>()
                .AnyAsync(p => p.TripPlanId == tripPlanId && p.UserId == userId))
                return false;

            var keys = await ReadCancellationKeysAsync(userId, tripPlanId);
            await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            await HumrahWriteCoordinator.AcquireResourcesAsync(_db, keys);

            var plan = await _db.Set<TripPlanEntity>()
                .SingleOrDefaultAsync(p => p.TripPlanId == tripPlanId && p.UserId == userId);
            if (plan == null)
                return false;
            if (plan.PlanStatus == "Cancelled")
                return true;

            // Acceptance ne ride ya participants badle hon toh nayi keys ke saath retry chahiye.
            if (!(await ReadCancellationKeysAsync(userId, tripPlanId)).SetEquals(keys))
                throw new RideOperationException(409, "Trip plan requests changed. Refresh and try again.");

            var requests = await OpenRequests(userId, tripPlanId)
                .Include(r => r.RideShare)
                .Include(r => r.RideBookings)
                .OrderBy(r => r.RequestId)
                .ToListAsync();

            if (plan.PlanStatus != "Active" &&
                (plan.PlanStatus != "Matched" || !requests.Any(r => r.RequestStatus == "Accepted")))
                throw new RideOperationException(409, "Trip plan cannot be cancelled at this stage.");

            var cancelledBookings = new List<(int RideId, int BookingId)>();
            var closedRequests = new List<int>();

            // Pehle booking ke lifecycle rules apply karo. Failure par sab changes rollback honge.
            foreach (var request in requests.Where(r => r.RequestStatus == "Accepted"))
            {
                if (request.RideShareId is not int rideId || request.RideBookings.Count != 1)
                    throw new RideOperationException(409, "Associated booking is invalid.");

                var booking = request.RideBookings.Single();
                await _lifecycle.CancelTripPlanBookingAsync(userId, rideId, booking);
                cancelledBookings.Add((rideId, booking.BookingId));
                closedRequests.Add(request.RequestId);
            }

            foreach (var request in requests.Where(r => r.RequestStatus == "Pending"))
            {
                // Apni request withdraw karo aur driver ki invitation decline karo.
                bool outgoing = request.InitiatedByUserId == userId;
                request.RequestStatus = outgoing ? "Cancelled" : "Rejected";
                await _notifications.RequestAsync(request, request.RideShare, outgoing ? "cancelled" : "rejected");
                closedRequests.Add(request.RequestId);
            }

            // Booking cancellation plan ko wapas Active kar sakti hai. Final state yahan set karo.
            plan.PlanStatus = "Cancelled";
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            // SignalR clients commit ke baad fresh state read karenge.
            foreach (var booking in cancelledBookings)
                await _realtime.LifecycleChangedAsync(booking.RideId, booking.BookingId);
            foreach (int requestId in closedRequests)
                await _realtime.RequestChangedAsync(requestId);

            return true;
        }

        private IQueryable<RideRequest> OpenRequests(int userId, int tripPlanId)
        {
            return _db.Set<RideRequest>().Where(r => r.TripPlanId == tripPlanId &&
                r.RiderUserId == userId && (r.RequestStatus == "Pending" || r.RequestStatus == "Accepted"));
        }

        private async Task<HashSet<(HumrahWriteCoordinator.ResourceKind, int)>> ReadCancellationKeysAsync(
            int userId, int tripPlanId)
        {
            var keys = new HashSet<(HumrahWriteCoordinator.ResourceKind, int)>
            {
                (HumrahWriteCoordinator.ResourceKind.User, userId),
                (HumrahWriteCoordinator.ResourceKind.TripPlan, tripPlanId)
            };
            var rideIds = await OpenRequests(userId, tripPlanId).AsNoTracking()
                .Where(r => r.RideShareId.HasValue).Select(r => r.RideShareId!.Value)
                .Distinct().ToListAsync();
            foreach (int rideId in rideIds)
                keys.UnionWith(await _lifecycle.ReadJourneyKeysAsync(userId, rideId));

            return keys;
        }


        // ==========================================
        // 6. VALIDATE REQUEST
        // ==========================================

        private void ValidateRequest(
            CreateTripPlanDto request)
        {
            if (request.RiderLocationFlexibilityMeters is double flexibility)
            {
                if (!double.IsFinite(flexibility) || flexibility < 0 ||
                    flexibility > _matching.MaximumRiderLocationFlexibilityMeters)
                    throw new RideOperationException(400,
                        $"Rider location flexibility must be between 0 and {_matching.MaximumRiderLocationFlexibilityMeters:g} metres.");

                if (!_db.IndividualRiderFlexibilityEnabled)
                    throw new RideOperationException(503, "Individual rider location flexibility is not enabled.");
            }

            // Origin name validate karna
            if (string.IsNullOrWhiteSpace(request.Origin) ||
                request.Origin.Length > 200)
            {
                throw new RideOperationException(
                    400,
                    "Invalid origin name."
                );
            }

            // Destination name validate karna
            if (string.IsNullOrWhiteSpace(
                    request.Destination) ||
                request.Destination.Length > 200)
            {
                throw new RideOperationException(
                    400,
                    "Invalid destination name."
                );
            }

            // Pickup aur destination coordinates validate karna
            if (!DistanceCalculator.IsValidCoordinate(
                    request.Pickup) ||
                !DistanceCalculator.IsValidCoordinate(
                    request.DropOff))
            {
                throw new RideOperationException(
                    400,
                    "Invalid journey coordinates."
                );
            }

            // Haversine algorithm reuse karna
            double distance =
                DistanceCalculator.CalculateMeters(
                    request.Pickup!,
                    request.DropOff!
                );

            // Same location ki trip prevent karna
            if (distance < 10)
            {
                throw new RideOperationException(
                    400,
                    "Pickup and destination are too close."
                );
            }

            // Departure window required hai
            if (!request.DepartureWindowStart.HasValue ||
                !request.DepartureWindowEnd.HasValue)
            {
                throw new RideOperationException(
                    400,
                    "Departure window is required."
                );
            }

            DateTimeOffset now =
                DateTimeOffset.UtcNow;

            DateTimeOffset start =
                request.DepartureWindowStart.Value;

            DateTimeOffset end =
                request.DepartureWindowEnd.Value;

            // Instant trip ka start server ne abhi generate kiya hai
            if (request.TripMode == "Scheduled" && start < now)
            {
                throw new RideOperationException(
                    400,
                    "Departure window must start in the future."
                );
            }

            // End time start time se baad hona chahiye
            if (end <= start)
            {
                throw new RideOperationException(
                    400,
                    "Departure window end must be after start."
                );
            }

            // Agar expiry nahi di toh window end use karna
            DateTimeOffset expiry =
                request.ExpiresAt ?? end;

            // Expiry validate karna
            if (expiry <= now || expiry > end)
            {
                throw new RideOperationException(
                    400,
                    "Expiry must be in the future and cannot exceed the departure window end."
                );
            }

            // Required passenger seats check karna
            if (request.RequiredSeats < 1 ||
                request.RequiredSeats > 10)
            {
                throw new RideOperationException(
                    400,
                    "Required seats must be between 1 and 10."
                );
            }

            // Luggage negative nahi ho sakta
            if (request.LuggageBags < 0)
            {
                throw new RideOperationException(
                    400,
                    "Invalid luggage quantity."
                );
            }

            // Preferences ki list validate karna
            if (request.Preferences == null ||
                request.Preferences.Count > 20)
            {
                throw new RideOperationException(
                    400,
                    "Invalid preference list."
                );
            }
        }


        // ==========================================
        // 7. VALIDATE PREFERENCES
        // ==========================================

        private async Task ValidatePreferencesAsync(
    int userId,
    CreateTripPlanDto request)
        {
            if (request.Preferences == null)
            {
                throw new RideOperationException(
                    400,
                    "Invalid preferences."
                );
            }

            // Duplicate preference IDs check karna
            HashSet<int> usedIds = new HashSet<int>();

            foreach (var input in request.Preferences)
            {
                // Invalid aur duplicate preference reject karo
                if (input == null ||
                    input.PreferenceId <= 0 ||
                    !usedIds.Add(input.PreferenceId))
                {
                    throw new RideOperationException(
                        400,
                        "Duplicate or invalid preference."
                    );
                }

                // Database se actual preference retrieve karo
                var preference = await _db.Set<Preference>()
                    .FirstOrDefaultAsync(p =>
                        p.PreferenceId == input.PreferenceId &&
                        (p.CreatedByUserId == null ||
                         p.CreatedByUserId == userId)
                    );

                if (preference == null)
                {
                    throw new RideOperationException(
                        400,
                        "Preference not found."
                    );
                }

                // Boolean type preference
                if (preference.ValueType == "Boolean")
                {
                    if (!input.BooleanValue.HasValue ||
                        input.NumberValue.HasValue)
                    {
                        throw new RideOperationException(
                            400,
                            "Boolean preference value is required."
                        );
                    }
                }

                // Numeric type preference
                else if (preference.ValueType == "Number")
                {
                    if (!input.NumberValue.HasValue ||
                        input.NumberValue.Value < 0 ||
                        input.BooleanValue.HasValue)
                    {
                        throw new RideOperationException(
                            400,
                            "Valid numeric preference is required."
                        );
                    }
                }

                else
                {
                    throw new RideOperationException(
                        400,
                        "Unsupported preference type."
                    );
                }
            }

        }
        public async Task<int> GetSmokingPreferenceIdAsync()
        {
            // Global smoking preference ki actual ID lo
            int preferenceId = await _db.Set<Preference>()
                .Where(p =>
                    p.PreferenceCode == "JOURNEY_SMOKING_ALLOWED" &&
                    p.CreatedByUserId == null &&
                    p.ValueType == "Boolean")
                .Select(p => p.PreferenceId)
                .SingleOrDefaultAsync();

            if (preferenceId == 0)
            {
                throw new RideOperationException(
                    503,
                    "Smoking preference is not configured."
                );
            }

            return preferenceId;
        }

        // ==========================================
        // 8. SET TRIP PLAN DETAILS
        // ==========================================

        private static void SetTripPlanDetails(
            TripPlanEntity plan,
            CreateTripPlanDto request)
        {
            plan.Origin = request.Origin.Trim();
            plan.TripMode = request.TripMode;
            plan.Destination =
                request.Destination.Trim();

            // SQL Server decimal precision 9,6
            plan.OriginLatitude = Math.Round(
                (decimal)request.Pickup!.Latitude,
                6
            );

            plan.OriginLongitude = Math.Round(
                (decimal)request.Pickup.Longitude,
                6
            );

            plan.DestinationLatitude = Math.Round(
                (decimal)request.DropOff!.Latitude,
                6
            );

            plan.DestinationLongitude = Math.Round(
                (decimal)request.DropOff.Longitude,
                6
            );

            // Tamam new timestamps UTC mein save karna
            plan.DepartureWindowStart =
                request.DepartureWindowStart!
                    .Value.UtcDateTime;

            plan.DepartureWindowEnd =
                request.DepartureWindowEnd!
                    .Value.UtcDateTime;

            // Default expiry departure window ke end par
            plan.ExpiresAt =
                (request.ExpiresAt ??
                 request.DepartureWindowEnd.Value)
                    .UtcDateTime;

            // Omit karne par existing selection barqarar hai, zero bhi valid value hai.
            if (request.RiderLocationFlexibilityMeters.HasValue)
                plan.RiderLocationFlexibilityMeters = request.RiderLocationFlexibilityMeters;

            plan.RequiredSeats =
                request.RequiredSeats;

            plan.LuggageBags =
                request.LuggageBags;
        }


        // ==========================================
        // 9. ADD JOURNEY PREFERENCES
        // ==========================================

        private static void AddPreferences(
            TripPlanEntity plan,
            CreateTripPlanDto request)
        {
            foreach (var input in request.Preferences)
            {
                JourneyPreference preference =
                    new JourneyPreference();

                preference.PreferenceId =
                    input.PreferenceId;

                preference.BooleanValue =
                    input.BooleanValue;

                preference.NumberValue =
                    input.NumberValue;

                // Yeh preference rider plan ki hai
                // Driver ride ki nahi
                preference.RideShareId = null;
                preference.AllowCompromise = input.AllowCompromise;

                plan.JourneyPreferences.Add(
                    preference
                );
            }
        }


        // ==========================================
        // 10. CHECK ACTIVE STATUS
        // ==========================================

        private static void ValidateActivePlan(
            TripPlanEntity plan)
        {
            if (plan.PlanStatus != "Active")
            {
                throw new RideOperationException(
                    409,
                    "Only active trip plans can be modified."
                );
            }

            // Expired plan modify nahi karna
            if (!plan.ExpiresAt.HasValue ||
                plan.ExpiresAt.Value <= DateTime.UtcNow ||
                !plan.DepartureWindowEnd.HasValue ||
                plan.DepartureWindowEnd.Value <= DateTime.UtcNow)
            {
                throw new RideOperationException(
                    409,
                    "Trip plan has expired."
                );
            }
        }


        // ==========================================
        // 11. CHECK EXISTING RIDE REQUESTS
        // ==========================================

        private async Task EnsureNoRideRequestsAsync(
            TripPlanEntity plan)
        {
            // Edit ke liye historical requests bhi plan ki original details protect karti hain.
            bool hasRequests =
                await _db.Set<TripPlanEntity>()
                    .AnyAsync(p =>
                        p.TripPlanId == plan.TripPlanId &&
                        p.RideRequests.Any()
                    );

            if (hasRequests)
            {
                throw new RideOperationException(
                    409,
                    "Trip plan has existing ride requests."
                );
            }
        }


        // ==========================================
        // 12. REUSABLE DATABASE QUERY
        // ==========================================

        private IQueryable<TripPlanEntity>
            GetTripPlanQuery()
        {
            // Trip plan ke saath preferences load karna
            return _db.Set<TripPlanEntity>()
                .Include(p => p.JourneyPreferences);
        }


        // ==========================================
        // 13. GET EFFECTIVE PLAN STATUS
        // ==========================================

        private static string GetEffectiveStatus(
            TripPlanEntity plan)
        {
            // Agar active plan expire ho gaya hai
            if (plan.PlanStatus == "Active")
            {
                if (!plan.ExpiresAt.HasValue ||
                    plan.ExpiresAt.Value <= DateTime.UtcNow ||
                    !plan.DepartureWindowEnd.HasValue ||
                    plan.DepartureWindowEnd.Value <= DateTime.UtcNow)
                {
                    return "Expired";
                }
            }

            return plan.PlanStatus ?? "";
        }


        // ==========================================
        // 14. MAP DATABASE ENTITY TO DTO
        // ==========================================

        private static TripPlanResponseDto MapResponse(
            TripPlanEntity plan)
        {
            TripPlanResponseDto result =
                new TripPlanResponseDto();

            result.TripPlanId = plan.TripPlanId;
            // Rider ke trip ka mode return karna
            result.TripMode = plan.TripMode;
            result.UserId = plan.UserId ?? 0;

            result.Origin = plan.Origin ?? "";

            result.Destination = plan.Destination ?? "";

            result.Pickup = ReadCoordinate(
                plan.OriginLatitude,
                plan.OriginLongitude
            );

            result.DropOff = ReadCoordinate(
                plan.DestinationLatitude,
                plan.DestinationLongitude
            );

            result.DepartureWindowStart =
                ReadUtcTime(plan.DepartureWindowStart);

            result.DepartureWindowEnd =
                ReadUtcTime(plan.DepartureWindowEnd);

            result.ExpiresAt =
                ReadUtcTime(plan.ExpiresAt);

            result.CreatedAt =
                ReadUtcTime(plan.CreatedAt);

            result.RiderLocationFlexibilityMeters = plan.RiderLocationFlexibilityMeters;
            result.RequiredSeats =
                plan.RequiredSeats ?? 0;

            result.LuggageBags =
                plan.LuggageBags ?? 0;

            // Expiry check ke saath status return karna
            result.PlanStatus =
                GetEffectiveStatus(plan);

            // Saved preferences return karna
            foreach (var preference in
                plan.JourneyPreferences)
            {
                if (!preference.PreferenceId.HasValue)
                {
                    continue;
                }

                result.Preferences.Add(
                    new RidePreferenceInputDto
                    {
                        PreferenceId =
                            preference.PreferenceId.Value,

                        BooleanValue =
                            preference.BooleanValue,

                        NumberValue =
                            preference.NumberValue,
                        AllowCompromise=preference.AllowCompromise,
                    }
                );
            }

            return result;
        }


        // Nullable coordinates ko DTO mein convert karna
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


        // SQL datetime2 ko UTC timestamp ke taur par read karna
        private static DateTimeOffset? ReadUtcTime(
            DateTime? value)
        {
            if (!value.HasValue)
            {
                return null;
            }

            DateTime utc = DateTime.SpecifyKind(
                value.Value,
                DateTimeKind.Utc
            );

            return new DateTimeOffset(utc);
        }
        private void PrepareTripTiming(CreateTripPlanDto request)
        {
            if (request.TripMode == "Instant")
            {
                // Server ka current UTC time
                DateTimeOffset now = DateTimeOffset.UtcNow;

                // Rider abhi se available hai
                request.DepartureWindowStart = now;

                // Agle 30 minutes tak pickup accept kar sakta hai
                request.DepartureWindowEnd =
                    now.AddMinutes(
                        _timing.InstantPickupWindowMinutes
                    );

                request.ExpiresAt =
                    request.DepartureWindowEnd;
            }
            else if (request.TripMode != "Scheduled")
            {
                throw new RideOperationException(
                    400,
                    "Trip mode must be Instant or Scheduled."
                );
            }
        }
    }
}