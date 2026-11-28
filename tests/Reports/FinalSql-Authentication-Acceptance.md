# Final SQL corrections and authentication acceptance

28 November 2026. Branch main. **Authentication acceptance PASS within the executed scope. Vehicle/sharing execution remains BLOCKED pending approval of revised Scripts 15/18.**

## Executed authentication stages

Scripts 16 and 17 were executed only against fyp_Humrah_Test, in separate transactions, after stopping the verified Testing listener and taking a fresh COPY_ONLY backup with CHECKSUM. Backup database identity, checksum flag and RESTORE VERIFYONLY passed. Source/SQL/uncommitted-state and private-upload checkpoints were preserved. No restore, original-database changes, administrative grants, IIS deployment, fixture deletion, commit or push occurred.

- 16 SHA256: FD1C92B9ADC958E408E36064D72D9D342E8FF9F2C56AB58E37F9B5CF4E60053D
- 17 SHA256: B9A80B4BD0B3F6817BE87DA2A11C31E2D23E6811E260F226B761C2D977A7B3BD

Exact independent verification passed for every table column/type/nullability/identity, UTC default/name, PK/UQ identity, index key count/order/direction/type/filter/status, composite FK and trusted CHECK definition. Original repository guards remain disabled; approval was enabled only in private execution copies. AuthCompletion is enabled only in Testing; vehicle and sharing flags remain disabled.

## Actual test evidence

| Evidence | Results |
|---|---|
| AuthFinal-Run-20261128-103944.csv | 42 PASS: signup/login sessions, rotation/replay, independent devices, logout/current/all/individual, recovery replacement/invalid/weak/success/concurrent consumption and SQL persistence |
| AuthTransport-20261128-104819.csv | 13 PASS: password change/revocation, actual SignalR websocket handshake and termination on logout, signed expired/legacy/mismatched-subject JWT rejection |
| AuthFinal-AfterRestart-20261128-110625.csv | 3 persistence checks PASS: same saved JWT survives actual restart; saved refresh rotates; rotated JWT authorized. One UTC assertion was a test-only false failure because PowerShell parsed the ISO string into DateTime |
| AuthFinal-WireUtc CSV | 1 PASS: actual raw JSON timestamps retain UTC; supersedes the false stringification assertion above |
| AuthFinalProviderSequential.trx | 8 PASS: five actual EF/Identity acceptance tests, bounded-lock HTTP test, two ShareRide mapping tests |
| CoordinatorTracking CSV | All 20 GPS requests HTTP 200 across two independent active rides; latest positions verified in SQL; rides completed through APIs |

Selected accepted HTTP cases total **59**, plus **8 xUnit cases** and **20 measured GPS requests**. No previous full matrices were repeated. Credentials remain in memory/DPAPI only; token/recovery credentials are hash-only in SQL.

The five real-provider auth tests verified explicit signup-session failure/account recovery, refresh write rollback, recovery rollback of password/code/session changes, session/refresh expiration through an injected test clock without SQL overrides, and synchronized login/password-change safety. One initial provider run deliberately held the global lock in parallel with a rollback case, producing its expected contention exception; the test collection was isolated and all eight final tests passed without relaxing validation or timeout rules. Original failed TRX is retained.

## Targeted implementation corrections

- Signup session failure now returns explicit HTTP 201 with accountCreated/requiresLogin; it does not ambiguously report account creation failure. JWT generation occurs before session commit, so issuer failure rolls back session/refresh writes. Actual SQL/provider test confirms account/contact consistency and subsequent successful login.
- Fresh password checks occur inside the coordinator turn; password changes/recovery revoke sessions. Actual SignalR transport is aborted on revocation.
- Injectable TimeProvider defaults to system UTC; expiration tests advance only the in-process test clock. SQL datetime2 session timestamps are explicitly marked UTC, including JWT session-deadline caps.
- Driver eligibility is revalidated after external routing when the protected transaction begins.

## Corrected SQL for renewed approval — NOT EXECUTED

