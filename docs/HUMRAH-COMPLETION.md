Current acceptance: [Final all-in-one report](HUMRAH-FINAL-ACCEPTANCE.md). All five features are now enabled only in Testing; older preparation checkpoints below are historical. Sharing reuses integer ShareRideId and create/list returns shareRideId, not a GUID shareId. Vehicle edit also requires RowVersion.

Latest status: [Final SQL/authentication acceptance](../tests/Reports/FinalSql-Authentication-Acceptance.md). Scripts 16/17 are now executed in Testing; revised 15/18 remain pending. The older checkpoint below is retained as history.

# HumRah backend completion — implementation and approval checkpoint

28 November 2026. Branch main. This is an implementation checkpoint, **not a claim that final backend acceptance has passed**. Main database and IIS configuration were not modified. No DDL, seed, backfill, commit or push was executed in this batch.

## Implemented code and actual verification

| Area | Source status | Runtime evidence |
|---|---|---|
| Coordinated transactions | Shared database/transaction-scoped write gate added before existing row locks at all 55 pre-existing EF service transaction entries; new mutation services use it too | SQL two-connection wait/release test PASS; five mode/start rounds PASS, 15 HTTP checks |
| Vehicle management | Existing service/controller extended: additional Car/Motorcycle registration, owner-safe duplicate checks, details/edit, deactivate/reactivate, soft remove/re-register, reverify, vehicle-specific private documents, driver eligibility revoke/restore | Policy/mapping tests and build PASS; live operations BLOCKED pending script 15 |
| Sessions and refresh | Session-bound JWTs, hash-only 32-byte refresh secrets, single-use rotation, replay revokes device session, device/all-device logout and session listing/revocation | Crypto/connection registry tests and build PASS; live state/rotation tests BLOCKED pending scripts 16/17 |
| Offline recovery | Approved policy: confirm current password to issue one recovery credential; 32 random bytes, hash only, shown once; old code replaced; failed password validation does not consume; success revokes sessions | Source implemented, schema-dependent live proof BLOCKED |
| SignalR revocation | Per-invocation session validation and server Abort registry for existing session connections; JWT expiry remains enforced by hub transport; session JWT capped at session deadline | Registry test PASS; live enabled-session SignalR proof BLOCKED |
| SOS and issue reporting | Existing RideEvent/IssueReport tables, participant ownership, nonce-safe SOS replay, transactional notifications, own emergency contact response | 23 HTTP checks PASS with SQL persistence and actual lifecycle APIs |
| Journey links | 256-bit hash-only credentials, expiry/revoke, explicit own-location consent, stale location suppression, local viewer | Build PASS; live operations BLOCKED pending script 18 |
| Final all-feature regression | Not started prematurely | BLOCKED until approved schemas are provisioned/verified and flags activated |

Final selected evidence for independent implemented paths: **35 xUnit checks PASS** (34 in CompletionFinalIndependent.trx + 1 endpoint-inventory test), **38 HTTP checks PASS** (15 stress + 23 safety). One additional staged DTO serialization check PASS. These are not a replacement for the final enabled-feature end-to-end run. Earlier targeted reruns are not double-counted.

Evidence:
- tests/.local/completion-results/CompletionFinalIndependent.trx
- tests/.local/completion-results/CompletionEndpointInventory.trx
- tests/Reports/CompletionModeStress-20261128-100658.csv
- tests/Reports/CompletionSafety-20261128-100845.csv
- tests/.local/completion-api-active.log

Build PASS, two existing warnings: CS1030 unused scaffolded context; CS8629 DriverVerificationService. The last disabled-feature compatibility refinements (explicit legacy VehicleType declaration and complete fresh GPS requirements) also compiled successfully into tests/.local/completion-staged; the active API need not be restarted merely to enable still-disabled code. Vehicle DTO serialization was checked against that staging assembly.

## Coordinated locking design

