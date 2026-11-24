# Join requests

**Flutter:** Submit named pickup and drop-off coordinates, seat count and luggage. Driver request inbox displays pending entries. Pending means the driver can review the request and no seat has been reserved. Flutter adapters remain pending.

**API:** POST /api/rides/{rideId}/requests returns 201 with requestId, rideId, riderId, status, pickup, dropoff, seats and luggageBags. GET on the same path lists pending requests for the ride owner. POST /api/rides/{rideId}/requests/{requestId}/withdraw is rider-only; POST with /reject is driver-only. Repeating the same close returns 200 without duplicating the event. Duplicate active submissions return 409. GET /api/rides/{rideId}/requests/{requestId}/mine lets the rider poll their own request. Wrong ownership is hidden as 404. Invalid input returns 400, and self-request or route mismatch returns 422.

**Service and SQL:** Each mutation opens an EF Core transaction and uses ExecuteUpdateAsync on the parent RideShare row before reading or changing requests. This generated update takes the write lock and advances the ride rowversion when the transaction commits. The services use no handwritten SQL or stored procedures. Submission stores RideRequest after verification of published state, availability and corridor match. Closing a pending request writes its status and RideEvent atomically. These operations leave RideSeat, RideBooking and RideCostCalculation untouched.

```mermaid
sequenceDiagram
    Flutter->>API: Submit with rider JWT
    API->>Service: Verified actor and locations
    Service->>SQL: Begin, lock ride, check request and seats
    alt valid request
        Service->>SQL: Insert Pending, commit
        API-->>Flutter: 201 Pending
    else invalid or duplicate
        Service->>SQL: Roll back
        API-->>Flutter: 4xx
    end
```

Acceptance remains pending. It needs a feasible road itinerary that preserves existing bookings and a durable price that the rider accepted, before assigning seats and locking costs.
