using fyp_Humrah.Services.VehicleManagement;
using fyp_Humrah.DTOs.Matching;
using fyp_Humrah.Infrastructure;
using fyp_Humrah.Data;
using fyp_Humrah.DTOs.DriverRide;
using fyp_Humrah.DTOs.RideLifecycle;
using fyp_Humrah.DTOs.Notifications;
using fyp_Humrah.Models;
using fyp_Humrah.Services.Common.RealTime;
using fyp_Humrah.Services.Common.Notifications;
using fyp_Humrah.Services.Groups;
using fyp_Humrah.Services.CostSharing.CostEstimation;
using fyp_Humrah.Services.UserManagement.Profile;
using fyp_Humrah.Services.RideManagement.RideLifecycle;
using HumRah.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Data;
using System.Text.Json;

namespace fyp_Humrah.Services.RideManagement.DriverRide
{
    public class DriverRideService : IDriverRideService
    {
        // Existing database context use karna
        private readonly customDbContext _db;
        private readonly ICostEstimationService _costEstimation;
        private readonly PlannedStopRouteService _routes;
        private readonly MatchingOptions _limits;

        private readonly IProfileService _profileService;
        private readonly JourneyTimingOptions _timing;

        // IRealtimeService: transaction ke baad refresh event bhejne wali service.
        private readonly IRealtimeService _realtime;

        private readonly IRideLifecycleService _lifecycle;
        private readonly GroupRideAccessService _groupAccess;
        private readonly INotificationService _notifications;

        private static readonly JsonSerializerOptions JsonOptions =
            new JsonSerializerOptions(JsonSerializerDefaults.Web);

        public DriverRideService(
            customDbContext db,
            PlannedStopRouteService routes, IOptions<MatchingOptions> limits,
            IProfileService profileService,
            ICostEstimationService costEstimation, IOptions<JourneyTimingOptions> timing,
            IRealtimeService realtime,
            IRideLifecycleService lifecycle,
            GroupRideAccessService groupAccess,
            INotificationService notifications)
        {
            _db = db;
            _timing = timing.Value;
            _routes = routes;
            _limits = limits.Value;

            _profileService = profileService;

            _costEstimation = costEstimation;
            _realtime = realtime;
            _lifecycle = lifecycle;
            _groupAccess = groupAccess;
            _notifications = notifications;
        }

        // ==========================================
        // 1. PUBLISH NEW RIDE
        // ==========================================

        public async Task<DriverRideResponseDto> PublishRideAsync(
            int userId,
            PublishRideRequestDto request)
        {
            PrepareDepartureTime(request);
            // Request aur driver eligibility check karna
            ValidateRequest(request);

            await ValidateDriverAsync(userId);

            // OSRM call se pehle authorized schedule ki saved route use karna.
            int? templateId = await ApplyGroupTemplateAsync(userId, request);

            // OSRM se selected route verify karna
            RouteOptionDto route =
                await GetSelectedRouteAsync(request);

            // Related database operations ko atomic rakhna
            using var transaction =
                await _db.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable
                );
            // OSRM ke baad hi account aur group lock lo. Coordinator order khud apply karta hai.
            var locks = new List<(HumrahWriteCoordinator.ResourceKind, int)>
            {
                (HumrahWriteCoordinator.ResourceKind.User, userId)
            };
            if (request.GroupId is int lockGroupId && lockGroupId > 0)
                locks.Add((HumrahWriteCoordinator.ResourceKind.Group, lockGroupId));
            await HumrahWriteCoordinator.AcquireResourcesAsync(_db, locks);
            // OSRM ke baad protected turn mein mutable driver eligibility dobara validate karo.
            await ValidateDriverAsync(userId);

            await ValidateGroupOfferAsync(userId, request, templateId);

            // Vehicle ownership aur capacity check karna
            await ValidateVehicleAsync(userId, request);

            // Journey preferences validate karna
            await ValidatePreferencesAsync(
                userId,
                request
            );

            // New ride record banana
            RideShare ride = new RideShare();

            ride.DriverUserId = userId;

            ride.GroupId = request.GroupId;
            ride.GroupScheduleId = request.GroupScheduleId;
            ride.Visibility = request.Visibility;

            ride.RideStatus = "Scheduled";

            ride.CreatedAt = DateTime.UtcNow;

            // Ride ki main information set karna
            SetRideDetails(ride, request, route);

            // Seats, stopovers aur preferences banana
            AddRideChildren(ride, request, route);

            // Complete ride graph database mein add karna
            _db.RideShares.Add(ride);

            await _db.SaveChangesAsync();

