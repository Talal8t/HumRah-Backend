# Message Idempotency — Execution and Verification

28 November 2026 (Asia/Karachi). Repository `D:\fyp_Humrah`; branch `main`.

## Result

**Approved schema and Testing-only activation PASS.** Selected passing evidence: **38 HTTP checks plus 19 xUnit checks (16 pure + 3 actual-provider)**. The initial HTTP matrix ran before a subsequently discovered messaging race defect; the affected 16-case concurrency/pagination/terminal phase was rerun successfully after the fix. Original failed evidence is retained below, not overwritten or counted as PASS.

No original-catalog writes, unrelated schema proposals, global retry mechanism, RCSI change, wider lock-order redesign, frontend changes, commits or pushes were performed. Existing fixtures and historical messages were retained. The Testing listener is running with the feature enabled only in its process environment.

## Reviewed SQL and preservation

All four original files still match the approved SHA256 hashes. Repository mutation approval guards remain disabled; only private execution copies set Approved=1.

| File under tests/Sql/ | SHA256 | Execution |
|---|---|---|
| 09B-ProposedMessageClientId.sql | 36C95E452986DBA62160310A1B873266D55D63BAD9AA662FD2BDD70BD3F493C2 | PASS committed, first |
| 11A-ProposedMessageIdempotencyIndex.sql | A6FAD81D7AACCE83C9DDFE744AFED7936CD3011D5A3698AE63E5BE27140E3C53 | PASS committed, second |
| Verify-09B-ProposedMessageClientId.sql | 788E379BC9CC5975EC4EBD98D2B4B741779660FBC9BAFF3DF1527D94FF2DB31F | PASS, unchanged |
| Verify-11A-ProposedMessageIdempotencyIndex.sql | 3931D31F704C6376F1DD25E5568766EDB29C5BE02B3CF1BE26EB38C5C02F56C3 | PASS, unchanged |

The verified Testing API was stopped before DDL. Stages used their own reviewed transactions. Neither mutation stage failed or required rollback; post-commit verification initially exposed a metadata permission issue described below. The already committed index was never represented as rolled back.

Fresh backup: `C:\Users\UC\message-20261128-091511-fyp_Humrah_Test.bak`. COPY_ONLY with CHECKSUM, HEADERONLY identity/checksum checks and RESTORE VERIFYONLY WITH CHECKSUM all passed. No restore was executed; full restoration drill remains deferred as approved.

Private checkpoint: `tests/.local/message-20261128-091511/` contains source/SQL archive, uncommitted status and HEAD, isolated uploads archive/hash manifest, controlled executed SQL, exact post-change metadata, all pre-change legacy message identities/content hashes, API logs and final invariants. Keep private. Existing private-upload hashes matched at final verification.

## Before/after schema and legacy preservation

Before: ClientMessageId absent, proposed index absent. After:
- `dbo.RideMessage.ClientMessageId`: built-in uniqueidentifier, length 16, nullable, default_object_id=0, not identity, not computed.
- `UX_RideMessage_Sender_ClientId`: unique nonclustered, enabled, nonhypothetical, filtered; exactly SenderUserId ordinal 1 ASC, ClientMessageId ordinal 2 ASC.
- Actual SQL filter: `([SenderUserId] IS NOT NULL AND [ClientMessageId] IS NOT NULL)`.

Both independent verifiers passed without relaxing metadata checks or changing their approved bytes. The corrected comparator includes all key columns before count/order/direction checks; no descending-column exclusion was used.

All **16** pre-change messages retain NULL ClientMessageId, matching MessageId, booking/ride/participant identities, SHA256 text hash and SentAt. ReadAt was allowed to change only through the authorized read-receipt workflow. A legitimate text-only legacy message was created through the disabled API before activation; no SQL legacy backfill or status manipulation was used.

### Necessary restricted permission correction

Initially the restricted principal saw `has_filter=1` and both keys, but SQL Server hid `filter_definition` as NULL. The verifier correctly refused to PASS and activation remained stopped. Provisioning inspection confirmed the exact filter above. Granted only:
```sql
GRANT VIEW DEFINITION ON OBJECT::dbo.RideMessage TO [humrah_test_user];
```
This test-table metadata permission is required by the startup guard; no administrative privilege was granted. The unchanged restricted verifier then passed. Final restricted proof: catalog fyp_Humrah_Test, login humrah_test_user, IS_SRVROLEMEMBER('sysadmin')=0, HAS_DBACCESS('fyp_Humrah')=0 (explicit denial, not unknown).

## Activation and contract

`MessageIdempotency__Enabled=true` was set only for the isolated Testing process. Program's environment/catalog/restricted-login/column/index startup guard passed. Main appsettings files were not enabled, and the unused scaffolded DbContext was not modified. Existing SavedPlaces Testing activation and isolated JWT/uploads settings were preserved.

The existing test launcher now accepts Debug/Release configuration and launches the compiled DLL when SkipBuild is selected. Its previous no-build dotnet-run path expected an apphost executable despite UseAppHost=false; the first start attempt failed before serving requests. Direct DLL launch uses the project content root and existing test guard, avoiding an unnecessary build.

