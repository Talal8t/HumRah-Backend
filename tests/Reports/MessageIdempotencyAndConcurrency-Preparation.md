# Message Idempotency and Concurrency — Preparation

28 November 2026 (Asia/Karachi). Repository `D:\fyp_Humrah`, branch `main`.

**Stop point: schema approval. No DDL/seed/backfill was executed. No API restart, feature activation, commit or push occurred.** The original catalog was not modified and existing fixtures were retained. The previous integrity matrix was not repeated.

## Exact SQL for approval

| Order | Final proposal | SHA256 |
|---|---|---|
| 1 | [09B-ProposedMessageClientId.sql](../Sql/09B-ProposedMessageClientId.sql) | `36C95E452986DBA62160310A1B873266D55D63BAD9AA662FD2BDD70BD3F493C2` |
| 2 | [11A-ProposedMessageIdempotencyIndex.sql](../Sql/11A-ProposedMessageIdempotencyIndex.sql) | `A6FAD81D7AACCE83C9DDFE744AFED7936CD3011D5A3698AE63E5BE27140E3C53` |

These linked repository files are the exact executable proposals. Both retain `DECLARE @Approved bit = 0`, enforce `fyp_Humrah_Test`, set all filtered-index session options, use separate TRY/transaction/CATCH/rollback boundaries and have independent read-only verification files. Future approval must refer to these hashes; enable only controlled execution copies.

09B adds only `dbo.RideMessage.ClientMessageId uniqueidentifier NULL`. It performs no legacy backfill and adds no default. If the column already exists it must be the exact nullable built-in type with length 16, no identity, computation or default; conflicting metadata fails.

11A requires the approved column, checks duplicates with the same nonnull predicate as the index, then creates:
```sql
CREATE UNIQUE NONCLUSTERED INDEX UX_RideMessage_Sender_ClientId
ON dbo.RideMessage(SenderUserId ASC, ClientMessageId ASC)
WHERE SenderUserId IS NOT NULL AND ClientMessageId IS NOT NULL;
```
The corrected metadata comparator counts **all** key columns before checking exact count (2), ordinals, ascending direction, uniqueness, nonclustered type, filter, enabled/nonhypothetical status. A bad exact named index fails even if another alias exists. A different same-key index stops for independent review instead of creating a redundant index. Filter handling retains parentheses and checks explicit accepted forms, with only whitespace removed. No descending-column exclusion is used. The named-index checks are shared with the startup guard.

Independent verification:
- [Verify-09B-ProposedMessageClientId.sql](../Sql/Verify-09B-ProposedMessageClientId.sql)
- [Verify-11A-ProposedMessageIdempotencyIndex.sql](../Sql/Verify-11A-ProposedMessageIdempotencyIndex.sql)

**Read-only live preflight PASS:** catalog `fyp_Humrah_Test`; restricted principal's `HAS_DBACCESS('fyp_Humrah')=0`; ClientMessageId column absent; proposed message index count 0. This establishes that schema-dependent tests cannot run yet. Proposed DDL execution/SQL runtime validation: **NOT RUN**.

## API and safe cutover

Existing authenticated routes are unchanged:
- `GET /api/messages/conversations`
- `GET /api/messages/rides/{rideId}/bookings/{bookingId}`
- `POST /api/messages/rides/{rideId}/bookings/{bookingId}`
- `PATCH /api/messages/rides/{rideId}/bookings/{bookingId}/read`

JWT `sub` remains the sender identity. POST accepts `{ "clientMessageId": "<client-generated UUID>", "messageText": "<1–500 characters>" }`. Responses retain the existing RideMessageDto fields plus nullable `clientMessageId`. Guid binding rejects malformed UUIDs with 400. The service rejects Guid.Empty; the enabled contract also rejects a missing/null UUID. Existing text validation and booking participant authorization remain intact.

`MessageIdempotency:Enabled` defaults to **false**; no configuration file was enabled. Disabled mode ignores the new EF property in mapping and accepts the previous text-only client contract. A supplied nonempty UUID while disabled returns 409 rather than silently pretending to guarantee idempotency. EF's model-cache key includes the flag and design-time bit, preventing enabled/legacy mapping reuse. The unused scaffolded DbContext was not edited or registered.