            // Group members ko durable notice isi ride transaction mein save karna.
            var memberIds = new List<int>();
            if (ride.GroupId is int groupId)
            {
                memberIds = await _db.Set<GroupMember>().Where(m =>
                    m.GroupId == groupId && m.MembershipStatus == "Active" &&
                    m.UserId.HasValue && m.UserId.Value > 0 && m.UserId != userId)
                    .Select(m => m.UserId!.Value).Distinct().ToListAsync();
                foreach (int memberId in memberIds)
                    await _notifications.EnqueueAsync(new CreateNotificationDto
                    {
                        UserId = memberId,
                        RideShareId = ride.RideShareId,
                        NotificationType = "GroupRideOffered",
                        DedupKey = $"group-ride:{ride.RideShareId}:{memberId}",
                        Title = "Group ride offered",
                        Message = "Open your groups to view available rides."
                    });
                await _db.SaveChangesAsync();
            }

            await transaction.CommitAsync();

            foreach (int memberId in memberIds)
                await _realtime.UserChangedAsync(memberId, "Groups");

            return MapResponse(ride);
        }


        // ==========================================
        // 2. GET DRIVER'S ALL RIDES
        // ==========================================

        public async Task<List<DriverRideResponseDto>>
            GetMyRidesAsync(int userId)
        {
            // Sirf logged-in driver ki rides lena
            var rides = await GetRideQuery()
                .AsNoTracking()
                .Where(r => r.DriverUserId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            List<DriverRideResponseDto> result =
                new List<DriverRideResponseDto>();

            foreach (var ride in rides)
            {
                result.Add(MapResponse(ride));
            }

            return result;
        }


        // ==========================================
        // 3. GET SPECIFIC RIDE
        // ==========================================

        public async Task<DriverRideResponseDto?>
            GetRideByIdAsync(int userId, int rideId)
        {
            // Ownership ke saath ride retrieve karna
            var ride = await GetRideQuery()
                .AsNoTracking()
                .FirstOrDefaultAsync(r =>
                    r.RideShareId == rideId &&
                    r.DriverUserId == userId
                );

            if (ride == null)
            {
                return null;
            }

            return MapResponse(ride);
        }


        // ==========================================
        // 4. UPDATE RIDE
        // ==========================================

        public async Task<DriverRideResponseDto?>
            UpdateRideAsync(
                int userId,
                int rideId,
                PublishRideRequestDto request,
                byte[] rowVersion)
        {
            PrepareDepartureTime(request);
            ValidateRequest(request);

            ValidateRowVersion(rowVersion);

            // Pehle check karna ke ride driver ki hai
            var original = await _db.RideShares.AsNoTracking()
                .Where(r =>
                    r.RideShareId == rideId &&
                    r.DriverUserId == userId
                ).Select(r => new { r.GroupId, r.GroupScheduleId, r.Visibility })
                .SingleOrDefaultAsync();

            if (original == null)
            {
                return null;
            }

            await ValidateDriverAsync(userId, requireDriverMode: false);

            // Published ride ki group identity aur visibility edit nahi karni.
            if ((request.GroupId.HasValue && request.GroupId != original.GroupId) ||
                (request.GroupScheduleId.HasValue && request.GroupScheduleId != original.GroupScheduleId) ||
                (request.Visibility != "Public" && request.Visibility != original.Visibility))
                throw new RideOperationException(409, "Group and visibility cannot be changed.");
            request.GroupId = original.GroupId;
            request.GroupScheduleId = original.GroupScheduleId;
            request.Visibility = original.Visibility ?? "Public";
            int? templateId = await ApplyGroupTemplateAsync(userId, request);

            // Transaction se pehle routing karna
            RouteOptionDto route =
                await GetSelectedRouteAsync(request);

            using var transaction =
                await _db.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable
                );
            // OSRM ke baad hi account aur group lock lo. Coordinator order khud apply karta hai.
            var locks = new List<(HumrahWriteCoordinator.ResourceKind, int)>
            {
                (HumrahWriteCoordinator.ResourceKind.User, userId)
            };
            if (request.GroupId is int lockGroupId && lockGroupId > 0)
                locks.Add((HumrahWriteCoordinator.ResourceKind.Group, lockGroupId));
            if (rideId > 0)
                locks.Add((HumrahWriteCoordinator.ResourceKind.Ride, rideId));
            await HumrahWriteCoordinator.AcquireResourcesAsync(_db, locks);
            await ValidateDriverAsync(userId, requireDriverMode: false);

            await ValidateGroupOfferAsync(userId, request, templateId, rideId);

            // Transaction ke andar fresh ride retrieve karna
            var ride = await GetRideQuery()
                .FirstOrDefaultAsync(r =>
                    r.RideShareId == rideId &&
                    r.DriverUserId == userId
                );

            if (ride == null)
            {
                return null;
            }

            // Status aur concurrency check karna
            if (ride.GroupId != original.GroupId ||
                ride.GroupScheduleId != original.GroupScheduleId ||
                ride.Visibility != original.Visibility)
                throw new RideOperationException(409, "Ride group has changed.");
            ValidateEditableRide(ride, rowVersion);

            // Agar requests ya bookings hain toh edit block karna
            await EnsureNoRideRequestsAsync(ride);

            await ValidateVehicleAsync(userId, request);

            await ValidatePreferencesAsync(userId, request);

            // Purani seats remove karna
            _db.RideSeats.RemoveRange(
                ride.RideSeats.ToList()
            );

            // Purane stopovers remove karna
            _db.Stopovers.RemoveRange(
                ride.Stopovers.ToList()
            );

            // Purani preferences remove karna
            _db.JourneyPreferences.RemoveRange(
                ride.JourneyPreferences.ToList()
            );

            ride.RideSeats.Clear();

            ride.Stopovers.Clear();

            ride.JourneyPreferences.Clear();

            // Updated ride details set karna
            SetRideDetails(ride, request, route);

            // Parent ride ko update karna taake RowVersion badle
            _db.Entry(ride)
                .Property(r => r.DepartureTime)
                .IsModified = true;

            // Purane records pehle remove karna
            await _db.SaveChangesAsync();

            // Updated seats, stops aur preferences banana
            AddRideChildren(ride, request, route);

            await _db.SaveChangesAsync();

            await transaction.CommitAsync();

            return MapResponse(ride);
        }


