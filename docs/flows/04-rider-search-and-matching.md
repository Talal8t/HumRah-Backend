# Rider ride discovery

**Flutter.** The Rider search flow still uses the mock service. The HTTP adapter can submit pickup/dropoff coordinates, the desired UTC window, seat count and luggage bags. A successful empty result displays the empty state. Discovery does not create a trip plan or request.

**Backend.** RiderDiscoveryController reads the caller from the JWT subject. RideMatchingService filters published public rides and uses RouteMatchingService to project both locations onto the stored driving geometry. It requires both projected offsets to be within 1 km and the pickup to precede the drop-off. Results rank by combined offset, departure, then ride ID, capped at 50.

**SQL.** EF reads RideShare and RideSeat. It excludes the caller's own rides, past departures, and rides below requested seat/luggage counts. It counts distinct free seat numbers and suppresses any number already assigned on the same ride. The search writes no data and cannot reserve seats.

```mermaid
sequenceDiagram
    Flutter->>Controller: POST search with JWT and constraints
    Controller->>Service: Caller ID and search DTO
    Service->>SQL: Read public rides and free seat snapshot
    SQL-->>Service: Candidate geometries
    Service->>Service: Project pickup and drop-off and rank
    Service-->>Flutter: 200 candidates or empty list
```

This milestone verifies corridor proximity and ordering. Actual road access, detour feasibility, pickup-time estimates and preference matching are pending. Recheck eligibility before accepting a request. No provider call occurs during search.
