# Reject, withdraw and cancel a booking

## Frontend
Driver inbox can reject a pending request. The requesting rider can withdraw it. A driver or booked rider may cancel a confirmed booking before departure. Flutter integration is pending. Refresh request and seat state after success or a conflict.

## API and service
RideRequestsController delegates reject and withdraw to RideRequestService.CloseAsync. BookingCancellationController exposes POST /api/rides/{rideId}/bookings/{bookingId}/cancel and delegates to BookingService.CancelAsync. Both derive the actor from JWT sub. Nonparticipants receive 404. A duplicate completed transition returns 200. Invalid state returns 409. V1 booking cancellation requires ride Published, a future departure, booking Confirmed and no recorded pickup.

## Database
Each operation locks the parent ride using an EF Core-generated update inside an EF transaction. Pending transitions update RideRequest and add one event. Cancellation clears only BookingId on the whole-ride inventory rows, deletes the cancelled booking's stops, reorders remaining stops, marks the booking/request/fare Cancelled, sets current fare to zero, retains the approved/locked amount as history, and records BookingCancelled. All operations roll back together on failure. Released seats can be booked by another rider. The saved route geometry and remaining stop arrival commitments are preserved until a later successful acceptance recomputes the route; cancellation does not call OSRM or restore detour allowance.

```mermaid
sequenceDiagram
    Flutter->>API: Reject, withdraw, or cancel with JWT
    API->>Service: JWT actor and resource IDs
    Service->>SQL: Begin EF transaction and claim ride
    alt valid transition
        Service->>SQL: Persist decision, release inventory if booked, record event
        Service->>SQL: Commit
        API-->>Flutter: 200
    else invalid or inaccessible
        Service->>SQL: Roll back
        API-->>Flutter: 404 or 409
    end
```
