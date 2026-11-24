# Feature test results

## G1 route preview — 22 November 2026

- PASS — dotnet test fyp_Humrah.slnx --nologo -p:NuGetAudit=false -p:RestoreIgnoreFailedSources=true. 13 passed, zero failed or skipped. Ten adapter cases use deterministic HttpMessageHandler responses. Three in-process HTTP cases exercise routing, actual JWT middleware, subject validation and success serialization with a fixture service.
- Build passed with the existing scaffolded connection-string and nullable driver verification warnings on the initial compile.
- NOT EXECUTED — manual live OSRM and Flutter calls, deployed API and two-account workflow. The configured live SQL catalog query timed out. G1 has no database writes.
- Limits: provider legs are checked against requested stop count, and OSRM is responsible for road-level stop order and snapping. Geometry hashing catches exact duplicates after consecutive-point normalization. Near-duplicate corridor and internal-loop detection and operator waypoint comparison are pending. Alternatives more than 50% longer or slower than the fastest valid route are omitted.

## Driver publish and booking policy

- PASS — dotnet test fyp_Humrah.slnx --no-restore --nologo. 23 passed, 0 failed, 0 skipped. Tests cover publish validation and write-graph construction, whole-ride seat selection, decimal reconciliation and accepted fare caps. Existing routing tests also passed.
- PASS — read-only configured SQL catalog diagnostic using application settings and integrated authentication. Connected to fyp_Humrah with VIEW DEFINITION. DNS probe did not resolve within its bound, but the configured SQL driver connection succeeded. Actual indexes and foreign keys were inspected. No ride/booking status rows or check constraints were returned by the scoped queries.
- NOT RUN — authenticated live publish write, Flutter handoff and two-account scenario. The test suite does not execute SQL writes or verify transaction behavior.
- BLOCKED — last-seat race verification until the acceptance transaction and isolated test fixtures exist.

## Rider discovery

- PASS — dotnet test fyp_Humrah.slnx --no-restore --nologo. 31 passed, zero failed or skipped. Eight new route matching cases cover ordered projection, reverse travel, corridor cutoff, identical points and corrupt or degenerate geometry.
- NOT RUN — live rider discovery with seeded published rides, road accessibility checks and Flutter walkthrough.

## Join requests

- PASS — dotnet test fyp_Humrah.slnx --no-restore --nologo. 37 passed, zero failed or skipped. New tests cover JWT actor handling and controller response mapping with a fixture service.
- PASS — check-sql-catalog.ps1 -CheckRideLock executed the parameterized lock query against configured SQL Server and rolled back without writing data.
- NOT RUN — authenticated two-account request submission, SQL writes, duplicate-request race, and Flutter.
- BLOCKED — last-seat acceptance verification until the acceptance operation exists.

## EF Core ride-request transactions

- PASS — 40 tests with HUMRAH_SQL_SMOKE=1. The opt-in test executed the EF Core parent update in an explicit transaction against configured fyp_Humrah. Its predicate matched zero rows and the transaction was rolled back. Two new fixture cases tested rider polling and missing ownership.
- NOT RUN — concurrent writes on a populated ride or a live rider/driver Flutter walkthrough.

## Booking itinerary feasibility

- PASS — HUMRAH_SQL_SMOKE=1 with dotnet test fyp_Humrah.slnx --no-restore --nologo. 48 passed, 0 failed, 0 skipped. Eight new fake-provider cases cover insertion order, detour limits, existing arrival deadlines and provider failures. Driver publish graph tests also verify stored detour tolerance.
- NOT RUN — live OSRM for booking itineraries or live publish writes.
- BLOCKED — last-seat race remains behind acceptance and isolated fixture setup.

## Request itinerary preview

- PASS — full suite with HUMRAH_SQL_SMOKE=1. 50 passed, 0 failed, 0 skipped. New projection tests cover slot selection and inconsistent saved stop order. The live smoke now also exercises the EF preview lookup for a missing request, with no provider call and no database writes.
- NOT RUN — successful preview on a populated live ride, real OSRM, or Flutter walkthrough.

## Rider fare quote and approval

- PASS — full suite with HUMRAH_SQL_SMOKE=1. 53 passed, zero failed or skipped. Three new pricing tests verify the PKR 250 example, overlapping multi-seat parties, and rejection of a zero-distance shared itinerary. The existing live SQL smoke still exercises only the no-row transaction and missing-request read path.
- NOT RUN — live OSRM quote, authenticated approval write, concurrent approval, and Flutter integration.

