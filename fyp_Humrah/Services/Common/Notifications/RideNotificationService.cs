using fyp_Humrah.Data;
using fyp_Humrah.Models;
using fyp_Humrah.DTOs.Notifications;
using Microsoft.EntityFrameworkCore;
using RequestEntity = fyp_Humrah.Models.RideRequest;

namespace fyp_Humrah.Services.Common.Notifications
{
    public class RideNotificationService
    {
        private readonly customDbContext _db;
        private readonly INotificationService _notifications;
        public RideNotificationService(customDbContext db,
            INotificationService notifications)
        {
            _db = db;
            _notifications = notifications;
        }

        // Request sender aur receiver server-side identify karna.
        public async Task RequestAsync(RequestEntity request, RideShare ride,
            string action)
        {
            int driver = Convert.ToInt32(ride.DriverUserId);
            int rider = Convert.ToInt32(request.RiderUserId);
            int sender = Convert.ToInt32(request.InitiatedByUserId);
            if (driver <= 0 || rider <= 0 || driver == rider ||
                (sender != driver && sender != rider))
                throw new InvalidOperationException("Invalid request participants.");
            int receiver = sender == driver ? rider : driver;
            int target;
            string type, title, message;
            switch (action)
            {
                case "created":
                    target = receiver;
                    type = sender == driver ? "RideInvitationReceived" : "RideRequestReceived";
                    title = sender == driver ? "New ride invitation" : "New ride request";
                    message = "Open your requests to see the details.";
                    break;
                case "rejected":
                    target = sender;
                    type = "RideRequestRejected";
                    title = "Ride request declined";
                    message = "Your request or invitation was declined.";
                    break;
                case "cancelled":
                    target = receiver;
                    type = "RideRequestCancelled";
                    title = "Ride request cancelled";
                    message = "The pending request has been cancelled.";
                    break;
                case "expired":
                    // Ride start par pending request expire hui; rider ko batana.
                    target = rider;
                    type = "RideRequestExpired";
                    title = "Ride request expired";
                    message = "The ride is no longer accepting this pending request.";
                    break;
                case "ride-cancelled":
                    // Driver ki cancelled ride ki pending request close ho gayi.
                    target = rider;
                    type = "RideRequestCancelled";
                    title = "Ride request cancelled";
                    message = "The ride was cancelled before the request was accepted.";
                    break;
                default: throw new ArgumentException("Invalid request action.");
            }
            await AddAsync(target, ride.RideShareId, null, null,
                $"request:{request.RequestId}:{action}", type, title, message);
        }

        public Task RideExpiredAsync(RideShare ride) => AddAsync(
            ride.DriverUserId!.Value, ride.RideShareId, null, null,
            $"ride:{ride.RideShareId}:expired", "RideExpired", "Ride expired",
            "The unbooked ride passed its departure time. Publish a new ride to travel.");

        // Booking confirm par driver aur rider dono ko durable item.
        public async Task BookingConfirmedAsync(RideShare ride, RideBooking booking)
        {
            foreach (int userId in new[] { Convert.ToInt32(ride.DriverUserId),
                Convert.ToInt32(booking.RiderUserId) }.Distinct())
            {
                await AddAsync(userId, ride.RideShareId, booking.BookingId,
                    null, $"booking:{booking.BookingId}:confirmed",
                    "BookingConfirmed", "Booking confirmed",
                    "Your booking has been confirmed. Check the ride details.");
            }
        }

        // Purane cancellation endpoints RideEvent create nahi karte.
        // Booking ID aur ride ID se stable dedup key banana.
        public async Task BookingCancelledAsync(RideShare ride, RideBooking booking)
        {
            foreach (int userId in new[] { Convert.ToInt32(ride.DriverUserId),
                Convert.ToInt32(booking.RiderUserId) }.Where(id => id > 0).Distinct())
            {
                await AddAsync(userId, ride.RideShareId, booking.BookingId,
                    null, $"booking:{booking.BookingId}:cancelled",
                    "BookingCancelled", "Booking cancelled",
                    "Check the current booking status for details.");
            }
        }

        public Task RideCancelledAsync(RideShare ride)
        {
            return AddAsync(Convert.ToInt32(ride.DriverUserId), ride.RideShareId,
                null, null, $"ride:{ride.RideShareId}:cancelled",
                "RideCancelled", "Ride cancelled",
                "Check your ride history or current ride details.");
        }

