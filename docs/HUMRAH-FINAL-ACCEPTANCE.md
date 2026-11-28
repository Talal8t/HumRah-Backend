> Update 28 Nov 2026: the subsequently authorized main upgrade is recorded in [HUMRAH-MAIN-UPGRADE-RESULTS.md](HUMRAH-MAIN-UPGRADE-RESULTS.md). Earlier main-not-executed statements below describe the previous checkpoint.

# HumRah final backend acceptance — consolidated execution

28 November 2026 (Asia/Karachi). Repository D:\fyp_Humrah, branch **main**.

**Implemented and activated the remaining approved backend features in Testing. Executed acceptance scenarios passed after targeted fixes/retests, with the scope and limitations below.** No main mutation, IIS deployment, commit/push, experimental-branch access or fixture cleanup occurred.

## 1. Database execution and preservation — PASS

One fresh test-only COPY_ONLY/CHECKSUM backup was taken before this batch's DDL; database identity/checksum and RESTORE VERIFYONLY passed. Source/SQL/uncommitted status and private uploads were checkpointed. Existing image hashes and pre-change vehicle/document identities, paths and verification state were preserved. No legacy associations were guessed, no seed/backfill or re-execution of Scripts 16/17 occurred.

| Executed stage | Original SHA256 | Result |
|---|---|---|
| 15-Completion-Vehicles.sql | 5673DE2E7FD56D845669778E2DD2F62B69072F56F5D2227A70A0B0448FE67D40 | PASS separate transaction |
| 18-Completion-JourneyShare.sql | FD0F433FC65795C6E9D417254EA5D0AC85B8E17BA0904E954D76720FF1C5C1F5 | PASS separate transaction |

Original files and guards remain unchanged/disabled; only private execution copies enabled approval. Exact new column types/nullability, rowversion, complete index key count/ordinal/direction/type/uniqueness/filter/status and trusted composite owner FKs were independently checked. Actual CHECK/default definitions are in the schema inventory and checkpoint; SQL-normalized OR predicates were inspected without stripping parentheses to force a match. Existing VehicleId/UserId key was reused.

All five features are active only in Testing: VehicleManagement, JourneyShare, AuthCompletion, MessageIdempotency and SavedPlaces. Existing production safeguards were retained. ShareRide is reused; **JourneyShare was not created**. The table count is exactly **34**.

## 2. Final test evidence

One full xUnit execution:
`dotnet test ... --no-build --logger trx;LogFileName=FinalFullSuite.trx ...`

Actual result: **107 PASS, 1 FAIL, 0 skipped, 108 total**. The failed existing SignupPasswordHashTests required two runner environment variables which were initially missing, not an altered password policy. Reran that exact case with its existing DPAPI-backed synthetic fixture: PASS. Also ran the added vehicle Pending/ownership constraint test: PASS. `FinalTargetedClosure.trx` records **2 PASS**. Thus all 108 cases from the full run have passing evidence after the prerequisite correction; one additional new constraint case passed. The original failed TRX remains preserved. The full matrix was not repeated after the correction.

Other final xUnit evidence (not added again to the unique full-suite total): FinalClockAndContracts.trx **13 PASS** (three expiry checks, endpoint inventory, nine fare/route/strict-flexible cases); FinalLuggageExactFixture.trx **1 PASS**, exercising luggage values 0, exact capacity, excess and negative values through the actual matching service.

Final HTTP assertion evidence:

| CSV prefix / phase | Actual evidence | Notes |
|---|---|---|
| FinalVehicle | 43 PASS | Complete new vehicle/document/lifecycle/eligibility matrix; runner exit 0 |
| FinalVehicleConcurrency | 10 PASS | Last-vehicle removals, publish/deactivate, start/remove, history; exit 0 |
| Batch06-07 latest core run | 118 PASS, 2 initial FAIL | Full core/ETA/navigation/sharing/safety/communication run; failures were an older test missing message UUID, addressed below |
| ModeAndBooking BookingOnly | 75 PASS rows, then SQL connection timeout | Booking cases completed; final reporting query interrupted. Do not describe the runner as exit 0 |
| Batch08-Groups final run | 47 PASS rows, then HTTP timeout | Group path reached passenger drop-off; remaining completion was rerun separately |
| FinalGroupCompletion | 16 PASS | Targeted actual group route/schedule/match/booking/start/pickup/drop-off/complete/final-settlement path; exit 0 |
| FinalSignalR | 7 PASS | Corrected UUID payload; both rider devices received committed message hint; unrelated account isolated; reconnect works; exit 0 |
| FinalCrossModule False | 13 PASS | Profile/contacts/preferences/saved records/local tiles/ratings/history; exit 0 |
| FinalCrossModule True | 7 PASS | Same JWT/share/vehicle/saved records after actual restart; revoke afterward; exit 0 |
| FinalDocumentAcceptance | 1 PASS | Acceptance and multipart replacement race, preserved documents and one booking/seat |

