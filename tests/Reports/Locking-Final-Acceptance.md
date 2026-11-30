# HumRah locking final acceptance

## Verdict

Acceptance remains open. The isolated full suite ran 111 tests and reported 109 PASS and 2 FAIL. The runner used the existing restricted test login, verified the isolated catalog and checked that access to the main catalog was denied. No main database records or schema were changed.

| Verification | Result |
| --- | --- |
| Messaging provider fixtures (three tests) | PASS in full suite |
| Stored password hash fixture | PASS in full suite |
| Vehicle document constraint fixture | PASS in full suite |
| Luggage boundary | FAIL because the persisted pair did not satisfy current eligibility. No assertion changed. |
| Authenticated account lock contention | FAIL in full suite. Expected HTTP 409, received HTTP 503. The same test passed alone in the preceding stage. This run did not retain the response body or the SQL blocker chain. |
| Flutter temporary database failure | PASS in two targeted tests. Direct session validation and refresh 503 preserve both saved tokens. Refresh 401 still clears credentials. |

## Earlier controlled measurements

The isolated table-lock reproduction previously returned HTTP 503 DATABASE_UNAVAILABLE at 15,314 ms and HTTP 200 at 298 ms after rollback. The isolated AUTO_CLOSE connection/open plus read probe reported ON median 118.71 ms and p95 261.58 ms, and OFF median 14.66 ms and p95 25.94 ms. These measurements are not a workload comparison or a deadlock-rate estimate.

## Changes and scope

Flutter lib/services/session_service.dart now handles a refresh HTTP 503 as temporarily unavailable. Added test/session_database_unavailable_test.dart. No backend application source changed in this verification round.

Delayed OSRM races, final-seat consistency and fare under concurrent HTTP load, controlled notification claim/delivery/ACK/expiry/retry, vehicle deactivation races with publish/start, repeated authenticated main reads and transaction-duration, lock-contention, deadlock and timeout-rate measurements remain unverified. The observed intermittent 503 in the full run prevents a stability sign-off.

## Diagnostic follow-up · 30 November 2026

A guarded full rerun with an instrumented HTTP assertion and an independent SQL DMV sampler produced 88 PASS and 23 FAIL. All 23 failures reported a SqlClient connection timeout during the post-login phase. This includes the contention test, which could not open its SQL connection and did not reach the HTTP request. The sampler returned unavailable samples and supplied no blocker, wait type or transaction chain. A targeted retry then failed Testing API readiness. This confirms a separate connection-opening failure, but does not attribute the prior HTTP 503 to a specific SQL command or blocker.

A successful read-only check on the isolated luggage fixture found that the ride is Scheduled but its departure has passed. The plan is Matched, expired, and its departure window has closed. These are concrete invalid fixture inputs. Replacement via the guarded API remains pending, and assertions were preserved.

The follow-up Flutter regression passed 4 tests. A read-only 503 preserves credentials. A refresh 409 with the coordinator's pre-rotation rejection message, or the explicit disabled-auth 503, preserves the tokens. A generic database 503, connection loss during refresh, and a rejected refresh discard the potentially consumed refresh credential and require sign-in. In the generic 503 case the response does not prove whether commit ran. No backend production code was changed in this follow-up. The contention test now records non-success response body and elapsed time when it reaches HTTP.