[15-Completion-Vehicles.sql](../Sql/Completion/15-Completion-Vehicles.sql)
SHA256 **5673DE2E7FD56D845669778E2DD2F62B69072F56F5D2227A70A0B0448FE67D40**

Uses separate sp_executesql compilation scopes after introducing columns. Verifies existing owner key, absence of conflicting columns/any rowversion, exact old Pending index and other potentially restrictive unique document indexes. Preserves IsVerified, historical rows, NULL legacy types and unassigned documents; no inferred backfill. Owner FK is WITH CHECK; vehicle-aware Pending uniqueness replaces only the reviewed old key. Metadata permissions remain table-scoped.

[18-Completion-JourneyShare.sql](../Sql/Completion/18-Completion-JourneyShare.sql)
SHA256 **FD0F433FC65795C6E9D417254EA5D0AC85B8E17BA0904E954D76720FF1C5C1F5**

Now extends **dbo.ShareRide**, not a duplicate table. Reuses ShareRideId (int identity), RideShareId/SharedByUserId (nullable int), ShareTokenHash (nullable binary(32)) and nullable datetime2 CreatedAt/ExpiresAt/RevokedAt. Actual table has **0 rows**, PK_ShareRide, and two trusted owner/ride FKs. No pre-existing token-hash unique index was found. Existing compatible RideBooking(BookingId,RideShareId) unique key is verified exactly before adding the composite FK.

Adds only nullable BookingId and IncludeOwnLocation default false, hash uniqueness and the bound-booking constraint/index. Preserves identities and hash/expiry values; never guesses a historical booking. No CREATE JourneyShare or DROP ShareRide. The duplicate prepared entity/mapping was removed; existing ShareRide is reused and new columns remain gated in EF. Share IDs are integers; create returns shareRideId. Anonymous reads revalidate owner/driver or the **original exact booking**, terminal participation, consent and matching own-location tracking under a coordinated transaction. Cancellation/rebooking cannot move an old link onto a new booking. Owner link listings exclude token hashes/secrets.

Dependencies are the existing ShareRide/User/RideShare navigations and prepared sharing service/controller. The unused scaffolded DbContext was not edited. Sharing runtime tests remain NOT RUN until the corrected extension is approved.

## Coordinator findings

Publication/group route preparation, navigation routing and pickup-ETA routing occur outside the protected write phase; snapshots/eligibility are checked again under the coordinator. Verification/document image processing occurs before transaction acquisition, and cleanup after rollback. SignalR dispatch occurs after commit, when SQL releases the transaction-owned application lock. No global transaction retry or isolation-setting change was added.

Measured workload: two separate started rides, 20 frequent synthetic route-linked GPS updates. **722 ms total, p95 96 ms, maximum 411 ms**, all HTTP 200 and correct SQL read-back. Deliberate contention returned HTTP 409 after **5160 ms**; rollback released the lock and next login returned 200. These results support this small local FYP demonstration, not production scalability or absolute deadlock freedom. The initial timing-runner compiler reference error was corrected and the existing fixtures resumed rather than deleted/replaced.

## Remaining boundary

Revised 15/18 require explicit approval; they were not executed. Vehicle/sharing enabled-feature verification and the final combined end-to-end regression remain blocked by that approval. Safety/SOS and issue behavior was preserved; no emergency-service, cloud, SMS, email or Admin functionality was introduced. Main migration and IIS deployment remain out of scope.

Final invariants are saved in tests/.local/auth-final-invariants.json: explicit original-catalog denial/nonadministrator proof; no orphan refresh rows, usable refresh rows on revoked sessions, duplicate unconsumed refresh rows or duplicate active recovery codes; unapproved vehicle/share columns and duplicate JourneyShare table remain absent.

Backup: C:\Users\UC\auth-final-20261128-103019-fyp_Humrah_Test.bak
Private checkpoint: D:\fyp_Humrah\tests\.local\auth-final-20261128-103019
