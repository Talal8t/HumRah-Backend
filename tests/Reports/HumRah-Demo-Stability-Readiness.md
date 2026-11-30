# HumRah demo stability and readiness · 30 November 2026

Verdict: the isolated demonstration worked after startup recovered. Final stability acceptance remains open.

| Evidence | Result |
| --- | --- |
| Approved API-off standalone comparison | 512/512 opens with the API stopped and another 512/512 after stopping the Gradle daemon. See LocalDB-Stability-Investigation.md. |
| First guarded Testing start | Failed before listener startup. TestEnvironmentGuard caught SqlException during restricted database verification. The guard suppresses the underlying SQL number and phase, so a physical post-login timeout was not independently confirmed by this event. |
| Guarded retry and workload | Restricted login/catalog preflight passed. The API started and its log showed zero connection-timeout signatures, zero command-timeout signatures, zero database-unavailable messages and zero worker warnings over the completed workflow runs. These are logged event counts, not a direct count of every physical open. |
| Realistic demo | 120/120, Batch06-07-20261130-051347.csv. Includes signed-in mode, matching, request, acceptance, locked fare, tracking, lifecycle, messaging and inbox. |
| Booking race and fare | 53/53, ModeAndBooking-20261130-051650.csv. Includes stale row-version rejection and persisted winning booking, stops and locked fare. |
| Future luggage fixture | Created via guarded public endpoints, verified a match, and passed luggage boundary regression. |
| Full isolated suite | 111/111 passed, including authenticated resource contention, rollback, all restored fixture prerequisites and luggage. |
| Notification retry and ACK | 4/4, DemoNotification-20261130-051818.csv. Persisted notice, observed at least two claims/attempts and verified persisted authenticated ACK. Terminal unacknowledged expiry was not covered. |
| Vehicle concurrency | 6 passed, 4 failed, FinalVehicleConcurrency-20261130-051845.csv. The reused car fixture still has one Scheduled ride. The fixture does not meet the clean-vehicle setup assumed by the race test. It should be regenerated before attributing the outcomes to a code defect. |
| Delayed OSRM and repeated authenticated main reads | Not run in this rehearsal. Earlier controlled isolated HTTP 503 and rollback recovery are documented in Locking-Migration-Consolidated.md. |

The laptop started the first attempt with 441 MB available. A later sample recorded 1246 MB, 187 pages/sec and a restarted Gradle daemon. This was not a consistently reduced-memory run.

## Demo checklist

- [x] Keep LocalDB and Microsoft.Data.SqlClient 6.1.7. Main AUTO_CLOSE remains OFF.
- [x] Rehearse the complete synthetic workflow with local OSRM.
- [x] Verify signed-in smoke, booking, locked fare, lifecycle, retry and ACK.
- [ ] Before the live demo, close unused IDE/build processes, verify free RAM and start the actual API early. Check an authenticated read before presenting.
- [ ] Repeat startup and the same authenticated workflow under steady reduced load. Capture the exact SqlException phase if startup fails again.
- [ ] Use clean disposable vehicles for the remaining race. Complete notification expiry and deterministic delayed-OSRM checks.
- [ ] Trial Express only if correlated physical opens continue to fail during actual application use. This run had one startup SQL exception with unknown phase and a successful rehearsal after retry.

Added two guarded acceptance runners only. No product code, dependencies, main data or schema changed. The temporary Testing API was stopped after the run.
