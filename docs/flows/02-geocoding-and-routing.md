# Route preview

**Flutter** — Driver route/stopover screens currently call RoutingService.getRoutes with ordered LatLng stops. A later adapter can map geometry to RoadRoute points, meters to km and seconds to minutes. Geocoding remains in LocationService. Existing screens are unchanged.

**Backend** — JWT controller validates and forwards coordinates to the routing service. OSRM errors are mapped to stable API errors. No route may be returned, and a successful preview can have only one candidate.

**Database** — No SQL or transaction. Publication must separately revalidate the selected route.

```mermaid
sequenceDiagram
    Flutter->>Controller: Preview with JWT
    Controller->>Service: Validated coordinates
    Service->>OSRM: GET ordered longitude,latitude pairs
    alt route available
        OSRM-->>Service: Geometry and legs
        Controller-->>Flutter: 200 route preview
    else no route or provider failure
        Controller-->>Flutter: 422, 503 or 504
    end
```

[API contract](../03-api-contracts.md) · [Test evidence](../testing/FEATURE-TEST-RESULTS.md)