        // RideEvent: lifecycle ka persisted audit record. EventId se
        // duplicate action notification ko dobara insert nahi karna.
        public async Task LifecycleAsync(RideShare ride, List<RideEvent> events)
        {
            foreach (var e in events)
            {
                if (e.EventId <= 0)
                    throw new InvalidOperationException("Save event ID first.");
                var recipients = new List<int>();
                string type = e.EventType ?? "";
                string title;
                string message;
                if (e.BookingId.HasValue)
                {
                    var b = await _db.Set<RideBooking>().SingleAsync(x =>
                        x.BookingId == e.BookingId && x.RideShareId == ride.RideShareId);
                    recipients.Add(Convert.ToInt32(b.RiderUserId));
                    // Driver ko bhi passenger cancel/no-show ka record.
                    if (type == "BookingCancelled" || type == "PassengerNoShow")
                        recipients.Add(Convert.ToInt32(ride.DriverUserId));
                    switch (type)
                    {
                        case "DriverArrived": title = "Driver arrived"; break;
                        case "PassengerPickedUp": title = "Passenger picked up"; break;
                        case "PassengerDroppedOff": title = "Passenger dropped off"; break;
                        case "BookingCancelled": title = "Booking cancelled"; break;
                        case "PassengerNoShow": title = "Passenger marked no-show"; break;
                        default: continue;
                    }
                    message = "Check the current booking status for details.";
                }
                else
                {
                    // Whole-ride event sirf relevant journey participants.
                    var bookings = await _db.Set<RideBooking>().AsNoTracking()
                        .Where(b => b.RideShareId == ride.RideShareId)
                        .ToListAsync();
                    switch (type)
                    {
                        case "RideStarted":
                            title = "Ride started";
                            recipients.AddRange(bookings.Where(b =>
                                b.BookingStatus == "Confirmed" ||
                                b.BookingStatus == "Arrived" ||
                                b.BookingStatus == "PickedUp")
                                .Select(b => Convert.ToInt32(b.RiderUserId)));
                            break;
                        case "RideCompleted":
                            title = "Ride completed";
                            recipients.Add(Convert.ToInt32(ride.DriverUserId));
                            recipients.AddRange(bookings.Where(b =>
                                b.BookingStatus == "Completed")
                                .Select(b => Convert.ToInt32(b.RiderUserId)));
                            break;
                        case "RideCancelled":
                            // Individual BookingCancelled events notify affected
                            // riders, including those cancelled in this transaction.
                            title = "Ride cancelled";
                            recipients.Add(Convert.ToInt32(ride.DriverUserId));
                            break;
                        default: continue;
                    }
                    message = "Check your ride history or current ride details.";
                }
                foreach (int id in recipients.Where(id => id > 0).Distinct())
                    await AddAsync(id, ride.RideShareId, e.BookingId, e.EventId,
                        $"ride-event:{e.EventId}", type, title, message);
            }
        }

        public async Task FareFinalizedAsync(RideShare ride)
        {
            var bookings = await _db.Set<RideBooking>().AsNoTracking()
                .Where(b => b.RideShareId == ride.RideShareId &&
                    b.BookingStatus == "Completed").ToListAsync();
            foreach (var b in bookings)
            {
                // Fare settlement successful hone ke baad, commit se pehle.
                await AddAsync(Convert.ToInt32(b.RiderUserId), ride.RideShareId,
                    b.BookingId, null, $"fare:{b.BookingId}:final",
                    "FareFinalized", "Final contribution available",
                    "Open your completed booking to view the final contribution.");
            }
        }

        // ETA alerts: har GPS reading par notification nahi.
        // Har booking mein one approaching aur one significant delay alert.
        public async Task PickupEstimateAsync(RideBooking booking,
            short minutes, DateTime arrivalAt)
        {
            if (booking.BookingStatus != "Confirmed") return;
            int userId = Convert.ToInt32(booking.RiderUserId);
            int rideId = Convert.ToInt32(booking.RideShareId);
            if (minutes <= 5)
                await AddAsync(userId, rideId, booking.BookingId, null,
                    $"eta:{booking.BookingId}:near", "DriverApproaching",
                    "Driver approaching", "Check your live pickup estimate.");
            if (booking.ScheduledPickupAt.HasValue &&
                arrivalAt >= booking.ScheduledPickupAt.Value.AddMinutes(5))
                await AddAsync(userId, rideId, booking.BookingId, null,
                    $"eta:{booking.BookingId}:delay", "PickupDelayed",
                    "Pickup may be delayed", "Check your updated pickup estimate.");
        }

        private Task AddAsync(int userId, int rideId, int? bookingId,
            int? eventId, string key, string type, string title, string message)
        {
            return _notifications.EnqueueAsync(new CreateNotificationDto
            {
                UserId = userId, RideShareId = rideId, BookingId = bookingId,
                RideEventId = eventId, DedupKey = key, NotificationType = type,
                Title = title, Message = message
            });
        }
    }
}