Activation is Testing-only. Program refuses enablement outside Testing and performs a read-only restricted-login/original-denial/column/exact-index verification before host startup. Missing or conflicting schema prevents startup. The running API was not restarted or enabled. After approval and schema verification, a controlled Testing launch can set `MessageIdempotency__Enabled=true`; existing Flutter clients must first generate and retain one UUID per logical send/retry. Frontend changes and a production cutover are outside this preparation batch.

## Prepared send and retry flow

1. Controller authenticates JWT sub; normal DTO validation applies.
2. Service validates text/UUID, starts the existing EF Serializable transaction and takes the existing ride lock.
3. Resolve the actual booking and participants; unknown/unrelated conversations remain 404 before any identifier lookup.
4. Look up only `(authenticated SenderUserId, ClientMessageId)`.
5. Compare ride, booking, recipient and trimmed text with ordinal equality. An identical committed retry returns its original DTO, even in a terminal conversation. No notification or SignalR hint is emitted for that return. A conflict returns generic 409 without another conversation's content or identifiers.
6. A genuinely new UUID must satisfy the unchanged send-state rules: Scheduled/InProgress ride and Confirmed/Arrived/PickedUp booking. Terminal new sends remain 409.
7. Save the message, enqueue the existing private notification in the same DbContext transaction, save and commit. Existing NotificationService's recipient/DedupKey index remains the final notification protection.
8. Only after commit send the existing two Messages refresh hints.

Different UUIDs with identical text are separate messages. Different senders may independently use the same UUID. Nullable legacy history, pagination, read receipts and unread logic are preserved.

For an actual SQL 2601/2627 naming **UX_RideMessage_Sender_ClientId**, SendOnceAsync explicitly rolls back and detaches only entities newly tracked by the failed attempt. Its transaction is disposed before the recovery read starts. A fresh transaction reacquires the ride lock, rereads the booking/authorization, and compares the committed record before returning it. LockRideAsync now uses AsNoTracking so recovery cannot reuse a stale tracked ride. Other constraint errors are not converted to successful retries. Existing controller conflict mapping still handles lock/deadlock conflicts; a 409 alone does not prove which concurrency event occurred.

NotificationService and RealtimeService were inspected and reused unchanged: EnqueueAsync requires the parent transaction and does not commit/broadcast; realtime hints remain post-commit. There is no new infrastructure or duplicated service.

## Build and tests

| Check | Result | Actual evidence |
|---|---|---|
| Targeted backend build | **PASS** | 0 errors, 2 existing warnings |
| Schema-independent messaging tests | **PASS** | 16 passed, 0 failed, 0 skipped |
| Prepared HTTP runner syntax | **PASS** | PowerShell AST parse: 0 errors |
| New-schema live HTTP/concurrency tests | **BLOCKED** | Await 09B/11A approval/execution and controlled cutover |
| Three prepared SQL-provider tests | **NOT RUN** | Explicit approval/fixture guards; excluded from this run |
| Restart, terminal retry and legacy-history live proof | **NOT RUN** | Prepared runner phases, no modified host launch |
| Coordinated locking correction/stress validation | **NOT RUN** | Proposal only; existing risk remains |

Commands actually executed:
```powershell
dotnet build fyp_Humrah/fyp_Humrah.csproj -c Release --no-restore --verbosity quiet -p:UseAppHost=false -p:OutputPath=../tests/.local/message-preparation-build/
dotnet test tests/HumRah.Tests/HumRah.Tests.csproj -c Release --filter 'FullyQualifiedName~MessageIdempotencyTests' --logger 'trx;LogFileName=MessagePreparation.trx' --results-directory tests/.local/message-preparation-results --verbosity quiet -p:UseAppHost=false
```
Actual test summary: `Failed: 0, Passed: 16, Skipped: 0, Total: 16`. TRX: `tests/.local/message-preparation-results/MessagePreparation.trx`.

Existing warnings: CS1030 in unused scaffolded context and CS8629 in DriverVerificationService. Neither was changed in this scoped task. Compilation/unit success is not live integration proof. Two initial local edit attempts could not apply fully (unavailable python alias and newline marker mismatch); the edits were corrected and the subsequent build/tests passed. No database operation was involved in those edit errors.