        // ==========================================
        // 5. CANCEL RIDE
        // ==========================================

        public async Task<bool> CancelRideAsync(
            int userId,
            int rideId,
            byte[] rowVersion)
        {
            // Central lifecycle hi ride lock, version aur cancellation effects sambhalegi.
            try
            {
                await _lifecycle.CancelAsync(userId, rideId, rowVersion);
                return true;
            }
            catch (RideOperationException ex) when (ex.StatusCode == 404)
            {
                return false;
            }
        }


        // ==========================================
        // 6. VALIDATE REQUEST
        // ==========================================

        private async Task<int?> ApplyGroupTemplateAsync(
            int userId, PublishRideRequestDto request, bool apply = true)
        {
            if (request.Visibility != "Public" && request.Visibility != "GroupOnly" &&
                request.Visibility != "GroupFirst")
                throw new RideOperationException(400, "Invalid visibility.");
            if (!request.GroupId.HasValue)
            {
                if (request.GroupScheduleId.HasValue || request.Visibility != "Public")
                    throw new RideOperationException(400, "Group required.");
                return null;
            }

            if (!await _db.Set<RideGroup>().AnyAsync(g => g.GroupId == request.GroupId &&
                g.IsActive == true && _db.Set<GroupMember>().Any(m =>
                    m.GroupId == g.GroupId && m.UserId == userId &&
                    m.MembershipStatus == "Active")))
                throw new RideOperationException(404, "Group not available.");
            if (!request.GroupScheduleId.HasValue)
                return null;
            if (request.RideMode != "Scheduled")
                throw new RideOperationException(400, "Schedule requires scheduled ride.");

            var template = await _db.Set<GroupRoute>().AsNoTracking()
                .Include(r => r.GroupRouteStops)
                .SingleOrDefaultAsync(r => r.GroupId == request.GroupId &&
                    r.IsActive == true && _db.Set<GroupSchedule>().Any(s =>
                        s.GroupScheduleId == request.GroupScheduleId &&
                        s.GroupId == r.GroupId && s.GroupRouteId == r.GroupRouteId &&
                        s.IsActive == true));
            if (template == null)
                throw new RideOperationException(404, "Schedule not available.");

            // Client coordinates route template se match karein; routing saved points se hogi.
            var stops = template.GroupRouteStops.OrderBy(s => s.StopOrder).ToList();
            if (stops.Count != request.Stopovers.Count ||
                !SameTemplatePoint(request.Pickup, template.OriginLatitude, template.OriginLongitude) ||
                !SameTemplatePoint(request.DropOff, template.DestinationLatitude, template.DestinationLongitude))
                throw new RideOperationException(409, "Ride coordinates must match the group route.");
            for (int i = 0; i < stops.Count; i++)
            {
                if (stops[i].StopOrder != i + 1 ||
                    !SameTemplatePoint(request.Stopovers[i].Location, stops[i].Latitude, stops[i].Longitude))
                    throw new RideOperationException(409, "Ride stopovers must match the group route.");
                if (!apply && request.Stopovers[i].LocationName != stops[i].LocationName)
                    throw new RideOperationException(409, "Group route has changed.");
            }

            if (!apply && (request.Origin != template.Origin ||
                request.Destination != template.Destination))
                throw new RideOperationException(409, "Group route has changed.");
            if (apply)
            {
                request.Origin = template.Origin ?? "";
                request.Destination = template.Destination ?? "";
                request.Pickup = new CoordinateDto
                {
                    Latitude = (double)template.OriginLatitude!.Value,
                    Longitude = (double)template.OriginLongitude!.Value
                };
                request.DropOff = new CoordinateDto
                {
                    Latitude = (double)template.DestinationLatitude!.Value,
                    Longitude = (double)template.DestinationLongitude!.Value
                };
                for (int i = 0; i < stops.Count; i++)
                {
                    request.Stopovers[i].LocationName = stops[i].LocationName ?? "";
                    request.Stopovers[i].Location = new CoordinateDto
                    {
                        Latitude = (double)stops[i].Latitude!.Value,
                        Longitude = (double)stops[i].Longitude!.Value
                    };
                }
            }
            return template.GroupRouteId;
        }

