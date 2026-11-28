using fyp_Humrah.BusinessLogic.Matching;
using fyp_Humrah.Data;
using fyp_Humrah.Models;
using fyp_Humrah.Services.Groups;
using fyp_Humrah.Services.RideManagement.DriverRide;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace fyp_Humrah.Services.Matching.MatchingFilters
{
    public class MatchingFilterService
        : IMatchingFilterService
    {
        private readonly customDbContext _db;
        private readonly GroupRideAccessService _groupAccess;

        public MatchingFilterService(
            customDbContext db, GroupRideAccessService groupAccess)
        {
            _db = db;
            _groupAccess = groupAccess;
        }


        // ==========================================
        // 1. GET BASIC CANDIDATE RIDES
        // ==========================================

        public async Task<List<RideShare>>
            GetCandidateRidesAsync(
                int userId,
                int tripPlanId)
        {
            DateTime now = DateTime.UtcNow;

            // Rider ka apna active trip plan retrieve karna
            var plan = await _db.Set<RiderTripPlan>()
                .AsNoTracking()
                .FirstOrDefaultAsync(p =>
                    p.TripPlanId == tripPlanId &&
                    p.UserId == userId
                );

            if (plan == null)
            {
                throw new RideOperationException(
                    404,
                    "Trip plan not found."
                );
            }

            if (plan.PlanStatus != "Active" ||
                !plan.ExpiresAt.HasValue ||
                plan.ExpiresAt.Value <= now ||
                !plan.DepartureWindowEnd.HasValue ||
                plan.DepartureWindowEnd.Value <= now)
            {
                throw new RideOperationException(
                    409,
                    "Trip plan is inactive or expired."
                );
            }

            if (!plan.RequiredSeats.HasValue ||
                plan.RequiredSeats.Value <= 0)
            {
                throw new RideOperationException(
                    400,
                    "Invalid required seats."
                );
            }

            // Sirf basic SQL filters pass karne wali rides
            var rides = await _groupAccess.VisibleRides(
                _db.Set<RideShare>().AsNoTracking(), userId, now)
                .Where(r =>
                    r.RideStatus == "Scheduled" &&

                    r.DriverUserId != null &&

                    r.DriverUserId != userId &&

                    r.DepartureTime > now &&

                    r.DepartureTime <=
                        plan.DepartureWindowEnd &&

                    r.RouteGeometryJson != null &&

                    r.RouteDistanceKm > 0 &&

                    r.RideSeats.Count(s =>
                        s.BookingId == null
                    ) >= plan.RequiredSeats.Value
                )
                .OrderBy(r => r.DepartureTime)
                .ToListAsync();

            List<RideShare> compatibleRides =
                new List<RideShare>();

            // Har candidate ki detailed compatibility
            foreach (var ride in rides)
            {
                bool compatible =
                    await IsCompatibleAsync(ride, plan);

                if (compatible)
                {
                    compatibleRides.Add(ride);
                }
            }

            return compatibleRides;
        }


        // ==========================================
        // 2. DRIVER AND PASSENGER COMPATIBILITY
        // ==========================================

        public async Task<Dictionary<int, bool>?>
            GetCompatibleAgreementAsync(
                RideShare ride,
                RiderTripPlan plan)
        {
            DateTime now = DateTime.UtcNow;

            // Ride aur plan ka active hona zaroori hai
            if (ride.RideStatus != "Scheduled" ||
                !ride.DriverUserId.HasValue ||
                !ride.VehicleId.HasValue ||
                !ride.DepartureTime.HasValue ||
                ride.DepartureTime.Value <= now ||
                plan.PlanStatus != "Active" ||
                !plan.ExpiresAt.HasValue ||
                plan.ExpiresAt.Value <= now ||
                !plan.DepartureWindowEnd.HasValue ||
                plan.DepartureWindowEnd.Value <= now)
            {
                return null;
            }

            // Apni ride ke saath match nahi karna
            if (!plan.UserId.HasValue ||
                ride.DriverUserId == plan.UserId)
            {
                return null;
            }

            if (!await _groupAccess.IsVisibleAsync(
                ride.RideShareId, plan.UserId.Value, now))
                return null;

            // Rider ki seat requirement
            if (!plan.RequiredSeats.HasValue ||
                plan.RequiredSeats.Value <= 0)
            {
                return null;
            }

            // Vehicle ownership aur verification
            bool validVehicle = await fyp_Humrah.Services.VehicleManagement.VehicleEligibility.Query(_db)
                .AnyAsync(v =>
                    v.VehicleId == ride.VehicleId &&
                    v.UserId == ride.DriverUserId &&
                    v.IsVerified == true &&
                    v.PassengerCapacity > 0
                );

            if (!validVehicle)
            {
                return null;
            }

            // Ride ki actual seat inventory retrieve karna
            var seats = await _db.Set<RideSeat>()
                .AsNoTracking()
                .Where(s =>
                    s.RideShareId == ride.RideShareId
                )
                .ToListAsync();

            int availableSeats = seats.Count(s =>
                s.BookingId == null
            );

            if (availableSeats < plan.RequiredSeats.Value)
            {
                return null;
            }

            // Preference catalog retrieve karna
            var catalog = await _db.Set<Preference>()
                .AsNoTracking()
                .ToDictionaryAsync(
                    p => p.PreferenceId
                );

            var smokingPreference = catalog.Values
                .SingleOrDefault(p =>
                    p.PreferenceCode ==
                        "JOURNEY_SMOKING_ALLOWED" &&
                    p.CreatedByUserId == null
                );

            if (smokingPreference == null)
            {
                throw new RideOperationException(
                    503,
                    "Smoking preference is not configured."
                );
            }

            // Tamam participants ki preferences
            List<List<JourneyPreference>> participants =
                new List<List<JourneyPreference>>();

            // Driver ki saved journey preferences
            var driverPreferences =
                await _db.Set<JourneyPreference>()
                    .AsNoTracking()
                    .Where(p =>
                        p.RideShareId == ride.RideShareId
                    )
                    .ToListAsync();

            participants.Add(driverPreferences);

            // New rider ki saved journey preferences
            var riderPreferences =
                await _db.Set<JourneyPreference>()
                    .AsNoTracking()
                    .Where(p =>
                        p.RiderTripPlanId ==
                            plan.TripPlanId
                    )
                    .ToListAsync();

            participants.Add(riderPreferences);

            // New rider ke luggage bags
            int totalLuggage =
                plan.LuggageBags ?? 0;

            if (totalLuggage < 0)
            {
                return null;
            }

            // Already booked passengers ki IDs
            var bookingIds = seats
                .Where(s => s.BookingId.HasValue)
                .Select(s => s.BookingId!.Value)
                .Distinct()
                .ToList();
            // Existing bookings ki confirmed preferences
            Dictionary<int, bool> lockedValues =
                new Dictionary<int, bool>();
            // Har existing booking ki preferences load karna
            foreach (int bookingId in bookingIds)
            {
                var booking =
                    await _db.Set<RideBooking>()
                        .AsNoTracking()
                        .FirstOrDefaultAsync(b =>
                            b.BookingId == bookingId &&
                            b.RideShareId ==
                                ride.RideShareId
                        );

                // Inconsistent booking data accept nahi karna
                if (booking == null)
                {
                    return null;
                }

                // Already booked rider ko dobara
                // same ride recommend nahi karni
                if (booking.RiderUserId == plan.UserId)
                {
                    return null;
                }

                // Booking ki original ride request
                var request =
                    await _db.Set<RideRequest>()
                        .AsNoTracking()
                        .FirstOrDefaultAsync(r =>
                            r.RequestId ==
                                booking.RequestId &&

                            r.RideShareId ==
                                ride.RideShareId &&

                            r.RiderUserId ==
                                booking.RiderUserId
                        );

                if (request == null)
                {
                    return null;
                }
                // Already booked passenger ka agreement read karna
                if (string.IsNullOrWhiteSpace(
                    request.PreferenceAgreementJson))
                {
                    return null;
                }

                Dictionary<int, bool>? savedAgreement;

                try
                {
                    savedAgreement =
                        JsonSerializer.Deserialize<
                            Dictionary<int, bool>>(
                                request.PreferenceAgreementJson
                            );
                }
                catch (JsonException)
                {
                    return null;
                }

                // Har booking mein smoking agreement hona chahiye
                if (savedAgreement == null ||
                    !savedAgreement.ContainsKey(
                        smokingPreference.PreferenceId))
                {
                    return null;
                }

                foreach (var item in savedAgreement)
                {
                    // Confirmed preference ko validate karna
                    if (!catalog.TryGetValue(
                            item.Key,
                            out var definition) ||
                        definition.ValueType != "Boolean")
                    {
                        return null;
                    }

                    // Existing agreements contradictory nahi hone chahiye
                    if (lockedValues.TryGetValue(
                            item.Key,
                            out bool previousValue) &&
                        previousValue != item.Value)
                    {
                        return null;
                    }

                    lockedValues[item.Key] = item.Value;
                }
                // Booked passenger ka original trip plan
                var passengerPlan =
                    await _db.Set<RiderTripPlan>()
                        .AsNoTracking()
                        .FirstOrDefaultAsync(p =>
                            p.TripPlanId ==
                                request.TripPlanId &&

                            p.UserId ==
                                booking.RiderUserId
                        );

                if (passengerPlan == null)
                {
                    return null;
                }

                // Passenger ki saved journey preferences
                var passengerPreferences =
                    await _db.Set<JourneyPreference>()
                        .AsNoTracking()
                        .Where(p =>
                            p.RiderTripPlanId ==
                                passengerPlan.TripPlanId
                        )
                        .ToListAsync();

                participants.Add(
                    passengerPreferences
                );

                // Passenger ki booking request ka luggage
                int passengerLuggage =
                    Convert.ToInt32(request.LuggageBags);

                if (passengerLuggage < 0)
                {
                    return null;
                }

                totalLuggage += passengerLuggage;
            }

            // Physical luggage capacity compromise
            // se exceed nahi kar sakte
            int luggageCapacity =
                ride.LuggageCapacity ?? 0;

            if (totalLuggage > luggageCapacity)
            {
                return null;
            }

            bool compatible =
                PreferenceCompatibilityCalculator
                    .IsGroupCompatible(
                        participants,
                        catalog,
                        smokingPreference.PreferenceId,
                        totalLuggage
                    );

            if (!compatible)
            {
                return null;
            }

            // Confirmed aur strict preferences se agreement banana
            return PreferenceCompatibilityCalculator
                .ResolveBooleanAgreement(
                    participants,
                    catalog,
                    lockedValues
                );
        }
        public async Task<bool> IsCompatibleAsync(
    RideShare ride,
    RiderTripPlan plan)
        {
            var agreement =
                await GetCompatibleAgreementAsync(
                    ride,
                    plan
                );

            return agreement != null;
        }
    }
}
