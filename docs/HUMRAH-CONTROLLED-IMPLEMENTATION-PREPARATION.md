# Controlled saved-record implementation checkpoint

Saved records are prepared in customDbContext only, with JWT-owned CRUD controller, scoped service, typed points, five-stop validation and per-account serialized creation limits. SavedPlaces:Enabled defaults false. Do not enable it or restart a running API with it enabled before approved 08A DDL. Configurable MaximumLocations and MaximumRoutes default to 50, clamped to 1–500. Existing journey records have no saved-record dependency.

Prepared files include Services/SavedPlaces/SavedPlacesService.cs, Controllers/SavedPlacesController.cs, Data/customDbContext.SavedPlaces.cs, Program.cs registration and SavedPlaceTests.cs. No schema execution occurred.

## Operator backup checkpoint

Run only as an authorized provisioning operator. Stop the listener only after tests/Api/Common.ps1 Assert-TestListener verifies its PID and start time. Stop other known test runners and confirm they have exited before capture. Normal humrah_test_user remains without backup/admin permissions.

In SSMS connect as the provisioning operator, inspect SELECT DB_NAME(), ORIGINAL_LOGIN(), IS_SRVROLEMEMBER('sysadmin'), HAS_PERMS_BY_NAME('fyp_Humrah_Test','DATABASE','BACKUP DATABASE'). Select fyp_Humrah_Test explicitly. The following path is an operator-selected NEW destination writable by SQL Server. It must not target an existing backup.

    BACKUP DATABASE [fyp_Humrah_Test]
      TO DISK = N'D:\HumRahTestBackups\approved-pre-savedplaces.bak'
      WITH COPY_ONLY, CHECKSUM;
    RESTORE VERIFYONLY FROM DISK = N'D:\HumRahTestBackups\approved-pre-savedplaces.bak' WITH CHECKSUM;
    RESTORE FILELISTONLY FROM DISK = N'D:\HumRahTestBackups\approved-pre-savedplaces.bak';

Use the returned logical file names for a separately approved restore-drill target. In SSMS Restore Database select a NEW approved catalog name, remap both data and log files to distinct paths, and leave the original catalog untouched. No restore is authorized by this preparation request. After approved restore, run DBCC CHECKDB on the drill catalog, compare schema and row counts, validate constraints, check orphan document associations and confirm the application login still cannot open the original catalog.

While all test writers are stopped, archive D:\fyp_Humrah\tests\.local\PrivateUploads to a NEW archive, with a SHA256 manifest of every relative path. Preserve repository files including uncommitted source, SQL scripts and exact Git HEAD/status in the same checkpoint. Include ignored runtime configuration securely, never in Git or public reports. DPAPI encrypted connection is tied to its Windows identity. Store source/config/uploads archives and database backup together with access restricted to the operator. Preserve post-change backups before any rollback. Database restore alone does not restore private files.

## Lock correction proposal

Existing Group->Ride operations coexist with mode User->Ride reads and start Ride->User writes. With RCSI off this remains a possible deadlock. Introduce a shared participant gate before ride acquisition across all affected writers, sorted account IDs, and retain Group-before-Ride ordering. Discover candidate IDs without holding conflicting write locks, acquire gates, then revalidate participant membership, ride version, booking state and vehicle availability. Retry discovery if the set changed. Notifications remain in the business transaction and hints follow commit. Do not alter one method independently.

Prepared stress scenarios must synchronize mode/start, publication/deactivation, two last-vehicle removals, document replacement/acceptance and group member removal/acceptance. Assert no 500, inspect deadlock victim retries, and query final account/ride/booking/vehicle/notification invariants. Actual new stress execution is pending correction implementation; prior successful mode race does not establish deadlock freedom.

## EF connection settings

A previous read-only probe used System.Data.SqlClient. That result is insufficient for actual EF provider approval. Actual Microsoft.Data.SqlClient connection inspection remains NOT RUN in this checkpoint. Required properties are ANSI_NULLS, ANSI_PADDING, ANSI_WARNINGS, ARITHABORT, CONCAT_NULL_YIELDS_NULL, QUOTED_IDENTIFIER and NUMERIC_ROUNDABORT. Capture them from customDbContext.Database.GetDbConnection() in Testing, checking catalog and original access first. Run indexed computed-column write/rollback tests only after approved schema and with test fixtures.

## Driver preferences

The allowlisted profile codes are DRIVER_MUSIC_ALLOWED and DRIVER_PETS_ALLOWED. Proposed Boolean true means allowed, false means not allowed; missing selection is nullable, not implied permission. Existing profile storage supports Boolean definitions. Profile choices do not automatically become JourneyPreference compromise settings. Strict/flexible matching still depends on explicit per-journey values and AllowCompromise. Final seed 05 rejects conflicting metadata. No new matching behavior or reference rows were introduced.

## Approval gate

08A remains an independent proposal with coordinate and JSON ARRAY constraints. Strict point validation and five-stop limits are enforced by the prepared DTO/service. New tables and approved backup/restoration checkpoint are required before HTTP SQL persistence tests can run. Metadata definition comparators, runtime provider evidence and actual restore drill remain open. Authentication and multi-vehicle work remain gated.
## Prepared post-DDL HTTP test

tests/Api/SavedPlaces-AfterSchemaApproval.ps1 checks explicit schema approval, listener and SQL isolation before any fixture writes. It covers both collections, create/read-back, unauthorized owner access, update, deletion and SQL read-after-delete. It remains NOT RUN pending DDL and opt-in activation. Concurrent count-limit and malformed payload matrix still need expansion before claiming the module verified.

## SSMS restore command template

After independent target approval and RESTORE FILELISTONLY output, substitute the actual logical file names and NEW target/data paths:

    RESTORE DATABASE [APPROVED_NEW_DRILL_CATALOG]
    FROM DISK = N'D:\HumRahTestBackups\approved-pre-savedplaces.bak'
    WITH MOVE N'ACTUAL_LOGICAL_DATA' TO N'APPROVED_NEW_DATA_PATH',
         MOVE N'ACTUAL_LOGICAL_LOG' TO N'APPROVED_NEW_LOG_PATH',
         CHECKSUM, RECOVERY;

Run DBCC CHECKDB on only that approved drill target. Compare FK trust/index definitions and private document file hashes against the checkpoint. Record the source snapshot HEAD plus uncommitted archive and upload manifest before any restore. This is a command template awaiting operator-specific names and approval, not authorization to execute it.
## Executed build and provider evidence

Release build and three saved-stop validation tests passed. The actual EF provider read-only test passed once and verified the restricted test catalog and non-null session settings. Its normal-verbosity output did not retain the seven values. Two detailed-output retries failed during SQL post-login with a bounded connection timeout. Exact observed settings therefore remain BLOCKED pending a successful detailed capture. Earlier legacy-provider values must not substitute for this evidence.

The generated stage verification SQL still checks object presence and emits definitions. It does not yet implement exact automated type/default/FK/filter equivalence for all six requested stages. That review remains REVISE and must be completed before schema execution approval. The backup and private-file restore drill is also pending. No HTTP persistence test was executed against missing saved tables.