        private static bool SameTemplatePoint(CoordinateDto? point,
            decimal? latitude, decimal? longitude)
        {
            return DistanceCalculator.IsValidCoordinate(point) &&
                latitude.HasValue && longitude.HasValue &&
                Math.Round((decimal)point!.Latitude, 6) == latitude.Value &&
                Math.Round((decimal)point.Longitude, 6) == longitude.Value;
        }

        private async Task ValidateGroupOfferAsync(int userId,
            PublishRideRequestDto request, int? templateId, int? existingRideId = null)
        {
            var departure = request.DepartureTime!.Value.UtcDateTime;
            await _groupAccess.ValidatePublishAsync(userId,
                request.GroupId, request.GroupScheduleId, request.Visibility,
                request.RideMode, departure);
            if (!request.GroupScheduleId.HasValue)
                return;
            if (await ApplyGroupTemplateAsync(userId, request, apply: false) != templateId)
                throw new RideOperationException(409, "Group route has changed.");

            // Aik driver aik schedule ki same Pakistan date dobara offer nahi karega.
            DateTime first = departure.AddHours(5).Date.AddHours(-5);
            DateTime last = first.AddDays(1);
            if (await _db.Set<RideShare>().AnyAsync(r =>
                r.DriverUserId == userId && r.GroupId == request.GroupId &&
                r.GroupScheduleId == request.GroupScheduleId &&
                (!existingRideId.HasValue || r.RideShareId != existingRideId.Value) &&
                r.DepartureTime >= first && r.DepartureTime < last &&
                (r.RideStatus == "Scheduled" || r.RideStatus == "InProgress")))
                throw new RideOperationException(409, "You already offered this schedule for the day.");
        }

