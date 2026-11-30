using System.Data;

using fyp_Humrah.Data;
using fyp_Humrah.Models;
using fyp_Humrah.DTOs.RideTracking;

using fyp_Humrah.Services.RideManagement.DriverRide;
using fyp_Humrah.Services.Common.RealTime;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace fyp_Humrah.Services.Common.RideTracking
{
    public class RideTrackingService : IRideTrackingService
    {
        private readonly customDbContext _db;

        private readonly TrackingOptions _options;

        // IRealtimeService: transaction ke baad refresh event bhejne wali service.
        private readonly IRealtimeService _realtime;

        public RideTrackingService(
            customDbContext db,
            IOptions<TrackingOptions> options,
            IRealtimeService realtime)
        {
            _db = db;

            _options = options.Value;
            _realtime = realtime;
        }


        // ==========================================
        // 1. ENABLE OR DISABLE LOCATION SHARING
        // ==========================================

        public async Task<ParticipantLocationDto> SetSharingAsync(
            int userId,
            int rideId,
            LocationSharingDto request)
        {
            if (!request.Enabled.HasValue)
            {
                throw new RideOperationException(
                    400,
                    "Location sharing consent is required."
                );
            }

            // Lifecycle aur GPS changes ko synchronize karna
            using var transaction =
                await _db.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable
                );
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireRideAsync(_db, rideId);

            var ride = await LockRideAsync(rideId);

            DateTime now = DateTime.UtcNow;

            // User driver hai ya associated rider
            var booking = await ValidateParticipantAsync(
                ride,
                userId,
                request.BookingId,
                now,
                allowDisable: !request.Enabled.Value
            );

            // User ki existing tracking row retrieve karna
            var liveStatus = await FindStatusAsync(
                rideId,
                userId,
                request.BookingId
            );

            // Agar tracking row pehle nahi bani toh create karna
            if (liveStatus == null)
            {
                liveStatus = new RideLiveStatus
                {
                    RideShareId = rideId,

                    UserId = userId,

                    BookingId = request.BookingId,

                    ParticipantRole =
                        booking == null ? "Driver" : "Rider",

                    LocationSharingEnabled = false,

                    StatusChangedAt = now,

                    LastUpdatedAt = now
                };

                _db.Set<RideLiveStatus>().Add(liveStatus);
            }

            // Current travel status backend se set karna
            UpdateTravelStatus(
                liveStatus,
                ride,
                booking,
                now
            );

            bool enabled = request.Enabled.Value;

            // Sirf consent change hone par GPS reset karna
            if (liveStatus.LocationSharingEnabled != enabled)
            {
                ClearLocation(liveStatus);

                liveStatus.StatusChangedAt = now;
            }

            liveStatus.LocationSharingEnabled = enabled;

            if (enabled)
            {
                // User ne sharing dobara enable ki hai
                liveStatus.TrackingEndedAt = null;
            }
            else
            {
                // Purani location kisi ko expose nahi karni
                ClearLocation(liveStatus);

                liveStatus.TrackingEndedAt ??= now;
            }

            liveStatus.LastUpdatedAt = now;

            // Driver sharing band kare toh GPS se derived data clear karna
            if (booking == null && !enabled)
            {
                await RemainingRideStops.InvalidateEstimatesAsync(_db, rideId);
                await RemainingRideStops.RemoveNavigationAsync(_db, rideId);
            }

            await _db.SaveChangesAsync();

            await transaction.CommitAsync();

            // GPS ya consent change commit hone ke baad authorized refresh.
            await _realtime.TrackingChangedAsync(rideId, request.BookingId);

            return MapLocation(
                liveStatus,
                ride,
                booking,
                DateTime.UtcNow
            );
        }


        // ==========================================
        // 2. UPDATE CURRENT GPS LOCATION
        // ==========================================

        public async Task<ParticipantLocationDto> UpdateLocationAsync(
            int userId,
            int rideId,
            LocationUpdateDto request)
        {
            // Mobile se received GPS information validate karna
            ValidateLocation(request);

            using var transaction =
                await _db.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable
                );
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireRideAsync(_db, rideId);

            // Lifecycle change ke saath conflict avoid karna
            var ride = await LockRideAsync(rideId);

            DateTime now = DateTime.UtcNow;

            var booking = await ValidateParticipantAsync(
                ride,
                userId,
                request.BookingId,
                now
            );

            // Existing tracking record retrieve karna
            var liveStatus = await FindStatusAsync(
                rideId,
                userId,
                request.BookingId
            );

            // Explicit sharing permission ke baghair GPS save nahi karni
            if (liveStatus == null ||
                liveStatus.LocationSharingEnabled != true ||
                liveStatus.TrackingEndedAt.HasValue)
            {
                throw new RideOperationException(
                    409,
                    "Enable location sharing first."
                );
            }

            // Mobile timestamp UTC mein convert karna
            DateTime capturedAt =
                request.CapturedAt!.Value.UtcDateTime;

            // Bohat purani location accept nahi karni
            if (capturedAt <
                now.AddSeconds(-_options.StaleLocationSeconds))
            {
                throw new RideOperationException(
                    400,
                    "GPS location is too old."
                );
            }

            // Future timestamp accept nahi karna
            if (capturedAt >
                now.AddSeconds(_options.MaximumFutureSeconds))
            {
                throw new RideOperationException(
                    400,
                    "GPS timestamp is ahead of server time."
                );
            }

            // Sharing enable hone se pehle capture hui
            // location dobara upload nahi karni
            if (liveStatus.StatusChangedAt.HasValue &&
                capturedAt <
                    liveStatus.StatusChangedAt.Value.AddSeconds(
                        -_options.MaximumFutureSeconds
                    ) &&
                !liveStatus.Latitude.HasValue)
            {
                throw new RideOperationException(
                    409,
                    "Capture a fresh GPS location."
                );
            }

            // Older GPS reading latest location overwrite na kare
            if (liveStatus.LocationCapturedAt.HasValue &&
                capturedAt <= liveStatus.LocationCapturedAt.Value)
            {
                throw new RideOperationException(
                    409,
                    "A newer location already exists."
                );
            }

            // Latest GPS location database mein update karna
            liveStatus.Latitude =
                Math.Round(request.Latitude!.Value, 6);

            liveStatus.Longitude =
                Math.Round(request.Longitude!.Value, 6);

            liveStatus.LocationAccuracyMeters =
                Math.Round(request.AccuracyMeters!.Value, 2);

            liveStatus.HeadingDegrees =
                request.HeadingDegrees;

            liveStatus.SpeedKmh =
                request.SpeedKmh.HasValue
                    ? Math.Round(request.SpeedKmh.Value, 2)
                    : null;

            // Device ne location kab capture ki
            liveStatus.LocationCapturedAt = capturedAt;

            // Server ne location kab receive ki
            liveStatus.LocationReceivedAt = now;

            liveStatus.LastUpdatedAt = now;

            // Driver aur rider ki state backend se update karna
            UpdateTravelStatus(
                liveStatus,
                ride,
                booking,
                now
            );

            // Route progress navigation module calculate karega
            // Mobile se arbitrary route progress accept nahi karna
            liveStatus.RouteProgressKm = null;

            await _db.SaveChangesAsync();

            await transaction.CommitAsync();

            // GPS ya consent change commit hone ke baad authorized refresh.
            await _realtime.TrackingChangedAsync(rideId, request.BookingId);

            return MapLocation(
                liveStatus,
                ride,
                booking,
                DateTime.UtcNow
            );
        }


        // ==========================================
        // 3. GET AUTHORIZED LIVE TRACKING
        // ==========================================

        public async Task<RideTrackingDto> GetTrackingAsync(
            int userId,
            int rideId)
        {
            // Short transaction se cancellation aur location
            // sharing changes ke saath consistent read karna
            using var transaction =
                await _db.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable
                );
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireRideAsync(_db, rideId);

            var ride = await LockRideAsync(rideId);

            DateTime now = DateTime.UtcNow;

            bool isDriver =
                ride.DriverUserId == userId;

            // Completed ya cancelled ride ki live locations nahi deni
            if (ride.RideStatus != "Scheduled" &&
                ride.RideStatus != "InProgress")
            {
                throw new RideOperationException(
                    404,
                    "Active ride not found."
                );
            }

            // Active passenger bookings retrieve karna
            var bookings = await _db.Set<RideBooking>()
                .AsNoTracking()
                .Where(b =>
                    b.RideShareId == rideId &&

                    (
                        b.BookingStatus == "Confirmed" ||
                        b.BookingStatus == "Arrived" ||
                        b.BookingStatus == "PickedUp"
                    )
                )
                .ToListAsync();

            // Unrelated users aur pending requests ko access nahi dena
            if (!isDriver)
            {
                var ownBooking = bookings.FirstOrDefault(b =>
                    b.RiderUserId == userId
                );

                if (ownBooking == null ||
                    !CanTrackRider(ride, ownBooking, now))
                {
                    throw new RideOperationException(
                        404,
                        "Active ride not found."
                    );
                }
            }

            // Ride ki latest GPS rows retrieve karna
            var locations = await _db.Set<RideLiveStatus>()
                .AsNoTracking()
                .Where(s =>
                    s.RideShareId == rideId &&
                    (
                        isDriver ||
                        s.UserId == userId ||
                        (
                            s.ParticipantRole == "Driver" &&
                            s.BookingId == null &&
                            s.UserId == ride.DriverUserId
                        )
                    )
                )
                .ToListAsync();

            RideTrackingDto result = new RideTrackingDto
            {
                RideShareId = rideId,

                RideMode = ride.RideMode,

                RideStatus = ride.RideStatus ?? "",

                ServerTime = new DateTimeOffset(now)
            };

            // Driver ki tracking row identify karna
            var driverStatus = locations.SingleOrDefault(s =>
                s.ParticipantRole == "Driver" &&
                s.BookingId == null &&
                s.UserId == ride.DriverUserId
            );

            // Driver journey start hone ke baad location share karega
            if (driverStatus != null &&
                ride.RideStatus == "InProgress")
            {
                result.Driver = MapLocation(
                    driverStatus,
                    ride,
                    null,
                    now
                );
            }

            // Authorized riders ki locations add karna
            foreach (var booking in bookings)
            {
                // Rider kisi doosre passenger ko track nahi kar sakta
                if (!isDriver &&
                    booking.RiderUserId != userId)
                {
                    continue;
                }

                if (!CanTrackRider(ride, booking, now))
                {
                    continue;
                }

                var riderStatus = locations.SingleOrDefault(s =>
                    s.BookingId == booking.BookingId &&
                    s.UserId == booking.RiderUserId &&
                    s.ParticipantRole == "Rider"
                );

                if (riderStatus == null)
                {
                    continue;
                }

                // Driver ko opted-out rider ki location nahi dikhani
                if (isDriver &&
                    (
                        riderStatus.LocationSharingEnabled != true ||
                        riderStatus.TrackingEndedAt.HasValue
                    ))
                {
                    continue;
                }

                result.Riders.Add(
                    MapLocation(
                        riderStatus,
                        ride,
                        booking,
                        now
                    )
                );
            }

            await transaction.CommitAsync();

            return result;
        }


        // ==========================================
        // 4. VALIDATE PARTICIPANT OWNERSHIP
        // ==========================================

        private async Task<RideBooking?> ValidateParticipantAsync(
            RideShare ride,
            int userId,
            int? bookingId,
            DateTime now,
            bool allowDisable = false)
        {
            // Booking ID null hai toh driver hona chahiye
            if (!bookingId.HasValue)
            {
                if (ride.DriverUserId != userId)
                {
                    throw new RideOperationException(
                        404,
                        "Ride not found."
                    );
                }

                // Instant aur scheduled dono mein driver
                // tracking ride start hone ke baad hogi
                if (!allowDisable &&
                    ride.RideStatus != "InProgress")
                {
                    throw new RideOperationException(
                        409,
                        "Start the ride before enabling tracking."
                    );
                }

                return null;
            }

            // Invalid booking ID reject karna
            if (bookingId.Value <= 0)
            {
                throw new RideOperationException(
                    400,
                    "Invalid booking ID."
                );
            }

            // Rider sirf apni booking ki location update kar sakta hai
            var booking = await _db.Set<RideBooking>()
                .AsNoTracking()
                .FirstOrDefaultAsync(b =>
                    b.BookingId == bookingId.Value &&
                    b.RideShareId == ride.RideShareId &&
                    b.RiderUserId == userId
                );

            if (booking == null ||
                ride.DriverUserId == userId)
            {
                throw new RideOperationException(
                    404,
                    "Booking not found."
                );
            }

            // Ride aur booking ki current state validate karna
            if (!allowDisable &&
                !CanTrackRider(ride, booking, now))
            {
                throw new RideOperationException(
                    409,
                    "Tracking is not available for this booking."
                );
            }

            return booking;
        }


        // ==========================================
        // 5. CHECK RIDER TRACKING WINDOW
        // ==========================================

        private bool CanTrackRider(
            RideShare ride,
            RideBooking booking,
            DateTime now)
        {
            // Sirf active passenger booking track karni hai
            if (booking.BookingStatus != "Confirmed" &&
                booking.BookingStatus != "Arrived" &&
                booking.BookingStatus != "PickedUp")
            {
                return false;
            }

            // Active ride mein location sharing allowed hai
            if (ride.RideStatus == "InProgress")
            {
                return true;
            }

            // Scheduled ride departure se pehle tracking window
            if (ride.RideStatus == "Scheduled" &&
                ride.DepartureTime.HasValue)
            {
                DateTime earliestTracking =
                    ride.DepartureTime.Value.AddMinutes(
                        -_options.RiderEarlyTrackingMinutes
                    );

                return
                    now >= earliestTracking &&
                    now <= ride.DepartureTime.Value;
            }

            return false;
        }


        // ==========================================
        // 6. FIND EXISTING TRACKING ROW
        // ==========================================

        private async Task<RideLiveStatus?> FindStatusAsync(
            int rideId,
            int userId,
            int? bookingId)
        {
            string role =
                bookingId.HasValue ? "Rider" : "Driver";

            // Same participant ke liye aik latest location row
            return await _db.Set<RideLiveStatus>()
                .SingleOrDefaultAsync(s =>
                    s.RideShareId == rideId &&
                    s.UserId == userId &&
                    s.BookingId == bookingId &&
                    s.ParticipantRole == role
                );
        }


        // ==========================================
        // 7. VALIDATE GPS DATA
        // ==========================================

        private void ValidateLocation(
            LocationUpdateDto request)
        {
            if (!request.Latitude.HasValue ||
                !request.Longitude.HasValue ||
                !request.AccuracyMeters.HasValue ||
                !request.CapturedAt.HasValue)
            {
                throw new RideOperationException(
                    400,
                    "GPS coordinates, accuracy and timestamp are required."
                );
            }

            // Coordinates ki valid geographical range
            if (request.Latitude.Value < -90 ||
                request.Latitude.Value > 90 ||
                request.Longitude.Value < -180 ||
                request.Longitude.Value > 180)
            {
                throw new RideOperationException(
                    400,
                    "Invalid GPS coordinates."
                );
            }

            // Bohat inaccurate GPS reading accept nahi karni
            if (request.AccuracyMeters.Value <= 0 ||
                request.AccuracyMeters.Value >
                    _options.MaximumAccuracyMeters)
            {
                throw new RideOperationException(
                    400,
                    "GPS accuracy is insufficient."
                );
            }

            // Heading ki valid range 0 se 359 degrees
            if (request.HeadingDegrees.HasValue &&
                (
                    request.HeadingDegrees.Value < 0 ||
                    request.HeadingDegrees.Value > 359
                ))
            {
                throw new RideOperationException(
                    400,
                    "Invalid heading."
                );
            }

            // Speed ki basic sanity check
            if (request.SpeedKmh.HasValue &&
                (
                    request.SpeedKmh.Value < 0 ||
                    request.SpeedKmh.Value > 250
                ))
            {
                throw new RideOperationException(
                    400,
                    "Invalid speed."
                );
            }
        }


        // ==========================================
        // 8. UPDATE PARTICIPANT TRAVEL STATUS
        // ==========================================

        private static void UpdateTravelStatus(
            RideLiveStatus liveStatus,
            RideShare ride,
            RideBooking? booking,
            DateTime now)
        {
            // TravelStatus frontend se receive nahi karna
            // Driver ka status ride se aur rider ka booking se lena
            string currentStatus =
                booking == null
                    ? ride.RideStatus ?? ""
                    : booking.BookingStatus ?? "";

            if (liveStatus.TravelStatus != currentStatus)
            {
                liveStatus.TravelStatus = currentStatus;

                liveStatus.StatusChangedAt = now;
            }
        }


        // ==========================================
        // 9. CLEAR PRIVATE GPS DATA
        // ==========================================

        private static void ClearLocation(
            RideLiveStatus liveStatus)
        {
            // Sharing disable hone par coordinates remove karna
            liveStatus.Latitude = null;

            liveStatus.Longitude = null;

            liveStatus.LocationAccuracyMeters = null;

            liveStatus.HeadingDegrees = null;

            liveStatus.SpeedKmh = null;

            liveStatus.RouteProgressKm = null;

            liveStatus.LocationReceivedAt = null;

            // Last captured timestamp preserve karna
            // Taa ke purani GPS reading dobara accept na ho
        }


        // ==========================================
        // 10. MAP AUTHORIZED LOCATION RESPONSE
        // ==========================================

        private ParticipantLocationDto MapLocation(
            RideLiveStatus status,
            RideShare ride,
            RideBooking? booking,
            DateTime now)
        {
            // Sharing active honi chahiye
            bool enabled =
                status.LocationSharingEnabled == true &&
                !status.TrackingEndedAt.HasValue;

            // GPS reading ki freshness check karna
            bool stale =
                !status.LocationCapturedAt.HasValue ||
                !status.LocationReceivedAt.HasValue ||

                status.LocationCapturedAt.Value <
                    now.AddSeconds(
                        -_options.StaleLocationSeconds
                    ) ||

                status.LocationReceivedAt.Value <
                    now.AddSeconds(
                        -_options.StaleLocationSeconds
                    );

            // Sirf valid aur fresh coordinates return karna
            bool showLocation =
                enabled &&
                !stale &&
                status.Latitude.HasValue &&
                status.Longitude.HasValue &&
                status.LocationAccuracyMeters.HasValue;

            // Navigation ke liye stricter accuracy chahiye
            bool accurateForNavigation =
                showLocation &&
                status.LocationAccuracyMeters!.Value <=
                    _options.NavigationAccuracyMeters;

            return new ParticipantLocationDto
            {
                UserId = Convert.ToInt32(status.UserId),

                BookingId = status.BookingId,

                ParticipantRole =
                    status.ParticipantRole ?? "",

                TravelStatus =
                    booking == null
                        ? ride.RideStatus ?? ""
                        : booking.BookingStatus ?? "",

                LocationSharingEnabled = enabled,

                Latitude =
                    showLocation ? status.Latitude : null,

                Longitude =
                    showLocation ? status.Longitude : null,

                AccuracyMeters =
                    showLocation
                        ? status.LocationAccuracyMeters
                        : null,

                HeadingDegrees =
                    showLocation
                        ? status.HeadingDegrees
                        : null,

                SpeedKmh =
                    showLocation
                        ? status.SpeedKmh
                        : null,

                RouteProgressKm =
                    showLocation
                        ? status.RouteProgressKm
                        : null,

                CapturedAt =
                    showLocation
                        ? AsUtc(status.LocationCapturedAt)
                        : null,

                ReceivedAt =
                    showLocation
                        ? AsUtc(status.LocationReceivedAt)
                        : null,

                IsLocationStale = stale,

                IsAccurateForNavigation =
                    accurateForNavigation
            };
        }


        // ==========================================
        // 11. SQL SERVER RIDE LOCK
        // ==========================================

        private async Task<RideShare> LockRideAsync(
            int rideId)
        {
            // Lifecycle aur booking service ki same locking strategy
            var ride = await _db.Set<RideShare>()
                .FromSqlInterpolated($@"
                    SELECT *
                    FROM dbo.RideShare WITH (UPDLOCK, HOLDLOCK)
                    WHERE RideShareId = {rideId}
                ")
                .SingleOrDefaultAsync();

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
        // 12. UTC TIMESTAMP HELPER
        // ==========================================

        private static DateTimeOffset? AsUtc(DateTime? value)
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