The existing POST route remains `/api/messages/rides/{rideId}/bookings/{bookingId}`. Enabled input requires a nonempty client UUID and the existing validated text. Sender comes from JWT sub, and actual participant authorization precedes lookup. A matching sender/UUID/ride/booking/recipient/trimmed ordinal text returns the original DTO and MessageId. Conflicting reuse returns a generic 409 without another conversation's content. Authorized committed retries work after completion; new terminal sends remain rejected. Legacy history returns nullable ClientMessageId.

Message and notification persistence still share one EF transaction; NotificationService and RealtimeService were reused. Retry returns produce no additional notification or refresh hint. Unique-key recovery remains specific to SQL 2601/2627 naming the approved index, with rollback/disposal and failed-attempt entity detachment before fresh authorization/reread; unrelated failures are not successful replays.

## Test execution and exact evidence

| Evidence under tests/Reports/ unless stated | PASS | FAIL | Stage |
|---|---:|---:|---|
| MessageIdempotency-BeforeRestart-20261128-091954.csv | 21 | 0 | Initial HTTP matrix |
| MessageIdempotency-ConcurrencyAndTerminal-20261128-092219.csv | 14 | 2 | Original race failure, superseded affected phase |
| MessageIdempotency-AfterRestart-20261128-092441.csv | 1 | 0 | Actual fixed-host restart / committed terminal message |
| MessageIdempotency-ConcurrencyAndTerminal-20261128-092604.csv | 16 | 0 | Post-fix affected HTTP regression |
| tests/.local/message-provider-results/MessagePostFix.trx | 19 | 0 | Final 16 pure + 3 provider checks |

Selected passing HTTP rows total 38; xUnit total 19. Historical reruns/earlier provider successes are not added again. The two original FAIL rows remain documented. No scenario is reported as blocked due to missing fixtures; the required legacy fixture was legitimately prepared. No unrelated 172-case integrity matrix was repeated.

Actual final command/output:
```powershell
dotnet test tests/HumRah.Tests/HumRah.Tests.csproj -c Release --filter 'Category=MessageSchema|FullyQualifiedName~MessageIdempotencyTests' --logger 'trx;LogFileName=MessagePostFix.trx' --results-directory tests/.local/message-provider-results --verbosity quiet -p:UseAppHost=false
# Failed: 0, Passed: 19, Skipped: 0, Total: 19
```

Targeted backend Release builds passed, 0 errors and two existing warnings (CS1030 in unused scaffolded context; CS8629 in DriverVerificationService). Builds were performed for initial activation and the confirmed application fix, rather than after every HTTP case.

The HTTP runner phases actually used:
```powershell
# All use -IsolationVerified -CutoverVerified -FixturePath tests/.local/message-fixture.dpapi
# BeforeRestart; then ConcurrencyAndTerminal; AfterRestart after deploying the fix;
# finally ConcurrencyAndTerminal on a new API-created open booking for regression.
```

Fixture credentials/JWTs remain only in DPAPI-protected local files and process memory. Fresh login after restart supplied new JWTs; no assumption of an unchanged ephemeral signing key was made. Provider fixture JSON contains IDs only. Fixtures were created via real signup, verification, routing, publishing, trip-plan, request and booking APIs; no SQL eligibility/lifecycle overrides were used. The initial fixture attempt omitted the required journey smoking preference and did not match; the corrected setup reused that existing contract. Earlier partial synthetic accounts/ride/trip were retained. New regression booking creation preserved the original completed fixtures.

### HTTP coverage

PASS: driver-to-rider and rider-to-driver sends; missing/malformed/empty UUID rejection; sequential identical retry; same UUID with changed content; same sender UUID on another authorized booking; independent sender UUIDs; identical text/different UUIDs; unauthorized and anonymous requests; legacy NULL history; read-receipt persistence and unread count; bounded latest/older/newer cursor pagination.

PASS: response-level concurrent identical submissions returned 200/200 and the same MessageId. The test supports at most two explicit same-payload retries for an uncertain 409, without any global application retry. In the passing post-fix round initial responses were already 200/200.

PASS: post-fix cross-booking race returned 200/409. The losing response was checked for the explicit generic UUID-reuse message, not just a status code. SQL confirmed one message and one notice. This distinguishes an actual UUID conflict from `sql_deadlock` or `sql_lock_timeout`.

PASS: actual start/arrive/pickup/drop-off/complete APIs, identical terminal replay returning the original message, new terminal send rejection, readable terminal history. The original committed terminal message was retrieved successfully after the actual API restart and fresh login.

### Real provider, rollback and realtime evidence

