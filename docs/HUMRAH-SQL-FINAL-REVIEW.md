# Final SQL review

Review date 2026-11-28. Work is on main. No mutating SQL, seed, backfill or restore was executed.

## Independent approval stages

| Stage | Script | Dependencies | Classification |
| --- | --- | --- | --- |
| Saved locations/routes | 08A-ProposedSavedLocationsAndRoutes.sql | Existing User PK; consistent backup | READY FOR APPROVAL design, execution BLOCKED by backup checkpoint |
| Sessions/refresh | 08B-ProposedAuthSessions.sql | User PK; session cutover and revocation implementation | REVISE until transaction and hub cutover tests exist |
| Recovery | 08C-ProposedPasswordRecovery.sql | Sessions and Identity atomic reset | REVISE until credential and attempt policy implementation |
| Vehicle/documents | 09A-ProposedVehicleDocuments.sql | Existing owner unique key; legacy review; coordinated locking | BLOCKED by concurrency and vehicle category policy |
| Message client UUID | 09B-ProposedMessageClientId.sql | Legacy nullable UUID, atomic client cutover | READY FOR APPROVAL design, execution BLOCKED by backup |
| Message index | 11A-ProposedMessageIdempotencyIndex.sql | 09B; duplicate preflight | READY FOR APPROVAL design, execution BLOCKED by backup |
| Preference key | 11B-ProposedPreferenceCodeIndex.sql | Read-only duplicate preflight | READY FOR APPROVAL design, execution BLOCKED by backup |
| Driver seed | 05 | Confirm Boolean defaults and labels | REVISE |
| Booking/group keys | 06/07 | Exact duplicate and existing-key review | REVISE pending independent filter compilation/metadata comparator |
| Registration document backfill | 10 with 10A preview | 09A and preserved association audit | REVISE until candidate preview reviewed |

08, 09 and 11 combined originals now throw immediately as superseded. Do not approve both combined and split scripts. Each split script has its own transaction and test-only default-deny approval guard. All filtered-index creation scripts include ANSI_NULLS, ANSI_PADDING, ANSI_WARNINGS, ARITHABORT, CONCAT_NULL_YIELDS_NULL and QUOTED_IDENTIFIER ON, NUMERIC_ROUNDABORT OFF.

## Verified compatibility and dependencies

Read-only connection succeeded on retry. SQL major version 17, compatibility 170, RCSI OFF. ISJSON(N'[]', ARRAY) returned 1, so retain ARRAY on this target. If deploying to an older engine, use ISJSON plus a trimmed leading '[' check as defense in depth and enforce array shape strictly in C#. That fallback is not applied to this proposal.

The application connection reported ANSI_NULLS/ANSI_WARNINGS/QUOTED_IDENTIFIER ON, ARITHABORT OFF, NUMERIC_ROUNDABORT OFF. Index deployment explicitly sets required options. Runtime writes to indexed computed columns require testing using the actual Microsoft.Data.SqlClient provider; the review probe used legacy System.Data.SqlClient and does not establish the EF provider's complete session settings.

Data/customDbContext.cs:691 maps existing UQ_Vehicle_VehicleId_UserId. Live metadata confirmed VehicleId then UserId, unique. 09A reuses this key and does not add UQ_Vehicle_Id_User. Program.cs:59 registers HumrahIdentityDbContext and :237 registers customDbContext. Models/fyp_HumrahContext.cs is an unregistered scaffold, so leave it alone. Add new saved/vehicle/message mappings to customDbContext; auth/recovery transaction entities belong to the Identity context or a deliberately enlisted shared transaction. Avoid full rescaffolding.

RideLifecycleService.cs:1018 changes the accepted request to Cancelled with booking cancellation. This frees the active Pending/Accepted key for new request rows while preserving old booking/request IDs. GroupService.cs:268 expires old pending invitations before reinvitation. :335 reads the existing membership row and :343 reactivates it. A group/user unique key preserves this behavior. Route stops use sequential order. Seat release clears booking associations, not seat identities. A unique ride/seat number therefore preserves whole-ride policy and history. Verify duplicate-key HTTP handling in every affected writer after approved DDL.