HumrahWriteCoordinator acquires SQL Server sp_getapplock resource HumRah:CoordinatedWrites:v1, Exclusive, transaction owner, bounded 5-second wait, through EF after BeginTransaction and before row reads/locks. Commit/rollback releases it. This intentionally serializes coordinated transactions across accounts, groups, rides, bookings, messaging, vehicles/documents, sessions and safety, avoiding the previous account->ride / ride->account writer inversion without separately reversing each algorithm.

Existing AccountWriteLock, group/ride locks, seat rules, RowVersion checks, fare locking/settlement and resource authorization remain. Lifecycle discovers/revalidates participants while holding the shared write turn and its ride lock, so cooperating booking writers cannot change that set during the transition. This is a conservative FYP throughput tradeoff, not a claim of unrestricted scalability or absolute deadlock freedom. Uncoordinated database writers and long statement/query-plan locks remain risks. No RCSI or global automatic retry was added. The stress log had no observed SQL 1205/deadlock/51020 entries for the successful rounds.

Known business exceptions now retain their HTTP status through the global handler; lock contention is an expected 409, not an unexplained 500. SQL transactions remain in EF services; no schema trigger or SQL transaction procedure was introduced.

## Combined SQL approval required

**User decision: keep all four stages disabled for review. No DDL was executed and no activation is authorized at this checkpoint.**

[Exact scripts, hashes and risks](../tests/Sql/Completion/README.md) · [SHA256 manifest](../tests/Sql/Completion/APPROVAL.json)

Execute only after explicit approval, fresh test-only COPY_ONLY/CHECKSUM backup and source/private-upload checkpoint. Stop the verified Testing listener before DDL. Four independently transactional stages:

1. 15-Completion-Vehicles.sql — vehicle state/type/rowversion, document owner FK using existing composite key; replace only the exact old Pending document index with a vehicle-aware key. Preserve verified legacy vehicles and unassigned photos/documents. No backfill. Includes only table-scoped metadata permission.
2. 16-Completion-Sessions.sql — sessions and hashed rotating refresh credentials with same-session predecessor FK and uniqueness.
3. 17-Completion-Recovery.sql — one active hash-only recovery code per user, matching the approved policy.
4. 18-Completion-JourneyShare.sql — hashed expiring/revocable share records and booking/ride FK.

All approval guards remain 0; all scripts restrict catalog to fyp_Humrah_Test. No main migration is prepared or executed at this point. It requires successful final regression, backup and separate approval.

Activation flags remain false/default in source configuration: VehicleManagement:Enabled, AuthCompletion:Enabled, JourneyShare:Enabled. Their guards allow only Testing and require the new schema. Live safety tests confirmed 503 for these gated features. Existing MessageIdempotency and SavedPlaces Testing activation were retained. Never set these flags on main/IIS before the separate main migration/cutover.

## Vehicle behavior

No DriverVerified precondition is imposed on standalone vehicle registration: an unverified owner can register a replacement. Motorcycle capacity is one passenger; Car retains the existing 1–20 range. Registration comparison follows the existing trimmed/space-and-hyphen-removed uppercase computed column; the existing SQL uniqueness remains final protection.

Unfinished rides block destructive changes; historical rides are retained. Deactivation/removal retain verification history but exclude inactive/removed vehicles from publication, matching, acceptance and journey start. Driver verification is recalculated after vehicle changes from approved personal documents and at least one active verified vehicle. A new typed vehicle becomes verified only after the complete explicitly linked registration/front/rear/side document set under the existing offline FYP image-approval policy. This is not external/government verification.

Legacy VehicleType may remain NULL; approved unlinked legacy documents are preserved and never guessed onto a vehicle. An owner may explicitly declare VehicleType through editing before new linked document uploads; this triggers reverification. Legacy personal documents remain available through the existing authenticated document endpoints. Re-registration of a removed owned plate reuses the original VehicleId and requires current RowVersion; another owner's plate or a currently registered plate remains 409.

