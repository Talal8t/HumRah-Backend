# Batch 06 — Live journey verification

Executed 2026-11-28 on main using the guarded Testing API at http://127.0.0.1:5285 and fyp_Humrah_Test. The combined Batch 06–07 runner completed with 99 PASS, 0 FAIL, 0 ERROR in its executed matrix, including HTTP-created fixture and mode/carpooling prerequisite assertions. Release xUnit ran 23 cases with 23 PASS, including two new visual guidance cases and existing OSRM, geometry and fare regressions.

| Feature | Verified live evidence | Remaining coverage |
| --- | --- | --- |
| Lifecycle | Scheduled start inside the allowed window, outsider 404, repeated start retained one RideStarted event, invalid pickup/drop-off and premature completion returned 409, pending request expiry persisted, arrival/pickup/drop-off and completion succeeded. The synchronized mode/start test and completed-passenger switching passed using the existing controller. | Instant start inside its permitted window, timed no-show, ordered multi-passenger and driver-stop progression, extra lifecycle race permutations. |
| GPS | Driver denied sharing before start, opted in after start, rider opted in; latitude, longitude, accuracy, heading, speed, future and stale inputs rejected. Duplicate capture did not overwrite the current sample. Rider location stayed linked to the booking. Opt-out and completion cleared coordinates, and an unrelated account could not read tracking. | Multi-passenger privacy grid, distinct out-of-order/concurrent samples and spontaneous expiry. |
| Pickup ETA | Coarse driver GPS returned 409. A newer accurate fix permitted refresh, the resulting near-pickup driver leg persisted below 0.2 km, rider read succeeded and unrelated access returned 404. | Independently matched multi-stop OSRM legs, invalidation race and isolated ETA-specific failure injection. |
| Navigation and rerouting | Live process/read routes executed with a fresh driver signal and denied unrelated reads. The xUnit geometry verifies remaining distance/duration, approaching and passing a left-turn maneuver, near-stop state, missing steps and disconnected geometry. | A confirmed off-route reroute, cooldown, optimistic concurrency, geometry and fare stability across reroutes, stale/consent cleanup matrix. |
| Fare settlement | Real single-passenger completion persisted a nonnegative final fare capped by both the locked and accepted amounts. Independent fare xUnit tests exercised overlap, multiseat allocation, eligible detour, rounding and conservation. | Independent arithmetic comparison against persisted amounts for multiple completed passengers, no-show settlement and injected late-write rollback. |

Commands used:

- `tests/Api/Batch05-ModeAndBooking.ps1 -IsolationVerified -JourneyChecks`
- `dotnet test tests/HumRah.Tests/HumRah.Tests.csproj -c Release --no-restore --filter 'FullyQualifiedName~Batch06VisualGuidanceTests|FullyQualifiedName~Batch03MappingTests|FullyQualifiedName~Batch04CarpoolingTests'`

The first live baseline tried to enable driver sharing before starting. The API correctly returned 409. Downstream GPS checks ran without consent. The corrected fixture enables sharing after start. Another run used the general GPS accuracy maximum for ETA; that correctly returned 409 as well. The final run tests both rejection and success using the existing configuration and a separate accurate fix. A test compilation issue involving a nullable guidance field was also corrected. No product behavior changes were needed for these results.

All samples and participants were synthetic. Test SQL accessed the isolated catalog for read-back. No lifecycle or eligibility was forced through SQL. ETA estimates are local car-routing estimates with no live-traffic validation.

[Final scenario CSV](Batch06-07-20261128-032841.csv) · [Tracking setup baseline](ModeAndBooking-20261128-032416.csv) · [ETA accuracy baseline](ModeAndBooking-20261128-032612.csv) · [Batch 07](Batch07-Realtime-Verification.md)