## Prepared executable test coverage

`tests/Api/MessageIdempotency-Preparation.ps1` is **prepared, not executed**. It requires IsolationVerified, CutoverVerified and a DPAPI-protected fixture file. It checks main, the dedicated restricted catalog, exact approved schema, synthetic account emails and conversation ownership before HTTP writes. Fixture fields: rideId, bookingId, otherRideId, otherBookingId, driverUserId, riderUserId, outsiderUserId, driverToken, riderToken, outsiderToken. Two open synthetic bookings must share the authorized driver; the second may be on another ride. Tokens stay encrypted at rest and in process memory only; no fixture secrets belong in Git or reports.

BeforeRestart phase covers driver/rider sends, missing/malformed/empty UUIDs, sequential/concurrent identical retry, changed text, another booking, concurrent cross-booking conflict, independent sender UUIDs, different UUID/same text, unauthorized/anonymous attempts, SQL message/notification counts, history UUIDs, read timestamp and unread count. An existing legacy NULL-UUID message is required for that history check; absent fixture is explicitly BLOCKED, not PASS. No legacy record is rewritten to create it.

Optional CompleteFixture phase uses only the actual start/arrive/pickup/drop-off/complete APIs and refuses to bypass other active bookings. It tests identical terminal retry and rejection of a new terminal send. BeforeRestart records only synthetic message/UUID/IDs for AfterRestart to verify the original persisted message after an independently controlled API restart. The runner does not restart the API itself.

`tests/HumRah.Tests/Messaging/MessageProviderPreparationTests.cs` has Category=MessageSchema and additionally requires `HUMRAH_MESSAGE_TESTS_APPROVED=1`, process-only HUMRAH_TEST_CONNECTION and a private ID-only HUMRAH_MESSAGE_FIXTURE JSON file (RideId, BookingId, DriverUserId, RiderUserId). It validates the restricted schema and synthetic actual participants. Prepared tests:
- Real Microsoft.Data.SqlClient/EF valid insert and duplicate identifier rejection, approved-index classification and explicit rollback/read-back.
- Deterministic failure after message persistence but before notification persistence; no committed message or realtime hint.
- Concurrent identical service sends through separate contexts, one persisted message, one notification and exactly two total user hints (none for retry).

These are not counted among the 16 pure tests. Future runs should explicitly select Category=MessageSchema only after approval and fixture readiness.

## Coordinated locking correction proposal — not applied

Existing dependency findings:
- ProfileService.ChangeModeAsync: account UPDLOCK via AccountWriteLock, then InProgress ride/booking reads.
- RideLifecycleService.ChangeRideAsync(start): RideShare UPDLOCK/HOLDLOCK, participant discovery, then sorted participant account locks. This is the known opposite direction.
- BookingService acceptance and RideRequestService creation: discover group, lock group before ride; seats/bookings/notifications follow the ride lock. SeatAllocationService uses the caller's transaction.
- GroupService membership/invitation operations lock the group; deactivation reads outstanding rides. GroupRideAccessService explicitly requires group-before-ride. Reversing only lifecycle ordering would miss these paths.
- DriverRideService publication validates group and driver/vehicle eligibility in its transaction. Verification/document paths and vehicle writes have account/vehicle foreign-key dependencies, including implicit SQL locks even where no explicit helper is called.
- Messaging uses ride -> booking/history -> sender UUID key/range -> message/notification. Message and notification foreign keys can request participant account locks after the ride lock. The new sender-wide UUID lookup also spans different rides; Serializable range-lock conversions may deadlock. No deadlock-freedom claim is made.

Proposed coordinated order for operations that need these resources:
**participant Accounts ascending -> Groups ascending -> existing Vehicles ascending -> Rides ascending -> trip plans/requests/bookings in a fixed documented order -> seats/stops/documents -> sender/message keys -> notifications.** Skip unused categories; never acquire an earlier category after a later one. A newly inserted ride is not an existing ride to discover/lock; its owner/group/vehicle dependencies must already be protected. Verify implicit FK, query-plan and range locks against this design before implementation.