DriverVerificationService sets VEHICLE_REGISTRATION.DocumentNumber from submitted RegistrationNumber. Existing computed normalization uses CONVERT(nvarchar(30),UPPER(REPLACE(REPLACE(LTRIM(RTRIM(...)),'-',''),' ',''))). 10A previews unique, missing and ambiguous registration candidates without exposing document paths. Photographs remain unassociated. Execute neither preview-dependent backfill nor type inference automatically.

## Outstanding verification limitations

Stage-specific Verify files fail closed for unknown original-catalog access, missing tables, missing constraints, disabled indexes and untrusted constraints, and emit full column/default/check/index metadata. They are not yet complete automated definition comparators for every column/key/filter expression. Metadata output requires comparison with the approved script. Consequently the overall bundle remains REVISE. Existing name alone never proves equivalence.

09A vehicle CHECK permits active with neither timestamp, inactive with DeactivatedAt, and removed only inactive with DeletedAt >= DeactivatedAt. Legacy rows default active and keep NULL type and unlinked documents. New application writes must require type and vehicle-specific document ID. Previously removed owned registrations need an explicit restore/re-registration endpoint using the existing row and full validation. Replacement registration must validate personal eligibility independently of aggregate DriverVerified. No such business logic was changed here.

## Required backup checkpoint

The normal login lacks BACKUP DATABASE and remains restricted. An authorized provisioning operator needs BACKUP DATABASE permissions (db_backupoperator or appropriate owner/admin) and a service-writable backup directory. Restore into a separate approved target requires CREATE DATABASE and applicable ALTER/restore authority, with exclusive target access. Do not grant these to humrah_test_user.

In SSMS connect as that operator, verify DB_NAME and selected database fyp_Humrah_Test, Tasks > Back Up > Full, enable checksum, use a new backup filename, retain copy-only backup where applicable, then verify the backup and perform an approved isolated restore drill. Stop only the test API for a consistent private-file snapshot. Archive tests/.local/PrivateUploads with its directory structure and hash manifest, the schema scripts, exact source revision plus uncommitted source snapshot, runtime configuration without exposed secrets, and DPAPI credential custody instructions. A database restore alone cannot restore uploads. Preserve pre- and post-change backups and obtain explicit approval for any target overwrite. Original catalog is excluded.

## Concurrency and security gate

Reuse AccountWriteLock behind a common participant gate before acquiring conflicting ride locks. Discover group, ride and participant IDs, acquire group and sorted account gates consistently, then lock/revalidate ride, booking, vehicle and document state. Discovery must be repeated if membership or participants changed. Existing User->Ride reads and Ride->User start create a potential cycle with RCSI OFF. Do not reverse one method alone or enable RCSI. Stress mode/start, removal/publication, last-two-vehicle removal, document/acceptance and membership/acceptance with invariant read-back and deadlock capture.

Generate refresh/recovery secrets from at least 32 random bytes; hash only. Weak/reset failure must not consume recovery credential. Successful password/reset revokes all sessions and active private sockets. Maintain integer sub and atomic signup plus contacts/session/refresh. Nullable client UUID is legacy-only; new sends require UUID. After terminal state, an authorized identical retry may return the committed message before send-state rejection, after verifying participation, booking and content. Conflicting reuse returns 409, creates no notice and emits no extra event.

## Regression and migration

Run the existing impact-review matrix plus split-stage tests. Saved records need five-stop array validation and count-limit races without requiring them for publishing. Confirm legacy malformed contact corrections and deletion from more than three contacts; current add rejects overflow while edit/delete remain available. C# Trim handles more Unicode whitespace than SQL TRIM; the SQL aggregate is approximate and must not be called an exact normalizer. Do not rewrite records automatically.

The Driver profile music/pets allowlist is not automatically a strict journey preference agreement. NULL/default choices and flexible matching need explicit contract tests. Seed now throws on conflicting metadata rather than skipping it, and serialized existence checks preserve idempotency.

No release verification, IIS deployment, commits or pushes.
