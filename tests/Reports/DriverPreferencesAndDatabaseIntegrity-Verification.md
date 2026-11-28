# Driver Preferences and Database Integrity — Verification

Date: 28 November 2026 (Asia/Karachi). Branch: `main`.

## Result

**Approved SQL stages PASS. Targeted final automated runs: 172 PASS, 0 FAIL. Coverage remains partial as listed below.** Testing catalog only: `fyp_Humrah_Test`; API: `http://127.0.0.1:5285`. No original-catalog mutation, other schema proposal, commit or push was performed. Existing fixtures were retained. No application business logic was changed.

## Preservation and execution

Fresh test-only COPY_ONLY backup with CHECKSUM:
`C:\Users\UC\fyp_Humrah_Test-integrity-20261128-083213.bak`.

Backup identity/header confirmed the Testing catalog and checksums. `RESTORE VERIFYONLY ... WITH CHECKSUM` passed, including a final repeat. No restore was executed. This proves readability, not a completed restoration drill.

Private checkpoint: `tests/.local/integrity-20261128-083213/` contains pre-change `source.zip`, `uploads.zip`, upload hash manifest, source HEAD/status, executed guarded SQL copies, before/after index metadata, final verifier CSV, SQL invariant read-back and xUnit TRX evidence. Keep these private. The source checkpoint preserves the implementation before this batch's new tests; current test files remain in the working tree.

The repository mutation scripts retained their disabled approval guards and exact reviewed SHA256 hashes. Approval was enabled only in controlled execution copies, using the existing provisioning connection with an explicit Testing catalog check. Each stage used its own transaction. Duplicate preflight and corrected independent index verification preceded the affected stages.

| Order | Exact source under tests/Sql/ | SHA256 | Result |
|---|---|---|---|
| A | 11B-ProposedPreferenceCodeIndex.sql | A7B05C76BBCA738CCA3B063ECA214F265891E88D896B2137FB1C8E3FF1D66439 | PASS committed |
| B | 05-ProposedDriverPreferenceSeed.sql | C34119719F72C4E866956A6403501D3638D2EA6B37D9EE3A395A6B6389B4F9FF | PASS committed |
| C | 06-ProposedBookingUniqueness.sql | EF6053A26978CCF36DDF62EDCCC8201619416C1AA2FFAAF182760832D1991DC8 | PASS committed |
| D | 07-ProposedGroupUniqueness.sql | 1145048902A511229B5FB4FDEACDDA8AE13E283BA0983ABC466D484C47A408FC | PASS committed |

All seven proposed keys were absent before execution and present afterward. No existing index was dropped or rebuilt. Existing primary keys and unrelated indexes were retained.

## Independent metadata verification

New read-only `tests/Sql/Verify-DriverPreferenceBatchIndexes.ps1` is the authoritative verifier for this run; the previously reviewed SQL comparator was not relied upon to establish correctness.

It reads every key column before comparison, checks exact key count/signature, ordinal and ascending direction, unique nonclustered type, enabled/nonhypothetical status and the filter. An incorrect exact named index fails independently of any equivalent index with another name. Only whitespace normalization is used; explicit inspected filter renderings are allowlisted without stripping parentheses or changing literal case.

| Verified unique index | Exact ordered keys | Filter scope |
|---|---|---|
| UX_Preference_Code | PreferenceCode | nonnull code |
| UX_RideSeat_Ride_SeatNumber | RideShareId, SeatNumber | both nonnull |
| UX_RideBooking_Request | RequestId | nonnull request |
| UX_RideRequest_Active_Ride_Rider | RideShareId, RiderUserId | both nonnull; Pending or Accepted |
| UX_GroupMembers_Group_User | GroupId, UserId | both nonnull, all membership states |
| UX_GroupInvitation_Pending | GroupId, ReceiverUserId | both nonnull; Pending |
| UX_GroupRouteStop_Route_Order | GroupRouteId, StopOrder | both nonnull |