        private void ValidateRequest(
            PublishRideRequestDto request)
        {
            if (string.IsNullOrWhiteSpace(request.Origin) ||
                request.Origin.Length > 200)
            {
                throw new RideOperationException(
                    400,
                    "Invalid origin name."
                );
            }

            if (string.IsNullOrWhiteSpace(request.Destination) ||
                request.Destination.Length > 200)
            {
                throw new RideOperationException(
                    400,
                    "Invalid destination name."
                );
            }

            // Pickup aur destination coordinates check karna
            if (!DistanceCalculator.IsValidCoordinate(
                    request.Pickup) ||
                !DistanceCalculator.IsValidCoordinate(
                    request.DropOff))
            {
                throw new RideOperationException(
                    400,
                    "Invalid pickup or destination coordinates."
                );
            }

            double distance =
                DistanceCalculator.CalculateMeters(
                    request.Pickup!,
                    request.DropOff!
                );

            // Bilkul same location ki ride prevent karna
            if (distance < 10)
            {
                throw new RideOperationException(
                    400,
                    "Pickup and destination are too close."
                );
            }

            // Departure future mein honi chahiye
            if (!request.DepartureTime.HasValue ||
                request.DepartureTime.Value <=
                    DateTimeOffset.UtcNow)
            {
                throw new RideOperationException(
                    400,
                    "Departure time must be in the future."
                );
            }

            if (request.AvailableSeats < 1)
            {
                throw new RideOperationException(
                    400,
                    "At least one seat is required."
                );
            }

            if (request.VehicleId <= 0 ||
                request.SelectedRouteIndex < 0)
            {
                throw new RideOperationException(
                    400,
                    "Invalid vehicle or route selection."
                );
            }

            if (request.LuggageCapacity < 0)
                throw new RideOperationException(400, "Invalid luggage capacity.");

            request.DetourToleranceKm ??= _limits.DefaultDriverDetourKm;
            if (request.DetourToleranceKm < 0 || request.DetourToleranceKm > _limits.MaximumDriverDetourKm)
                throw new RideOperationException(400,
                    $"Driver detour tolerance must be between 0 and {_limits.MaximumDriverDetourKm:g} km.");

            if (request.BaselineRouteIndex < 0)
                throw new RideOperationException(400, "Baseline route index must be non-negative.");

            if (request.Stopovers == null ||
                request.Stopovers.Count > 5)
            {
                throw new RideOperationException(
                    400,
                    "Maximum five stopovers are allowed."
                );
            }

            // Har stopover validate karna
            foreach (var stop in request.Stopovers)
            {
                if (stop == null ||
                    string.IsNullOrWhiteSpace(
                        stop.LocationName) ||
                    stop.LocationName.Length > 200 ||
                    !DistanceCalculator.IsValidCoordinate(
                        stop.Location))
                {
                    throw new RideOperationException(
                        400,
                        "Invalid stopover information."
                    );
                }
            }

            // Selected route geometry validate karna
            if (request.SelectedRouteCoordinates == null ||
                request.SelectedRouteCoordinates.Count < 2 ||
                request.SelectedRouteCoordinates.Count > 100000)
            {
                throw new RideOperationException(
                    400,
                    "Valid selected route geometry is required."
                );
            }

            foreach (var point in
                request.SelectedRouteCoordinates)
            {
                if (point == null || point.Length != 2)
                {
                    throw new RideOperationException(
                        400,
                        "Invalid route geometry coordinates."
                    );
                }

                CoordinateDto coordinate = new CoordinateDto
                {
                    Longitude = point[0],
                    Latitude = point[1]
                };

                if (!DistanceCalculator
                    .IsValidCoordinate(coordinate))
                {
                    throw new RideOperationException(
                        400,
                        "Invalid route geometry coordinates."
                    );
                }
            }
        }


        // ==========================================
        // 7. DRIVER ELIGIBILITY
        // ==========================================

        private async Task ValidateDriverAsync(int userId, bool requireDriverMode = true)
        {
            // Existing profile service reuse karna
            var profile =
                await _profileService.GetMyProfileAsync(
                    userId
                );

            if (profile == null)
            {
                throw new RideOperationException(
                    403,
                    "Driver profile is unavailable."
                );
            }

            // Nayi ride ke liye Driver mode chahiye. Existing ride ki edit mein vehicle alag verify hoti hai.
            if (requireDriverMode ? profile.DriverEligibility?.CanPublishRide != true :
                !profile.DriverVerified || profile.EmergencyContactCount < 1)
            {
                throw new RideOperationException(
                    403,
                    "Driver is not eligible to publish rides."
                );
            }
        }


        // ==========================================
        // 8. VEHICLE AND DOCUMENT VALIDATION
        // ==========================================

        private async Task ValidateVehicleAsync(
            int userId,
            PublishRideRequestDto request)
        {
            // Vehicle logged-in driver ki honi chahiye
            var vehicle = await VehicleEligibility.Query(_db)
                .FirstOrDefaultAsync(v =>
                    v.VehicleId == request.VehicleId &&
                    v.UserId == userId
                );

            if (vehicle == null)
            {
                throw new RideOperationException(
                    404,
                    "Vehicle not found."
                );
            }

            if (vehicle.IsVerified != true)
            {
                throw new RideOperationException(
                    403,
                    "Vehicle is not verified."
                );
            }

            // Purani gaari ka type null ho sakta hai. Legacy capacity ko Car ki had se check karo.
            if (!VehicleEligibility.ValidTypeAndCapacity(
                    vehicle.VehicleType ?? "Car", vehicle.PassengerCapacity))
            {
                throw new RideOperationException(400, "Vehicle type or passenger capacity is invalid.");
            }

            // Passenger capacity check karna
            if (!vehicle.PassengerCapacity.HasValue ||
                request.AvailableSeats >
                    vehicle.PassengerCapacity.Value)
            {
                throw new RideOperationException(
                    400,
                    "Offered seats exceed vehicle capacity."
                );
            }

            // Pakistan mein ride departure ki date
            DateOnly departureDate =
                DateOnly.FromDateTime(
                    request.DepartureTime!.Value
                        .ToOffset(TimeSpan.FromHours(5))
                        .DateTime
                );

            // Driving licence departure tak valid hona chahiye
            bool validLicense = await _db.DriverDocuments
                .AnyAsync(d =>
                    d.UserId == userId &&
                    d.DocumentType == "LICENSE" &&
                    d.VerificationStatus == "Approved" &&
                    d.ExpiryDate.HasValue &&
                    d.ExpiryDate.Value >= departureDate
                );

            if (!validLicense)
            {
                throw new RideOperationException(
                    403,
                    "An approved driving license valid on departure is required."
                );
            }
        }