## Driver booking acceptance

- PASS — full suite with HUMRAH_SQL_SMOKE=1. 55 passed, 0 failed, 0 skipped. Added persisted route binding and EF change-tracker relationship tests. Existing live SQL smoke exercises only the no-row EF transaction and read lookup.
- NOT RUN — live booking inserts or Flutter two-account acceptance.
- BLOCKED — populated SQL last-seat race needs isolated, authorized fixtures. No schema changes applied.

## SQL Server acceptance and cancellation verification

- FAIL on first dedicated run — SQL Server returned int for SUM over luggage smallint; EF attempted to read smallint. Fixed by reading nullable short luggage values and summing in the service.
- PASS — 61 tests, 0 failed, 0 skipped with HUMRAH_SQL_BOOKING=1 and HUMRAH_SQL_SMOKE=1. Six dedicated SQL cases passed: acceptance graph and repeat, concurrent last seat, acceptance rollback, cancellation/authorization/retry/seat reuse, cancellation rollback, and pending reject/withdraw authorization. Both competing requests reached the EF-generated parent write before one committed.
- SQL write tests use the dedicated fyp_Humrah_BookingIntegration catalog with scaffold-generated schema and synthetic OSRM responses. Fixtures are uniquely marked and removed by ID in a guarded cleanup transaction. The test catalog is retained for reruns. No application records were written or deleted.
- NOT RUN — live OSRM and manual authenticated Flutter walkthrough. The dedicated catalog does not establish equivalence for every production-side SQL trigger or index.

## Ride lifecycle

- PASS — set HUMRAH_SQL_BOOKING=1&& set HUMRAH_SQL_SMOKE=1&& dotnet test fyp_Humrah.slnx --no-restore --nologo. Passed: 63, Failed: 0, Skipped: 0. The existing 61 cases and both lifecycle SQL cases passed. Verified ownership, early start and malformed itinerary rejection, invalid boarding/drop-off, action retries, cancellation after start, two separate bookings, UTC timestamps, locked fares, activity and rating gates, and rollback after an injected audit event failure.
- PASS — read-only application catalog audit. No stored ride/booking status values or scoped check constraints were returned. SQL writes ran only in fyp_Humrah_BookingIntegration.
- NOT RUN — manual authenticated two-account HTTP or Flutter walkthrough.

## G9 HTTP GPS tracking, progress and ETA

- PASS — set HUMRAH_SQL_BOOKING=1&& set HUMRAH_SQL_SMOKE=1&& dotnet test fyp_Humrah.slnx --no-restore --nologo. Passed: 68, Failed: 0, Skipped: 0. Five added cases cover validation and jump tolerance, route projection, ordered multi-rider stops, authorized SQL updates and concurrent duplicates, stale fixes, booking visibility, ETA cache reuse and recalculation, timeout/no-route fallback, completion, cancellation privacy and rollback after an injected GPS insert failure.
- PASS — read-only app-catalog audit of RideLiveStatus and its composite FK. Only fyp_Humrah_BookingIntegration received fixture writes. No ERD changes were required.
- NOT RUN — live OSRM and manual two-account HTTP or Flutter tracking. ETA tests used a deterministic provider.

## G10 final cost settlement

- PASS — set HUMRAH_SQL_BOOKING=1&& set HUMRAH_SQL_SMOKE=1&& dotnet test fyp_Humrah.slnx --no-restore --nologo. Passed: 75, Failed: 0, Skipped: 0. Seven new cases cover the PKR 250 example, overlap, separate legs, rounding, whole-ride inventory, ownership, state validation, concurrent retries, cancellation caps, malformed/missing fare data and SQL rollback.
- PASS — authenticated two-account HTTP integration via ASP.NET TestServer and the dedicated SQL catalog. Verified publish, request, quote and approval, acceptance, lifecycle, PKR 250 rider settlement, PKR 750 driver residual and completed activity. Uses synthetic JWTs and deterministic routing.
- FAIL, fixed — initial HTTP fixture was missing its RideQuoteService registration. Corrected and reran the full suite successfully.
- NOT RUN — manual walkthrough against a separately hosted API, Flutter devices or live OSRM. The verified HTTP environment is in-process with synthetic accounts and a fixture routing provider. All write fixtures were scoped to fyp_Humrah_BookingIntegration.