These are assertion rows across fixtures, not a claim of unique end-user features or a flawless first run. Original interrupted/failed evidence was retained rather than overwritten. No previous 172-case matrix was repeatedly executed.

## 3. Verified functionality

### Vehicles and documents

Additional Car/Motorcycle registration, multiple vehicles, owner details/listing, edits, normalized duplicate protection, one-passenger motorcycle capacity and 1–20 car policy passed. Edits now require current RowVersion; stale edits return 409. Incomplete explicit reverification returns 409.

Each new vehicle has its own registration/front/rear/side images. Cross-owner uploads/files and personal-document linkage are rejected; registration document number must match the owned vehicle. Replacement retains historical document rows. Existing personal CNIC/licence records and legacy NULL vehicle associations remain independent. The offline FYP approval policy is preserved; an Approved image is not a government verification claim.

Deactivation/removal retain historical verification but remove active eligibility. Last eligible removal revokes DriverVerified; another eligible vehicle preserves it. An unverified account can register a replacement. Reactivation or complete reverification restores eligibility with valid personal documents. Removed owned plate re-registration reuses VehicleId, requires RowVersion and reverification. CurrentMode and rider activity remain intact. Unfinished rides block destructive changes rather than being silently cancelled.

Concurrent last-two removal and publish/deactivate tests verified actual SQL outcomes. Start versus remove returned 200/409 and preserved the journey. Concurrent document replacement versus acceptance returned 409 for replacement and 200 for booking, preserving all pre-existing documents and allocating one seat. The per-vehicle Pending index was additionally checked with rollback-only real EF writes: different vehicles accept distinct Pending rows, same-vehicle duplicate fails, cross-owner FK fails (547), and no probe rows survive.

### Sharing

Existing **ShareRide** identities/hash fields are used. Tokens are 32 random bytes and only hashes are stored. Driver/rider ownership, original exact BookingId, expiry/revoke, private owner listing, anonymous valid-token read and no secret/hash in listings were exercised. Cancellation/rebooking cannot move an old rider share to a new booking (410 checked).

Consent withdrawal and missing GPS hide coordinates; fresh owner GPS is shown and unrelated participants' GPS/private information are excluded. Tracking stale/future sample validation and link expiry were tested; a separate clock-forced anonymous read of an otherwise active link with stale owner GPS was not added. The source freshness condition remains in place. No SQL timestamps/statuses were rewritten to create time fixtures. Ended journeys invalidate both participant links. Concurrent viewing/revocation serializes and revoked links remain 410. A live token survived an actual API restart and was subsequently revoked.

The local /journey-share viewer was tested in headless Edge/Playwright at 390x844, with external requests blocked: **zero external requests, zero page errors**, local response displayed, and secret fragment removed from the address. Screenshot/evidence remain private in tests/.local/final-viewer-mobile.png and final-viewer-browser.json. Local PBF endpoint returned 200. Viewer presents minimal status/coordinates; **it is not a full turn-by-turn or graphical map UI**. Flutter/map rendering still uses the local tile/API contract. Backend offline/LAN reachability does not guarantee delivery if a device cannot reach the host.

### Core, groups, communication, safety and accounts

The combined core run exercised real publishing, rider planning/matching, strict preference/fare contract, request/acceptance/seat allocation, start/arrival/pickup/drop-off/completion, GPS, local OSRM ETA/navigation, terminal tracking cleanup and capped final fare settlement. Booking concurrency covered duplicate requests, final-seat competition, repeat acceptance, cancellation, legitimate rebooking and released-seat reuse. Actual rating writes and both activity APIs passed on completed synthetic participants.

Group creation/invitations/membership, routes/schedules, private visibility, matching/booking, membership-change access and final capped settlement were exercised. Controlled-clock invitation expiry/reinvitation passed and preserved historical invitations; no direct SQL status update was used. Request effective expiry and invalid target state are covered; **no successful resubmission to an already expired/in-progress target is claimed**. Legitimate fresh-target/cancelled-booking resubmission and duplicate protection were verified. This preserves the existing policy rather than changing it to satisfy a test.

SignalR/notifications/messages/read receipts/unread counts were verified, including real two-device refresh, restart history and session revocation tests in the full suite. AuthCompletion includes secure refresh rotation/replay detection, device/all-device revocation and approved offline recovery. Failed recovery validations do not consume codes; transactional rollback and password/session consistency passed. The earlier detailed auth evidence remains linked in FinalSql-Authentication-Acceptance.md and is not recounted as new HTTP rows.