SQL Server stored the active-request filter as:
```sql
([RideShareId] IS NOT NULL AND [RiderUserId] IS NOT NULL AND ([RequestStatus] IN ('Pending', 'Accepted')))
```
This exact observed form was reviewed and added to the independent verifier. Final verification: seven Verified results in `verification-final.csv`.

Reference definitions: `DRIVER_MUSIC_ALLOWED / Music allowed / Boolean / CreatedByUserId NULL` and `DRIVER_PETS_ALLOWED / Pets allowed / Boolean / CreatedByUserId NULL`. Approved seed rerun PASS: catalog count **5 -> 5**, no additional rows.

## Final automated evidence

| Command / final artifact | PASS | FAIL | Result |
|---|---:|---:|---|
| DriverPreferenceLive.ps1 -IsolationVerified; DriverPreferenceLive-20261128-084142.csv | 15 | 0 | exit 0 |
| Batch05-ModeAndBooking.ps1 -IsolationVerified; ModeAndBooking-20261128-084516.csv | 75 | 0 | exit 0 |
| Batch08-Groups.ps1 -IsolationVerified; Batch08-Groups-20261128-084222.csv | 58 | 0 | exit 0 |
| GroupIntegrityGaps.ps1 -IsolationVerified; GroupIntegrityGaps-20261128-084457.csv | 11 | 0 | exit 0 |
| Targeted dotnet test; DriverIntegrityFinal.trx | 13 | 0 | exit 0 |
| **Total final selected runs** | **172** | **0** | |

PowerShell runners were executed with only the existing DPAPI-protected restricted Testing connection loaded in process memory. Credentials and tokens are excluded from this report. Exact xUnit command:
```powershell
dotnet test tests/HumRah.Tests/HumRah.Tests.csproj -c Release --filter 'FullyQualifiedName~ApprovedIndexTests|FullyQualifiedName~Batch04CarpoolingTests' --logger 'trx;LogFileName=DriverIntegrityFinal.trx' --results-directory tests/.local/integrity-20261128-083213 --verbosity quiet
```
Actual output: `Passed! - Failed: 0, Passed: 13, Skipped: 0, Total: 13`.

Earlier successful runs (12 xUnit and 73 booking checks) are superseded by expanded final runs, not double-counted. Infrastructure/index/seed checks are reported separately from the 172 test total.

### Driver preferences

PASS: available catalog and null unspecified defaults; music and pets true/false with SQL read-back; both selections; invalid ID, wrong type and missing Boolean rejected with 400; coherent concurrent full replacements; cross-user isolation; fresh login; clearing driver selections retains rider preferences. Profile updates create no journey preference rows. Existing strict smoking incompatibility was verified live; strict/flexible agreement branches passed unit regression. Matching algorithms were not changed.

### Booking

PASS: duplicate pending requests; concurrent resubmission after cancellation returns 201/409 and exactly one pending row; synchronized final-seat acceptance returns 200/409 with one booking and one seat; repeated acceptance returns the existing booking; locked fare and two stops persisted; unauthorized booking read rejected; pre-departure cancellation releases seat; rebooking reallocates the released seat while preserving the historical cancelled booking; two-seat acceptance persists distinct seats; confirmation notification persisted. Started-journey request expiry was covered by the existing runner.

### Groups

PASS: group create/update and creator membership; concurrent duplicate invitations leave one Pending (200/409); repeated acceptance; accept/reject race; voluntary leave; creator removal; subsequent invitations/reactivation after leave and removal reuse the original membership ID; invitation history retained; ordered stop creation and SQL/API ordering; GroupOnly visibility and booking ownership; former member retains access to confirmed commitments; group journey completion and capped settlement. The reused runner also exercised existing private-message persistence as regression only; no messaging feature/schema was implemented.

### Actual EF provider writes

