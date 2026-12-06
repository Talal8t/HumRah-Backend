using System.Text.Json;
using fyp_Humrah.Data;
using fyp_Humrah.Models;
using fyp_Humrah.Services.RideManagement.DriverRide;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Services.Common.RideTracking
{
    public static class RemainingRideStops
    {
        public static async Task<List<Stopover>> LoadAsync(
            customDbContext db,
            int rideId)
        {
            // Ride ke tamam ordered stops read karna
            var stops = await db.Set<Stopover>()
                .AsNoTracking()
                .Where(s => s.RideShareId == rideId)
                .OrderBy(s => s.RouteKm)
                .ThenBy(s => s.StopoverId)
                .ToListAsync();

            var bookings = await db.Set<RideBooking>()
                .AsNoTracking()
                .Where(b => b.RideShareId == rideId)
                .ToDictionaryAsync(b => b.BookingId);

            // Manual completion aur passenger action se retire huay optional stops alag parhna
            var eventData = await db.Set<RideEvent>()
                .AsNoTracking()
                .Where(e => e.RideShareId == rideId &&
                    ((e.BookingId == null && e.EventType == "DriverStopCompleted") ||
                     (e.BookingId != null &&
                      (e.EventType == "DriverArrived" ||
                       e.EventType == "PassengerPickedUp" ||
                       e.EventType == "PassengerDroppedOff")) ||
                     (e.BookingId == null && (e.EventType == "RideCompleted" ||
                       e.EventType == "DriverWaypointRetired"))))
                .Select(e => new { e.EventType, e.EventDataJson })
                .ToListAsync();

            HashSet<int> inactiveDriverStops = new();
            foreach (var item in eventData)
            {
                bool manualCompletion = item.EventType == "DriverStopCompleted";
                if (string.IsNullOrWhiteSpace(item.EventDataJson))
                {
                    // Purane passenger events mein retirement metadata nahin hota.
                    if (manualCompletion) throw InvalidStops();
                    continue;
                }

                try
                {
                    using var document = JsonDocument.Parse(item.EventDataJson);
                    var data = document.RootElement;
                    if (data.ValueKind != JsonValueKind.Object) throw InvalidStops();

                    if (manualCompletion)
                    {
                        if (!data.TryGetProperty("stopoverId", out var value) ||
                            !value.TryGetInt32(out int id) || id <= 0)
                            throw InvalidStops();
                        inactiveDriverStops.Add(id);
                    }
                    else if (data.TryGetProperty("retiredDriverStopIds", out var retired))
                    {
                        // Retire ka matlab route se hataana hai, physically visit karna nahin.
                        if (retired.ValueKind != JsonValueKind.Array) throw InvalidStops();
                        foreach (var value in retired.EnumerateArray())
                        {
                            if (!value.TryGetInt32(out int id) || id <= 0)
                                throw InvalidStops();
                            inactiveDriverStops.Add(id);
                        }
                    }
                }
                catch (JsonException)
                {
                    throw InvalidStops();
                }
                catch (InvalidOperationException)
                {
                    throw InvalidStops();
                }
            }

            // Confirmed passenger ka pickup aur dropoff lazmi hai
            foreach (var booking in bookings.Values)
            {
                if (booking.BookingStatus != "Confirmed" &&
                    booking.BookingStatus != "Arrived" &&
                    booking.BookingStatus != "PickedUp")
                    continue;

                var own = stops.Where(s =>
                    s.BookingId == booking.BookingId).ToList();

                if (own.Count != 2 ||
                    own[0].StopType != "Pickup" ||
                    own[1].StopType != "Dropoff" ||
                    !own[0].StopOrder.HasValue ||
                    !own[1].StopOrder.HasValue ||
                    own[0].StopOrder >= own[1].StopOrder)
                    throw InvalidStops();
            }

            List<Stopover> remaining = new();
            foreach (var stop in stops)
            {
                if (!stop.StopOrder.HasValue ||
                    stop.StopOrder.Value <= 0)
                    throw InvalidStops();

                if (!stop.BookingId.HasValue)
                {
                    if (stop.StopType != "DriverStop")
                        throw InvalidStops();

                    if (!inactiveDriverStops.Contains(stop.StopoverId))
                        remaining.Add(stop);

                    continue;
                }

                if (!bookings.TryGetValue(
                        stop.BookingId.Value, out var booking))
                    throw InvalidStops();

                if (stop.StopType != "Pickup" &&
                    stop.StopType != "Dropoff")
                    throw InvalidStops();

                // Board ho chuke rider ko dobara pickup nahi karna
                if (stop.StopType == "Pickup" &&
                    (booking.BookingStatus == "Confirmed" ||
                     booking.BookingStatus == "Arrived"))
                    remaining.Add(stop);

                // Future dropoff bhi route mein rehna chahiye
                if (stop.StopType == "Dropoff" &&
                    (booking.BookingStatus == "Confirmed" ||
                     booking.BookingStatus == "Arrived" ||
                     booking.BookingStatus == "PickedUp"))
                    remaining.Add(stop);
            }

            return remaining;
        }

        // Lifecycle change ke baad purani predictions remove karna
        public static async Task InvalidateEstimatesAsync(
            customDbContext db,
            int rideId)
        {
            var estimates = await db.Set<BookingPickupEstimate>()
                .Where(e => db.Set<RideBooking>().Any(b =>
                    b.BookingId == e.BookingId &&
                    b.RideShareId == rideId))
                .ToListAsync();

            db.Set<BookingPickupEstimate>().RemoveRange(estimates);
        }

        // Route badalne par driver ki purani progress clear karna
        public static async Task ClearNavigationProgressAsync(
            customDbContext db, int rideId)
        {
            var driver = await db.Set<RideLiveStatus>()
                .SingleOrDefaultAsync(s => s.RideShareId == rideId &&
                    s.BookingId == null && s.ParticipantRole == "Driver");
            if (driver != null)
                driver.RouteProgressKm = null;
        }

        // Consent withdrawal ya terminal ride par private route delete karna
        public static async Task RemoveNavigationAsync(
            customDbContext db, int rideId)
        {
            var state = await db.Set<RideNavigationState>()
                .SingleOrDefaultAsync(s => s.RideShareId == rideId);
            if (state != null)
                db.Set<RideNavigationState>().Remove(state);
            await ClearNavigationProgressAsync(db, rideId);
        }

        public static async Task ReorderAsync(customDbContext db, int rideId)
        {
            var stops = await db.Set<Stopover>()
                .Where(s =>
                    s.RideShareId == rideId
                )
                .OrderBy(s => s.RouteKm)
                .ThenBy(s => s.StopoverId)
                .ToListAsync();

            // Original route KM ke mutabiq sequence
            for (int i = 0; i < stops.Count; i++)
            {
                stops[i].StopOrder = i + 1;
            }
        }

        private static RideOperationException InvalidStops()
        {
            return new RideOperationException(
                409, "Journey stop information is invalid.");
        }
    }
}
