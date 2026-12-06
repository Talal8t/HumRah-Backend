# Route and detour policy

Authenticated GET /api/routing/limits reports the effective server policy. Existing POST /api/routing/routes, POST /api/driver/rides and PUT /api/driver/rides/{id} accept an optional baselineRouteIndex that defaults to zero. Obtain the original alternatives by previewing without stopovers. Hold the chosen original index fixed while adding stops. Send the same index in preview and save. selectedRouteIndex and selectedRouteCoordinates continue to refer to the final planned route, with server geometry equivalence enforced.

Sample preview:
```json
{"pickup":{"latitude":33.5973,"longitude":73.0551},"destination":{"latitude":33.6087,"longitude":73.0699},"stopovers":[{"latitude":33.603,"longitude":73.0625}],"baselineRouteIndex":0}
```

Sample limits:
```json
{"defaultDriverDetourKm":3,"maximumDriverDetourKm":10,"riderLocationFlexibilityMeters":500,"maximumRiderLocationFlexibilityMeters":2000,"stopoverCorridorKm":3,"maximumStopoverCorridorKm":5,"maximumPlannedExtraPercent":25,"maximumPlannedExtraKm":20}
```

The stopover corridor checks all points against one untouched OSRM alternative. The extra-distance budget uses the entire planned route against that alternative, capped at the lower of 25 percent or 20 km by default. Preview and writes share the same validator. Ride publication and editing still obtain OSRM results before opening the write transaction. The existing group template checks and selected planned geometry checks remain.

Driver detour defaults to 3 km when omitted. Explicit zero is preserved. New writes enforce a configurable maximum, initially 10 km. New matches against earlier rides honor both saved tolerance and the configured cap. Rider flexibility is configured globally. The existing MaximumEndpointDistanceMeters remains an independent upper bound on both endpoints. The trip plan has no field for persisting individual pickup or drop-off flexibility. No schema change or changes to confirmed bookings were made. Existing request and acceptance matching paths inherit these limits. Incompatible passenger options continue to produce the existing general compatibility conflict.

## Files

- fyp_Humrah/Controllers/RoutingController.cs
- fyp_Humrah/DTOs/DriverRide/PublishRideRequestDto.cs
- fyp_Humrah/DTOs/Matching/MatchingOptions.cs
- fyp_Humrah/DTOs/Routing/RouteRequestDto.cs
- fyp_Humrah/Program.cs
- fyp_Humrah/Services/Matching/RouteMatching/RouteMatchingService.cs
- fyp_Humrah/Services/RideManagement/DriverRide/DriverRideService.cs
- fyp_Humrah/Services/Routing/PlannedStopRouteService.cs
- tests/HumRah.Tests/Completion/PlannedStopRouteTests.cs
- tests/HumRah.Tests/Mapping/Batch03MappingTests.cs
- tests/Api/RoutePolicyAcceptance.ps1

## Tests

Backend build passed. Focused xUnit run passed 21/21, including route-plan limits, both rider endpoints, mapping errors and delayed-route replay. HTTP validation uses the restricted Testing catalog and a loopback test route response service. The real OSRM port conflict prevented use of its normal container in this run.

The corrected guarded HTTP run passed 9/9: limits, nearby and distant preview, driver cap, far-stop publish, planned geometry mismatch, valid publishing, far-stop update and valid update. The first runner incorrectly supplied an explicit 2 km while asserting the omitted-field default; that fixture was corrected and rerun. The full SQL suite and live OSRM were not exercised in this change.
