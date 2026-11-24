# Backend audit

Backend Git status was clean. Flutter contained staged and unstaged changes and was left untouched. The .NET 10 API uses ASP.NET Identity, JWT subject claims, constructor-injected services and scaffolded SQL Server contexts. Profile and rating code uses the caller's identity for ownership. Ratings expect Completed bookings and, for the driver, a Completed ride.

| Feature | Code evidence | DB evidence | Frontend state | Missing | Next step | Confidence |
|---|---|---|---|---|---|---|
| Account, profile, verification, vehicles, documents, activity, ratings | Existing controllers and registered services | Scaffold | Existing screens and account session | Live verification | Preserve and smoke-test | High for source |
| Routing | No backend adapter before G1 | No DB needed | RoutingService calls OSRM directly and supports demo samples | Authenticated adapter | G1 | High |
| Publish, match, booking, lifecycle | Core services are empty and lack endpoints | Scaffold and reference DDL | RidePublishService, RiderRideService and DriverRideSession use local/mock state | APIs and durable transitions | G2–G5 | High for source |
| Pricing and tracking | Core services are empty | Reference entities | Local estimates and device location | Policy, persistence and polling | G6–G7 | High for source |

The configured SQL Server connection timed out using integrated authentication and a read-only catalog query. No backend test project existed. Git did not list appsettings, uploads or SQL scripts as tracked. The tracked legacy EF context warns about a source-embedded connection string. A separate nullable warning occurs in driver verification. No secrets were printed. Figma was not reverified for this backend milestone; Flutter source established the integration points.