Live API writes use the existing EF Core SQL Server services: synthetic verification/vehicle writes (including the indexed registration normalization path), preference insert/update/clear, ride seats, requests, accepted bookings, group invitations, membership updates and route-stop inserts all succeeded with the approved indexes present. No global SQL setting/interceptor was added and no SET-option SQL error was observed in these successful paths.

Four xUnit rollback-only constraint probes use `customDbContext`, `UseSqlServer` and the actual Microsoft.Data.SqlClient provider. They verify Testing catalog/restricted login/original denial before starting EF transactions. Duplicate Preference code, RideSeat identity, GroupMembers pair and GroupRouteStop order were rejected with SQL 2601/2627 and transactions explicitly rolled back. Nine existing carpooling/fare/geometry/strict-flexible unit cases also passed. These probes establish duplicate rejection and rollback, not every conceivable partial-write fault injection.

## SQL concurrency read-back

Saved in `readback.json`: Testing catalog, principal `humrah_test_user`, `HAS_DBACCESS('fyp_Humrah') = 0` (explicit denial, not an unknown result). Duplicate active request groups: **0**; duplicate booking request groups: **0**; duplicate ride/seat identities: **0**; duplicate group/member pairs: **0**; duplicate Pending invitation pairs: **0**; duplicate route/stop orders: **0**; orphan seat-to-booking references: **0**. Predicates match the index filters.

## Original errors and corrections

- ERROR during early test attempts: restricted SQL connections timed out. Bounded reruns with a 15-second connection timeout completed; no credentials/server settings were replaced. The interrupted runners were not counted as successful.
- ERROR in initial preference runner: a test read queried nonexistent `JourneyPreference.UserId`. Corrected the test to join RideShare via RideShareId and DriverUserId. First 14 checks had passed; final complete rerun passed all 15. No application defect was inferred from this test-query error.
- ERROR after the first successful 11B commit: a dot-sourced verifier overwrote an orchestration variable used to save bookkeeping output. Inspected live metadata and changed invocation to isolated `&` scope. Idempotent re-execution and final verification passed. The already committed index was not described as rolled back.
- ERROR after stage 06 commit: exact filter rendering was initially outside the verifier allowlist. Inspected the stored expression above, corrected only the independent read-only verifier, verified stage C, then proceeded to D. Approved mutation scripts were unchanged.

## Remaining limitations

- **NOT RUN:** live expiration and reinvitation after the hard-coded seven-day group invitation lifetime. No direct status/time updates or clock bypass were used to force it.
- **NOT RUN:** a dedicated successful resubmission of an expired ride request; starting-journey expiry itself passed, while cancellation/rebooking resubmission was verified separately.
- **NOT RUN:** a dedicated luggage boundary matrix in this batch. Existing route fixtures with luggage capacity and strict smoking/flexible compatibility regression passed; they do not establish every luggage edge case.
- **NOT RUN:** exhaustive partial-write fault injection across every affected API. Rollback-only duplicate provider probes passed.
- **DEFERRED:** full backup restoration drill, as explicitly allowed for this batch.
- **UNRESOLVED:** known mode/start lock-order deadlock risk. One synchronized mode/start regression passed, which does not establish deadlock freedom. No locking redesign or snapshot-isolation change was introduced.

## Files changed in this batch

- Created `tests/Sql/Verify-DriverPreferenceBatchIndexes.ps1`.
- Created `tests/Api/DriverPreferenceLive.ps1`.
- Created `tests/Api/GroupIntegrityGaps.ps1`.
- Created `tests/HumRah.Tests/Integrity/ApprovedIndexTests.cs`.
- Extended existing working-tree `tests/Api/Batch05-ModeAndBooking.ps1` with concurrent rebooking/seat/history assertions.
- Created this report and raw CSV/TRX/private checkpoint evidence.

Original reviewed mutation SQL files remain hash-identical with guards disabled. Existing unrelated working-tree changes remain preserved. No commit/push was made. Stop point: this authorized execution/verification batch; no later feature stage started.