Implementation sequence for a later correction:
1. Outside the write transaction, read only IDs needed for ownership/participants/group/vehicle discovery (no routing network call under locks). This is a provisional snapshot, not authorization.
2. Start one EF transaction. Reuse AccountWriteLock for the complete sorted account set before group/vehicle/ride locks. Every participating writer, including booking acceptance and group-member changes, must adopt the same protocol in the same correction milestone.
3. Lock the discovered groups/vehicles/rides in order. Requery fresh ownership, booking participants/states, group membership, vehicle eligibility and relevant versions under protection. If a new participant or changed dependency is discovered, roll back and restart discovery with a bounded retry; never append a lower-order account lock while holding a ride.
4. Only after revalidation enforce actual active-journey mode rules and perform writes. Commit before network hints, tracking/ETA refresh and other external work. Preserve current seat/fare/event semantics.
5. Inspect execution plans/indexes for mode/participant queries: a sorted explicit lock order alone does not prevent table/range-scan locks on unrelated rides/accounts with RCSI OFF. Query/index changes need separate evidence/approval where schema is involved.
6. Keep RCSI/snapshot settings unchanged. Keep multi-vehicle expansion gated until coordinated correction and stress verification succeed. Do not disable existing baseline vehicle functions merely to hide the issue.

Synchronized regression preparation reuses the existing BatchHttp barrier and `DriverPreferenceBatch-ModeStress.ps1`; do not rerun the old one-iteration harness as proof of a corrected design. Extend with fresh API-created fixtures per round and bounded SQL waits, recording actual deadlock errors separately from expected business 409s:
- Driver mode switch vs start; passenger switch vs start; simultaneous starts for two shared participants; participant joins acceptance while start discovers/revalidates accounts.
- Group removal/deactivation vs publication/request/acceptance/start, preserving confirmed participant access; complete/cancel/drop-off vs mode switching.
- Message send/retry/read receipt vs mode/start/cancel/complete; same UUID on two different rides/bookings; opposite sender/recipient sends across rides.
- Future vehicle/document change vs verification/publication/start only after those changes are separately approved.
For every round read actual modes, participants, ride/booking state, seats, fares, messages and notices after completion; validate the winning serialized outcome, bounded retries and no orphan/duplicate records. Deterministic database-lock barriers and deadlock evidence collection require the controlled testing harness/provisioning permissions; do not grant admin privileges to the application login. A successful HTTP outcome is not evidence of no deadlock.

## File inventory and remaining approval boundary

Modified existing files:
- fyp_Humrah/Models/RideMessage.cs
- fyp_Humrah/Data/customDbContext.cs
- fyp_Humrah/DTOs/Messaging/RideMessageDto.cs
- fyp_Humrah/Services/Common/Messaging/MessagingService.cs
- fyp_Humrah/Services/Common/Messaging/IMessagingService.cs
- fyp_Humrah/Controllers/RideMessagingController.cs
- fyp_Humrah/Program.cs
- tests/Sql/09B-ProposedMessageClientId.sql and 11A-ProposedMessageIdempotencyIndex.sql
- their two Verify SQL files

Created:
- fyp_Humrah/DTOs/Messaging/MessageIdempotencyOptions.cs
- fyp_Humrah/Data/MessageModelCacheKeyFactory.cs
- fyp_Humrah/Services/Common/Messaging/MessageIdempotencyPolicy.cs
- fyp_Humrah/Services/Common/Messaging/MessageSchemaGuard.cs
- tests/HumRah.Tests/Messaging/MessageIdempotencyTests.cs
- tests/HumRah.Tests/Messaging/MessageProviderPreparationTests.cs
- tests/Api/MessageIdempotency-Preparation.ps1
- this report and local build/TRX evidence

**09B/11A: READY FOR APPROVAL, not executed.** Live messaging idempotency: BLOCKED pending approved DDL and coordinated Testing/client cutover. Lock correction: proposal only, unresolved and unvalidated. Existing seven integrity indexes and their reviewed scripts were preserved. No authentication sessions, recovery, multi-vehicle changes or frontend implementation were included. No access to the experimental branch was made.