## API contracts and examples

[Complete compiled route/parameter inventory](HUMRAH-API-ENDPOINTS.md) · [Existing HTTP examples](../fyp_Humrah/fyp_Humrah.http)

Examples below describe implemented contracts. Gated feature examples are **not yet live-verified**; placeholders are not actual credentials/IDs.

- POST /api/driver/vehicles: {"vehicleType":"Motorcycle","make":"<make>","model":"<model>","modelYear":2024,"color":"<color>","registrationNumber":"<plate>","passengerCapacity":1}. Response: VehicleDto with vehicleId, type, active/verified flags and base64 rowVersion.
- PUT /api/driver/vehicles/{id}: existing full update fields plus optional vehicleType. Response 204 or validation/ownership/in-use conflict.
- POST /api/driver/vehicles/{id}/deactivate, reactivate, remove, reverify: {"rowVersion":"<base64>"}. Response updated VehicleDto. GET /{id}/documents lists linked documents. POST /{id}/documents is multipart File, DocumentType, DocumentNumber; registration number must match that exact owned vehicle. Response {"documentId":<id>}; actual file remains on the owner-authorized document route.
- POST /api/auth/login: existing identifier/password, optional deviceLabel. With completion enabled, response contains userId, sessionId, accessToken, refreshToken, tokenType and sessionExpiresAt. Existing legacy contract remains while disabled. Signup uses the same gated issuance after the existing atomic user/contact creation succeeds.
- POST /api/auth/refresh: {"refreshToken":"<opaque credential>"}. Response fresh access token and rotated refresh token for the same session. Old refresh replay revokes that session; legitimate clients must single-flight refresh.
- GET /api/auth/sessions: owner-only metadata; no hashes or credentials. POST /api/auth/logout revokes current sid; POST /api/auth/logout-all revokes all owned sessions; DELETE /api/auth/sessions/{sessionId} revokes one owned session. Responses 204.
- Existing profile password-change endpoint retains its request/result contract and uses the session service when enabled. Password change, recovery consumption and session revocation use the Identity DbContext transaction; Identity still validates password strength. Existing signup Identity/application-context atomicity is not rewritten.
- POST /api/auth/recovery-code: {"currentPassword":"<current password>"}. Returns one recoveryCode once and invalidates the previous active code. POST /api/auth/recovery/reset: {"recoveryCode":"<code>","newPassword":"<replacement>"}; success 204, invalid code/policy 400. The code is never consumed on failed password validation. No SMS/email/admin bypass.
- POST /api/safety/rides/{rideId}/sos: {"clientEventId":"<UUID>","bookingId":<own booking>,"note":"<optional>"}; optional latitude/longitude must be a valid pair. Response {eventId,emergencyServicesContacted:false,contacts:[own active contacts],notice}. Matching retry returns the same event even after completion; new terminal SOS is rejected. Driver may omit bookingId; rider must identify their booking.
- POST /api/safety/rides/{rideId}/issues: {"bookingId":<own booking>,"title":"<title>","description":"<description>"}. Response {reportId,status:"Open"}; GET /api/safety/issues returns only caller-owned reports, capped at 50. Notification confirms local recording; there is no staffed emergency-response promise.
- POST /api/safety/rides/{rideId}/shares: {"bookingId":<own booking>,"expiresMinutes":30,"includeOwnLocation":false}. Response {shareId,expiresAt,relativeUrl:"/journey-share#token=<opaque token>"}. DELETE /api/safety/shares/{shareId} revokes. Anonymous viewer posts {"token":"<token>"} to /api/safety/shared-journeys/read. The token stays in URL fragment and POST body, not server URL logs. Expired/revoked/ended participation returns 410.

Sensitive auth/recovery/share responses use no-store. Sensitive endpoints have bounded per-IP rate limits; rate-limit responses are 429. Standard ownership/auth/status responses remain 400/401/404/409 as appropriate. A route's presence does not establish runtime success.