        // ==========================================
        // 9. VALIDATE JOURNEY PREFERENCES
        // ==========================================

        private async Task ValidatePreferencesAsync(
    int userId,
    PublishRideRequestDto request)
        {
            if (request.Preferences == null)
            {
                throw new RideOperationException(
                    400,
                    "Invalid preferences."
                );
            }

            HashSet<int> usedIds = new HashSet<int>();

            foreach (var item in request.Preferences)
            {
                // Invalid ya duplicate preference check karo
                if (item == null ||
                    item.PreferenceId <= 0 ||
                    !usedIds.Add(item.PreferenceId))
                {
                    throw new RideOperationException(
                        400,
                        "Duplicate or invalid preference."
                    );
                }

                // Master preference table se definition lo
                var preference = await _db.Preferences
                    .FirstOrDefaultAsync(p =>
                        p.PreferenceId == item.PreferenceId &&
                        (p.CreatedByUserId == null ||
                         p.CreatedByUserId == userId)
                    );

                if (preference == null)
                {
                    throw new RideOperationException(
                        400,
                        "Invalid preference ID."
                    );
                }

                // Boolean preference
                if (preference.ValueType == "Boolean")
                {
                    if (!item.BooleanValue.HasValue ||
                        item.NumberValue.HasValue)
                    {
                        throw new RideOperationException(
                            400,
                            "Boolean preference value is required."
                        );
                    }
                }

                // Numeric preference
                else if (preference.ValueType == "Number")
                {
                    if (!item.NumberValue.HasValue ||
                        item.NumberValue.Value < 0 ||
                        item.BooleanValue.HasValue)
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


        // ==========================================
        // 10. VERIFY SELECTED ROUTE
        // ==========================================

        private async Task<RouteOptionDto>
            GetSelectedRouteAsync(
                PublishRideRequestDto request)
        {
            RouteRequestDto routeRequest =
                new RouteRequestDto();

            routeRequest.Pickup = request.Pickup;

            routeRequest.Destination = request.DropOff;

            routeRequest.IncludeAlternatives = true;
            routeRequest.BaselineRouteIndex = request.BaselineRouteIndex;

            routeRequest.Stopovers =
                new List<CoordinateDto?>();

            foreach (var stop in request.Stopovers)
            {
                routeRequest.Stopovers.Add(
                    stop.Location
                );
            }

            // OSRM se trusted route data lena
            RouteResponseDto result =
                await _routes.GetRoutesAsync(
                    routeRequest
                );

            // Pehle selected index aur geometry check karna
            foreach (var route in result.Routes)
            {
                if (route.RouteIndex ==
                        request.SelectedRouteIndex &&
                    SameGeometry(
                        route.Geometry.Coordinates,
                        request.SelectedRouteCoordinates!))
                {
                    return route;
                }
            }

            // Agar alternatives ka order change ho gaya ho
            foreach (var route in result.Routes)
            {
                if (SameGeometry(
                    route.Geometry.Coordinates,
                    request.SelectedRouteCoordinates!))
                {
                    return route;
                }
            }

            // Frontend ki supplied route blindly accept nahi karni
            throw new RideOperationException(
                409,
                "Selected route has changed. Preview the route again."
            );
        }


        // ==========================================
        // 11. COMPARE ROUTE GEOMETRY
        // ==========================================

        private static bool SameGeometry(
            List<double[]> first,
            List<double[]> second)
        {
            if (first.Count != second.Count)
            {
                return false;
            }

            for (int i = 0; i < first.Count; i++)
            {
                // Longitude ka difference
                double longitudeDifference =
                    Math.Abs(first[i][0] - second[i][0]);

                // Latitude ka difference
                double latitudeDifference =
                    Math.Abs(first[i][1] - second[i][1]);

                if (longitudeDifference > 0.000001 ||
                    latitudeDifference > 0.000001)
                {
                    return false;
                }
            }

            return true;
        }


        // ==========================================
        // 12. SET MAIN RIDE DETAILS
        // ==========================================

        private void SetRideDetails(
            RideShare ride,
            PublishRideRequestDto request,
            RouteOptionDto route)
        {
            ride.VehicleId = request.VehicleId;

            ride.Origin = request.Origin.Trim();

            ride.Destination = request.Destination.Trim();
            ride.RideMode = request.RideMode;

            // Database ke decimal precision ke mutabiq
            ride.OriginLatitude = Math.Round(
                (decimal)request.Pickup!.Latitude, 6);

            ride.OriginLongitude = Math.Round(
                (decimal)request.Pickup.Longitude, 6);

            ride.DestinationLatitude = Math.Round(
                (decimal)request.DropOff!.Latitude, 6);

            ride.DestinationLongitude = Math.Round(
                (decimal)request.DropOff.Longitude, 6);

            // OSRM meters ko kilometers mein convert karna
            ride.RouteDistanceKm = Math.Round(
                (decimal)(route.DistanceMeters / 1000),
                3
            );

            // Trusted route geometry JSON mein save karna
            ride.RouteGeometryJson =
                JsonSerializer.Serialize(
                    route.Geometry,
                    JsonOptions
                );

            // New records UTC mein store karna
            ride.DepartureTime =
                request.DepartureTime!.Value.UtcDateTime;

            ride.LuggageCapacity =
                request.LuggageCapacity;

            ride.DetourToleranceKm = Math.Round(
                request.DetourToleranceKm!.Value,
                2
            );

            // Original route ka fuel cost calculate karna
            ride.JourneyCost =
                _costEstimation.EstimateJourneyCost(
                    ride.RouteDistanceKm!.Value
                );
        }


        // ==========================================
        // 13. CREATE SEATS, STOPS AND PREFERENCES
        // ==========================================

        private static void AddRideChildren(
            RideShare ride,
            PublishRideRequestDto request,
            RouteOptionDto route)
        {
            // Har offered seat ka separate record banana
            for (int i = 1;
                i <= request.AvailableSeats;
                i++)
            {
                RideSeat seat = new RideSeat();

                seat.SeatNumber = i;

                seat.BookingId = null;

                ride.RideSeats.Add(seat);
            }

            double cumulativeMeters = 0;

            double cumulativeSeconds = 0;

            // Stopovers ko correct order mein save karna
            for (int i = 0;
                i < request.Stopovers.Count;
                i++)
            {
                var input = request.Stopovers[i];

                // Pickup se current stop tak total fasla
                cumulativeMeters +=
                    route.Legs[i].DistanceMeters;

                cumulativeSeconds +=
                    route.Legs[i].DurationSeconds;

                Stopover stop = new Stopover();

                stop.LocationName =
                    input.LocationName.Trim();

                stop.Latitude = Math.Round(
                    (decimal)input.Location!.Latitude,
                    6
                );

                stop.Longitude = Math.Round(
                    (decimal)input.Location.Longitude,
                    6
                );

                stop.StopOrder = i + 1;

                stop.RouteKm = Math.Round(
                    (decimal)(cumulativeMeters / 1000),
                    3
                );

                // Existing database ka confirmed stop type
                stop.StopType = "DriverStop";

                stop.BookingId = null;

                // Estimated arrival time calculate karna
                stop.EstimatedArrivalTime =
                    ride.DepartureTime!.Value.AddSeconds(
                        cumulativeSeconds
                    );

                ride.Stopovers.Add(stop);
            }

            // Journey-specific preferences save karna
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

                preference.RiderTripPlanId = null;
                preference.AllowCompromise = input.AllowCompromise;

                ride.JourneyPreferences.Add(preference);
            }
        }


        // ==========================================
        // 14. CONCURRENCY VALIDATION
        // ==========================================

        private static void ValidateRowVersion(
            byte[] rowVersion)
        {
            // SQL Server rowversion 8 bytes ki hoti hai
            if (rowVersion == null ||
                rowVersion.Length != 8)
            {
                throw new RideOperationException(
                    400,
                    "A valid row version is required."
                );
            }
        }

        private static void ValidateEditableRide(
            RideShare ride,
            byte[] rowVersion)
        {
            if (!ride.RowVersion.SequenceEqual(rowVersion))
            {
                throw new RideOperationException(
                    409,
                    "Ride was modified. Retrieve the latest ride."
                );
            }

            // Sirf scheduled ride edit ya cancel karna
            if (ride.RideStatus != "Scheduled")
            {
                throw new RideOperationException(
                    409,
                    "Only scheduled rides can be modified."
                );
            }
        }


        // ==========================================
        // 15. EXISTING REQUESTS AND BOOKINGS CHECK
        // ==========================================

        private async Task EnsureNoRideRequestsAsync(
            RideShare ride)
        {
            bool hasRequests = await _db.RideShares
                .AnyAsync(r =>
                    r.RideShareId == ride.RideShareId &&
                    r.RideRequests.Any()
                );

            bool hasBookings = ride.RideSeats
                .Any(s => s.BookingId.HasValue);

            if (hasRequests || hasBookings)
            {
                throw new RideOperationException(
                    409,
                    "Ride has existing requests or bookings."
                );
            }
        }


        // ==========================================
        // 16. REUSABLE RIDE QUERY
        // ==========================================

        private IQueryable<RideShare> GetRideQuery()
        {
            // Related seats, stops aur preferences load karna
            return _db.RideShares
                .Include(r => r.RideSeats)
                .Include(r => r.Stopovers)
                .Include(r => r.JourneyPreferences)
                .AsSplitQuery();
        }


        // ==========================================
        // 17. MAP ENTITY TO RESPONSE DTO
        // ==========================================

        private static DriverRideResponseDto MapResponse(
            RideShare ride)
        {
            DriverRideResponseDto result =
                new DriverRideResponseDto();

            result.RideShareId = ride.RideShareId;

            result.DriverUserId =
                ride.DriverUserId ?? 0;
            // Driver ki ride ka mode return karna
            result.RideMode = ride.RideMode;

            result.VehicleId = ride.VehicleId;

            result.Origin = ride.Origin ?? "";

            result.Destination = ride.Destination ?? "";

            result.Pickup = ReadCoordinate(
                ride.OriginLatitude,
                ride.OriginLongitude
            );

            result.DropOff = ReadCoordinate(
                ride.DestinationLatitude,
                ride.DestinationLongitude
            );

            result.RouteDistanceKm =
                ride.RouteDistanceKm;

            result.DepartureTime =
                ride.DepartureTime;

            result.TotalSeats =
                ride.RideSeats.Count;

            // Sirf unallocated seats count karna
            result.AvailableSeats = ride.RideSeats
                .Count(s => s.BookingId == null);

            result.LuggageCapacity =
                ride.LuggageCapacity ?? 0;

            result.DetourToleranceKm =
                ride.DetourToleranceKm ?? 0;

            result.JourneyCost =
                ride.JourneyCost;

            result.RideStatus =
                ride.RideStatus ?? "";

            result.Visibility =
                ride.Visibility ?? "";
            result.GroupId = ride.GroupId;
            result.GroupScheduleId = ride.GroupScheduleId;

            result.RowVersion = ride.RowVersion;

            // Saved route geometry read karna
            if (!string.IsNullOrWhiteSpace(
                ride.RouteGeometryJson))
            {
                try
                {
                    result.Geometry =
                        JsonSerializer.Deserialize<
                            RouteGeometryDto>(
                            ride.RouteGeometryJson,
                            JsonOptions
                        );
                }
                catch (JsonException)
                {
                    result.Geometry = null;
                }
            }

            // Stopovers ko order ke mutabiq return karna
            foreach (var stop in ride.Stopovers
                .OrderBy(s => s.StopOrder))
            {
                if (!stop.Latitude.HasValue ||
                    !stop.Longitude.HasValue)
                {
                    continue;
                }

                result.Stopovers.Add(
                    new RideStopoverResponseDto
                    {
                        StopoverId = stop.StopoverId,

                        LocationName =
                            stop.LocationName ?? "",

                        Latitude =
                            (double)stop.Latitude.Value,

                        Longitude =
                            (double)stop.Longitude.Value,

                        StopOrder =
                            stop.StopOrder ?? 0,

                        RouteKm =
                            stop.RouteKm ?? 0,

                        EstimatedArrivalTime =
                            stop.EstimatedArrivalTime
                    }
                );
            }

            // Saved preferences return karna
            foreach (var preference in
                ride.JourneyPreferences)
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
                        AllowCompromise = preference.AllowCompromise,
                    }
                );
            }

            return result;
        }


        // Nullable database coordinates ko DTO banana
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
        // Ride mode ke mutabiq departure time set karna
        private void PrepareDepartureTime(
            PublishRideRequestDto request)
        {
            if (request.RideMode == "Instant")
            {
                // Instant ride ka departure server calculate karega
                request.DepartureTime =
                    DateTimeOffset.UtcNow.AddMinutes(
                        _timing.InstantDepartureMinutes
                    );
            }
            else if (request.RideMode != "Scheduled")
            {
                throw new RideOperationException(
                    400,
                    "Ride mode must be Instant or Scheduled."
                );
            }
        }
    }
}
