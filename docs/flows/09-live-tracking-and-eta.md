# Live tracking and ETA

## HTTP contracts

Send a Bearer JWT with a positive numeric subject. Tracking responses have no-store headers. Only the owning driver can publish fixes or query whole-ride tracking. An active booking read is available to its rider and the owning driver. Confirmed, PickupArrived and Onboard allow access. Pending requests, rejection, cancellation, individual drop-off and overall completion grant no continued access. Rider responses never include another booking ID, stop coordinates, rider location or private profile information.

| Method and path | Result |
| --- | --- |
| POST /api/rides/{rideId}/location | Latest persisted driver fix. Exact retry returns 200 with the same capture time. |
| GET /api/rides/{rideId}/tracking | Driver-only fix, progress and next stop type. |
| GET /api/bookings/{bookingId}/tracking | Booking-scoped fix and progress. Another rider's stop is represented as Stop. |
| GET /api/bookings/{bookingId}/eta | Tracking, next-stop distance/time, caller booking pickup/drop-off ETA, journey time, confidence and estimate timestamp. |

Sample location body (replace capturedAt with a current UTC value)

```json
{"latitude":33.5651,"longitude":73.0479,"accuracyMeters":9.5,"capturedAt":"2026-11-22T10:00:00Z","headingDegrees":90,"speedKmh":24.5}
```

Tracking example

```json
{"rideId":42,"location":{"latitude":33.5651,"longitude":73.0479,"accuracyMeters":9.5,"headingDegrees":90,"speedKmh":24.5,"capturedAt":"2026-11-22T10:00:00Z","isStale":false},"remainingRouteMeters":3600,"progressFraction":0.4,"nextStopType":"Pickup"}
```

Location can be null while waiting for the first fix. Errors use a code field. 400 covers invalid readings, 401 an invalid JWT subject, 404 inaccessible resources, 409 an inactive ride or conflicting timestamp, and 422 an impossible jump. ETA provider failure returns HTTP 200 with Unavailable and a reason, with no estimated distances or times.

## GPS validation and persistence

Coordinates use decimal degrees. Accuracy is positive and at most 100 m by default. Heading is optional in degrees, and speed is optional in km/h. The sample must be no older than 120 seconds or more than 15 seconds in the future. Freshness expires after 45 seconds. Compare consecutive fixes by great-circle distance, allowing 180 km/h across elapsed time plus both reported accuracy radii and 35 m of slack. Exact retries of a valid latest fix have no additional write. Reject older readings and conflicting data for the same timestamp. Thresholds are configurable under Tracking.

RideTrackingService uses an EF Core transaction and the parent ride write lock shared with lifecycle. RideLiveStatus stores the latest driver fix with NULL BookingId because the live composite booking FK refers to the rider's UserId. The live table has only its primary key. All supported writers serialize through the parent ride. Ride completion closes location sharing in the same transaction.

```mermaid
flowchart LR
    Flutter --> Controller[RideTrackingController]
    Controller --> Service[RideTrackingService]
    Service --> EF[EF Core transaction]
    EF --> SQL[RideLiveStatus and RideShare]
```

## Route progress and ETA

Project the latest fresh fix onto the nearest valid segment of the stored GeoJSON LineString. Use geometry-length fraction scaled by stored road distance. Do not return a progress estimate when more than 200 m from the route by default. Repeated roads and parallel corridors can make projection ambiguous. Remaining rider stops follow saved stop order and lifecycle states. Only lifecycle actions advance rider state. A passed driver-only waypoint can be omitted from the next-stop preview. GPS never rewrites the itinerary.

EtaService asks the existing configurable OSRM adapter to route from the fix through remaining waypoints in order to the destination. It sums road-leg durations to the target and supplies estimatedAt. Estimates are nominal road time, with no traffic or stop dwell data. OSRM can pick a different corridor between waypoints. Cache per ride and remaining stop sequence (15 seconds by default), sharing in-flight work across polls. Changes in stop sequence create a new cache entry. Timeout, no route, stale fix, malformed/off-route geometry or exceeding eight intermediate waypoints produce an unavailable reason. No straight-line fallback time or traffic claim.

```mermaid
sequenceDiagram
    Flutter->>Controller: GET booking ETA with JWT
    Controller->>EtaService: Booking and subject
    EtaService->>EFCore: Authorized active ride, fix and remaining stops
    EFCore->>SQLServer: Read tracking snapshot
    alt Fresh fix and cache miss
        EtaService->>OSRM: Route through ordered remaining waypoints
        OSRM-->>EtaService: Road legs or provider error
    end
    EtaService->>EFCore: Recheck booking access
    EtaService-->>Flutter: Road estimate or unavailable reason
```

## Manual two-account test

Use dedicated identities and a disposable fixture. Publish, request, approve a quote, accept and start the ride. Use the driver JWT to post an on-route fix. Use the rider JWT to poll their booking tracking and ETA. Check that a third account, a pending requester and a cancelled booking receive 404. Retry the same fix, submit an older fix and a jump, then wait past freshness. With two riders, complete one pickup and verify the next mandatory stop still follows confirmed order. Drop off one rider and verify their tracking closes while the other rider still has access. Complete the overall ride, then verify tracking closes and a late update is rejected.

Future SignalR can publish notifications after the service transaction commits and reuse the same access checks. No hub or transport dependency was added. Flutter still uses device Geolocator and needs a backend adapter. [Actual test evidence](../testing/FEATURE-TEST-RESULTS.md)