All three Category=MessageSchema tests passed with actual EF Core / Microsoft.Data.SqlClient and the restricted Testing connection:
1. Valid message insert followed by duplicate sender/UUID insert produced **SQL 2601** on UX_RideMessage_Sender_ClientId; explicit rollback and read-back confirmed no probe row survived.
2. Injected failure after message SaveChanges and before notification persistence rolled back the message and staged notice; read-back found neither, and the fake realtime collector observed **zero hints**.
3. Separate-context concurrent identical service sends returned the same MessageId, with one persisted message and one notice. An independent SQL connection saw the committed row before each hint. Exactly **two** user hints were observed for the single new message (one per participant); the retry produced **zero additional hints**.

Safe TRX output:
- `Observed SQL 2601 on UX_RideMessage_Sender_ClientId; rollback follows.`
- `PASS forced rollback: no message, no associated notification, zero realtime hints.`
- `PASS both concurrent replies share MessageId; one message/notification; independent connection saw commit before each of exactly two hints.`

## Original failure and targeted fixes

Initial response-level cross-booking race: expected 200/409, actual **200/500**. SQL Server selected a transaction as a **1205 deadlock victim** during SaveChanges. EF's execution strategy wrapped the DbUpdateException/SqlException in InvalidOperationException, which the controller's prior typed SQL catches did not recognize. The runner's conflict-explanation row also failed; both original rows were preserved.

Fixes, scoped only to messaging:
- FindRetryAsync takes UPDLOCK/HOLDLOCK on the sender/UUID lookup, including the missing-key range, avoiding the observed shared-read-to-insert conversion race across different ride locks.
- MessageIdempotencyPolicy.SqlErrorNumber walks inner exceptions, so wrapped 1205/1222 become explicit 409 codes `sql_deadlock` / `sql_lock_timeout`. Unrelated constraints are not replays.
- Rollback cleanup tolerates an already-completed transaction only for an actual deadlock victim (SQL Server has rolled it back); failed-attempt tracked entities are detached in finally.
- Test diagnostics select the actual non-200 loser and inspect the conflict body. DPAPI fixture decoding trims the file newline; no credentials were changed or fabricated.

No EnableRetryOnFailure/global retry, account/group/ride lock-order redesign or isolation setting change was introduced. The known wider mode/start locking risk remains unresolved.

### SQL errors distinguished

- **2601:** actually observed and validated by the approved-index duplicate provider probe.
- **2627:** supported by the specific approved-index collision handling, but **not separately induced**; the created unique nonclustered index raised 2601.
- **1205:** actually observed in the initial API race and caused the recorded HTTP 500; retained in api-enabled.log. The affected post-fix API log contains zero observed 1205/deadlock entries for the executed regression. This does not establish deadlock freedom for all workloads, nor separately force the wrapped-error HTTP mapping after the correction.
- The approved-index service recovery branch is defensive; its SQL collision classifier/rollback probe and normal replay paths were exercised, but the branch was not artificially forced past the new key-range lock.

## Final SQL read-back

`tests/.local/message-20261128-091511/final-invariants.json`:
- Duplicate nonnull SenderUserId/ClientMessageId groups: **0**.
- Orphan NewMessage notification rows: **0**.
- UUID messages without exactly one correct recipient notice: **0**.
- Explicit original database access: **0**, sysadmin: **0**.

Both exact schema verification results are stored in the same checkpoint. No fixtures/messages/notices were deleted as cleanup.

## Flutter integration contract — documentation only

1. Generate one UUID for each logical outgoing message.
2. Persist/retain that UUID together with the exact payload while delivery is uncertain.
3. Retry using the same UUID and payload; never generate another UUID because the HTTP response was lost.
4. Reconcile the returned server MessageId with the pending local message, including successful replay responses.
5. Treat UUID conflict as a payload/identifier issue; handle transient concurrency codes with a bounded retry of the unchanged logical send.
6. Support nullable ClientMessageId in legacy history.

No Flutter code or production/client cutover was implemented in this batch. Main mode retains the previous contract with activation disabled.

## Files changed during execution

Application fixes: MessagingService.cs, MessageIdempotencyPolicy.cs, RideMessagingController.cs (existing messaging folders).

Test infrastructure/runners: tests/Api/Start-TestApi.ps1; MessageFixture.ps1 (new); MessageFixture-Renew.ps1 (new); MessageIdempotency-Preparation.ps1; tests/HumRah.Tests/Messaging/MessageProviderPreparationTests.cs (stronger provider/hint evidence). Added this report and raw CSV/TRX/private checkpoint files. Prepared model/DTO/configuration files from the prior stage were reused; approved SQL/verifier files were not edited.

## Remaining limits / stop point

- **PASS:** requested Testing-only message idempotency implementation and executed targeted verification, including observed-defect correction.
- **NOT RUN:** separate 2627 induction, artificially forced service collision-recovery branch, exhaustive fault/deadlock schedules, full backup restore drill (explicitly deferred).
- **UNRESOLVED, outside this batch:** coordinated wider transaction-locking correction. Passing messaging rounds are not proof that mode/start or other operations are deadlock-free.
- **NOT IMPLEMENTED:** Flutter cutover, multi-vehicle expansion, auth sessions, password recovery.

Stop after this batch. No commit/push or experimental-branch access was made.
