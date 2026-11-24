# API contracts

Existing auth, profile, verification, vehicles, documents, activity and rating endpoints retain their contracts.

## Route preview

POST /api/routing/preview with a Bearer JWT and numeric sub. Both coordinates use decimal degrees. Optional stopovers preserve travel order and have a limit of eight. Only fastest is supported.

```json
{"origin":{"latitude":33.5651,"longitude":73.0479},"destination":{"latitude":33.6844,"longitude":73.0479},"stopovers":[],"routePreference":"fastest","includeAlternatives":true}
```

Success returns provider, generatedAtUtc, selectedRouteId, and routes with id, geometry, distanceMeters, durationSeconds and ordered legs. Provider alternatives are optional. Invalid input returns 400, unauthorized 401, no route 422, provider failure 503 and timeout 504. Domain errors return code and message. MVC binding errors use ValidationProblemDetails. Retrying has no persistence effects.

Routing__OsrmBaseUrl configures OSRM. The HTTP timeout is ten seconds. The bundled default is the public demo endpoint. At most three distinct candidates are returned, sorted by time, with alternative distance and duration capped at 150% of the fastest candidate.

## Driver publication

POST /api/driver/rides requires a numeric JWT subject, owned verified vehicle, verified driver, future departure, 1–20 distinct offered seat numbers within capacity, cost with at most two decimals, and a selected preview ID. Place fields are name and point, and optional stopovers preserve order. Returns 201 with rideId, vehicleId and status, plus a Location header. GET /api/driver/rides/{rideId} returns the same shape for the owner; unrelated rides return 404. Publish errors include 400 invalid input, 403 verification, 404 vehicle, 409 changed route, 422 unavailable route or invalid seat inventory, 503 provider and 504 timeout.

## Rider discovery

POST /api/rider/rides/search requires a Bearer JWT. Body fields are pickup and dropoff point objects, departureFrom and departureTo timestamps (a window of up to seven days), seats (1–20, default 1), and luggageBags (default 0). The window filters driver departure, not estimated pickup time. Returns 200 with rideId, origin, destination, departureAt (UTC), availableSeats, pickupOffsetMeters and dropoffOffsetMeters, or an empty array. Invalid input returns 400 invalid_search_input. Missing or invalid JWT returns 401. Read-only operation. Driver publish accepts optional luggageCapacity, default 0.

## Join requests

See [request API, statuses and authorization](flows/05-join-request.md).

Driver publish also accepts optional detourToleranceKm (0–9999.99, two decimals). Omission stores 0 km of extra detour allowance.

## Request itinerary preview

POST /api/rides/{rideId}/requests/{requestId}/itinerary-preview uses the owning driver JWT and no body. Returns 200 with rideVersion (base64), routeId, distanceMeters, durationSeconds, pickupAt, dropoffAt, pickupStopOrder, dropoffStopOrder and geometry. Returns 404 for inaccessible requests, 409 for stale or incomplete rides, 422 for infeasible insertion, and 503/504 for provider errors. No database writes.

## Rider fare quote

POST /api/rides/{rideId}/requests/{requestId}/fare-quote requires the requesting rider JWT. It returns rideVersion, routeId, amount in PKR and sharedDistanceKm. POST the same path with /approve and the displayed rideVersion, routeId and amount. On success it returns 201 with approvalId and quote. A changed route, version or amount returns 409 and requires a fresh preview. A confirmed quote is immutable in this step. Approval does not reserve seats.

## Driver booking acceptance

POST /api/rides/{rideId}/requests/{requestId}/accept requires the owning driver JWT and no body. Returns 201 with bookingId, requestId, rideId, lockedFare and seatNumbers, or 200 with the existing booking on a repeat. Returns 404 for an inaccessible request and 409 for stale state, missing approval, changed approved route or unavailable inventory. Routing errors use the itinerary-preview response categories.

## Booking cancellation

POST /api/rides/{rideId}/bookings/{bookingId}/cancel accepts the owning driver or booked rider JWT, with no body. Returns 200 with bookingId, rideId and status Cancelled, including a valid repeat. Returns 404 for an inaccessible booking and 409 for an incompatible or incomplete booking.

## Ride lifecycle

See the [driver lifecycle endpoints and states](flows/08-ride-lifecycle.md).

## GPS tracking and ETA

See the [HTTP endpoints, DTOs, and ownership rules](flows/09-live-tracking-and-eta.md).

## Final cost settlement

See the [booking and overall settlement contracts](flows/10-final-cost-settlement.md).
