# Ride lifecycle

## Flutter and HTTP

The owning driver confirms each action. Flutter has not been wired to these endpoints. Send the driver Bearer JWT. Requests have no JSON body. All paths start with `/api/driver/rides/{rideId}`.

| POST suffix | Effect |
| --- | --- |
| `/start` | Start a published ride at or after its scheduled departure |
| `/bookings/{bookingId}/arrive` | Mark an individual confirmed pickup as arrived |
| `/bookings/{bookingId}/board` | Confirm the rider is onboard and record actual pickup |
| `/bookings/{bookingId}/dropoff` | Complete that booking and record actual drop-off |
| `/complete` | Complete the driver ride after all bookings are terminal |

Success is 200 with rideId, optional bookingId, current rideStatus and bookingStatus, eventType and original occurredAt (UTC). Repeating an applied action returns the original event timestamp and the current statuses. A 401 means missing/invalid JWT subject, 404 means an inaccessible ride/booking, 400 means invalid IDs, and 409 includes a code for an invalid transition, invalid itinerary or unfinished bookings.

## Service and database

RideLifecycleController delegates to RideLifecycleService. The service takes the same EF Core parent-ride write lock used by acceptance and cancellation and applies RideLifecyclePolicy. State and event commit together. No schema changes. RideShare has no actual start/completion columns and RideBooking has no arrival column. RideEvent.OccurredAt records those times. Actual boarding and drop-off also populate RideBooking.PickupTime and DropoffTime. Production catalog returned no distinct ride/booking status rows during audit. Published, Confirmed, Cancelled, and Completed retain existing semantics. InProgress, PickupArrived, and Onboard are lifecycle states. Start requires a stored route and, for each noncancelled booking, assigned seats and a pickup/drop-off pair in order. Drop-off preserves seat assignment and locked fare. Rider rating unlocks after drop-off; driver rating unlocks after overall completion. Pending requests do not prevent completion.

```mermaid
sequenceDiagram
    participant F as Flutter
    participant C as RideLifecycleController
    participant S as RideLifecycleService
    participant E as EF Core
    participant D as SQL Server
    F->>C: POST action with driver JWT
    C->>S: Ride, booking, action, JWT subject
    S->>E: Begin transaction, ownership-filtered parent update
    E->>D: Acquire ride write lock
    S->>E: Read target and prior event
    E->>D: Query booking, ride and event
    alt Valid new transition
        S->>E: Save state and event, commit
        E->>D: Commit both changes
        C-->>F: 200 current state and occurrence time
    else Already applied
        S->>E: Dispose transaction and roll back claim
        C-->>F: 200 with original event time
    else Invalid or inaccessible
        S->>E: Roll back
        C-->>F: 404 or 409
    end
```

```mermaid
stateDiagram-v2
    Published --> InProgress: Start
    InProgress --> Completed: All bookings terminal
```

```mermaid
stateDiagram-v2
    Confirmed --> PickupArrived: Arrive
    PickupArrived --> Onboard: Board
    Onboard --> Completed: Drop off
    Confirmed --> Cancelled: Cancel before departure and start
```

## Manual scenarios

Use dedicated test identities. Publish with a future departure, submit and approve a quote as the rider, accept as the driver, then wait until departure. Verify the rider token cannot start or mutate lifecycle, start with driver JWT, and retry to verify the original timestamp. Try board before arrival (409). Arrive, board, drop off, and check the rider rating opens while driver rating remains closed. Complete and verify driver rating opens. Attempt cancellation after start (409).

For two riders, accept both before departure. Drop off rider A. A is Completed, B remains Confirmed and the ride remains InProgress. Completing the driver ride returns 409 until B arrives, boards and is dropped off. Both seat rows remain associated for whole-ride history. Retry each action and check one audit event per action and target.

[Actual results](../testing/FEATURE-TEST-RESULTS.md)