SOS/issue APIs remained compatible: alert/event/contact/notification persistence, participant ownership and explicit emergencyServicesContacted=false passed. No external SMS/email/emergency-services/Admin integration was introduced.

## 4. Confirmed defects and test corrections

- Fixed ShareRide startup guard's leftover reference to the removed duplicate table.
- Added missing edit RowVersion check and rejection of incomplete reverification before activation.
- Found uncoordinated notification delivery-completion/expiry writes during the core run; added short EF-coordinated transactions around those writes, **after** network delivery. Rebuilt/restarted only for that fix. OSRM/image work and SignalR delivery remain outside protected write phases.
- Updated the old SignalR test's text-only payload to the required UUID contract. Initial HTTP 400 and the missing hint were genuine failed assertions; the focused seven-case communication rerun passed.
- Initial clock tests timed out against the shared live workload; isolated provider rerun exposed a test-side default-JSON property casing mismatch, corrected without changing API behavior. Final 13-case clock/contracts run passed.
- Luggage test initially found no eligible unexpired fixture. Created a new real two-seat ride/plan via APIs and passed exact-fixture boundary checks; no eligibility/status overrides were used.
- Full-suite password-hash check initially lacked its runner fixture, corrected using encrypted existing credentials; only affected checks rerun.
- Intermittent LocalDB login/command and HTTP timeouts interrupted two runners. Successful individual rows remain evidence, but interrupted runs are not labeled successful processes. All completed target closures are listed separately.

## 5. Database integrity and preservation

Final post-mutation checks: **34 tables; 65 enabled/trusted FK relationships; zero FK orphans; zero disabled/untrusted CHECKs; no JourneyShare table; restricted principal HAS_DBACCESS('fyp_Humrah')=0.**

Exact duplicate checks found zero duplicate active ride/rider requests, booking/request rows, ride/seat identities, group memberships, sender/message UUIDs or share hashes. Every UUID message had exactly one matching recipient notification. Final schema/constraint data is metadata only, with no passwords, user records, tokens or test permissions exported. All pre-existing private-upload hashes matched.

Physical files:
- docs/HUMRAH-FINAL-SCHEMA.json — exact metadata inventory.
- docs/HUMRAH-FINAL-SCHEMA.sql — schema-only export, disabled/Testing-targeted; not executed as a restore/upgrade.
- docs/HUMRAH-MASTER-ERD.drawio — editable XML, 34 verified physical table vertices and 65 FK edges; parsed successfully.

No whole-schema restore drill is claimed. The schema export is source-derived from actual metadata; backup VERIFYONLY is not a restoration drill.

## 6. Deliverables and production boundary

- [Complete compiled API inventory](HUMRAH-API-ENDPOINTS.md) with DTO/action sources; [request/response contracts](HUMRAH-COMPLETION.md) and existing HTTP request file.
- [Editable master Draw.io ERD](HUMRAH-MASTER-ERD.drawio).
- [Final SQL schema export](HUMRAH-FINAL-SCHEMA.sql) and [metadata](HUMRAH-FINAL-SCHEMA.json).
- [Consolidated main upgrade SQL proposal](HUMRAH-MAIN-UPGRADE-PROPOSED.sql) and [migration review](HUMRAH-MAIN-MIGRATION-PROPOSAL.md).
- [Flutter integration guide](HUMRAH-FLUTTER-INTEGRATION.md).
- [IIS deployment guide](HUMRAH-IIS-DEPLOYMENT.md).

Main baseline was inspected **read only** (29 existing tables) to prepare the upgrade proposal. The generated proposal strips test-only permissions/principals and contains no synthetic rows, passwords or credentials. Every stage remains approval-disabled. It must be reviewed against the current main metadata and approved backup before separate explicit main execution. Production activation requires a reviewed release of equivalent schema safeguards; current code intentionally limits completion activation to Testing. No IIS deployment or main migration was performed.

## 7. Limits and acceptance interpretation

This is backend acceptance for the explicitly executed scenarios, not physical Android/Flutter integration proof, absolute deadlock freedom or production scalability. Global coordination trades throughput for simplicity and still has bounded contention responses. SQL instability and every original test failure are disclosed above.

No new feature work is held for another SQL preparation round: approved Testing schema and implementation are active. Main deployment remains a separate authorization boundary. The local share viewer intentionally displays status/coordinates rather than a complete map UI. Destructive schema restoration, production migration/IIS, external emergency dispatch and full physical-device tests were **NOT RUN / not authorized**. No claim is made that every possible concurrency schedule, message collision or legacy ambiguity has been exhaustively tested.

Fresh verified backup: C:\Users\UC\final-all-20261128-111803-fyp_Humrah_Test.bak
Private preservation/evidence checkpoint: D:\fyp_Humrah\tests\.local\final-all-20261128-111803

