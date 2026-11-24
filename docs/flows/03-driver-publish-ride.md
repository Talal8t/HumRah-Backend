# Driver publication

Flutter currently keeps the route and vehicle/seat draft locally. A future API adapter sends the selected preview ID, vehicle ID, named points, future departure, offered seat numbers and journey cost after final confirmation. Show a new preview after a 409.

The JWT controller derives the owner from sub. DriverRideService checks current verification, ownership, seat inventory and departure. It calls OSRM again with the same ordered locations and requires the selected geometry ID to still exist.

One EF SaveChanges writes the public RideShare, free RideSeat rows, ordered driver Stopovers and RidePublished event. A failed save rolls back the graph. Readback is owner-scoped. The first endpoint does not implement an idempotency key; the client should avoid blindly retrying a publish after an ambiguous response.

```mermaid
sequenceDiagram
    Flutter->>API: POST selected preview and ride draft
    API->>Service: JWT owner plus validated DTO
    Service->>SQL: Verify driver and vehicle
    Service->>OSRM: Revalidate ordered route
    alt route still available
        Service->>SQL: Save ride, seats, stops and event atomically
        API-->>Flutter: 201 and Location
    else selected route changed
        API-->>Flutter: 409 preview_again
    end
```