## Flutter integration guide

Retain the existing Figma layouts and shared API client. Before enabling the new backend flags, add new DTO fields and coordinated client support, then test on the actual target LAN.

Persist access/refresh credentials in existing secure storage. Keep one refresh operation in flight; replace the refresh credential atomically on success. Do not resend a consumed refresh credential from multiple parallel requests. On 401/revocation clear the session and return to login; token revocation also closes active SignalR connections. A password reset/change signs out all devices. Recovery code must be shown once with explicit instruction to keep it offline; never put it in application logs or analytics.

Vehicle management must retain server RowVersion and send it for state changes/re-registration. Use multipart uploads with explicit VehicleId in the route; show NULL-vehicle legacy documents separately instead of guessing associations. Honor unavailable/loading/empty/409 states. Existing user commitments remain accessible independent of CurrentMode.

Messages must retain one UUID and exact payload per logical send while uncertain, reuse it on retry, reconcile returned MessageId, and accept NULL ClientMessageId in legacy history. Never generate a new message UUID merely because a response was lost.

SOS must display that no emergency service/call/SMS was automatically contacted, provide the caller's own contact actions, and handle unavailable LAN/GPS. Shared links show only the consenting owner's own fresh location; never expose unrelated participants' GPS, contacts or private documents. The local viewer requires reachability to the API host.

## Offline and IIS deployment guide

Backend runtime uses the existing local SQL Server, OSRM, SQLite/map resources and local SignalR. No cloud/email/SMS dependency was introduced. Configure clients with the host's reachable LAN address, not 127.0.0.1 on the phone. Local map resources must be available; backend offline capability does not by itself make any remaining external Flutter tile requests offline. Do not silently replace real routes with fabricated geometry.

Do not deploy this completion schema to main/IIS yet. After all Testing stages and final regression pass, take a version-matched source/configuration/private-upload and main-database backup, obtain explicit main-migration approval, then use the existing reviewed IIS deployment script. Preserve app pool identity, verified database connection, private-file permissions and existing backups. Keep credentials/JWT keys outside source and command arguments. Verify protected endpoints, authenticated flows, files and session persistence after pool recycle. HTTP on an isolated LAN is not encrypted; use the existing trusted HTTPS deployment configuration for sensitive operation. No IIS settings were changed here.

## Database artifacts and pending verification

[Current physical Testing ERD](HUMRAH-MASTER-ERD.mmd): generated from actual sys metadata, 31 tables and 75 FK column mappings. It deliberately excludes unapproved completion tables/columns. It is not a claim that main has the same schema. Update it from live SQL again after approved stages execute; do not label proposed tables as already deployed.

The final enabled-feature regression remains blocked by schema approval. It must cover vehicle lifecycle/eligibility and publish/remove races; session rotation/replay/expiry/password/recovery rollback and SignalR abort; sharing expiry/revoke/privacy; driver-to-rider ride/booking/lifecycle/history; group invitation expiry/reinvitation; expired request resubmission; luggage boundaries; and forced-write failures. Existing fixtures must be retained, and timed cases must use controlled test clocks/service injection rather than direct SQL status updates. A successful build or these independent checks are not final end-to-end proof.

Original defects corrected during this batch: DLL output was initially locked by the running test API (stopped only the verified listener); one document projection referenced a wrong variable; signup/login device-label integration was corrected before activation; constrained route parameter action conflicted with MVC's reserved name and was renamed operation. One initial launch also hit a transient SQL guard connection error; a direct restricted connectivity check passed. Failed attempts were not recorded as successful acceptance.

Stop/approval boundary: execute only the four exact reviewed scripts against fyp_Humrah_Test after approval, verify schema, enable flags there and continue functional regression. Do not declare backend completion or prepare an original/main migration before that final regression passes.



