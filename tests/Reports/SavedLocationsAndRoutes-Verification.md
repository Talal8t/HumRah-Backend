# Saved locations and routes verification

Executed on main against fyp_Humrah_Test only. The approved 08A transaction completed successfully. No other DDL, seed or backfill was executed.

## Backup and preservation

Backup C:\Users\UC\fyp_Humrah_Test.bak passed RESTORE HEADERONLY identity review and RESTORE VERIFYONLY. It is a full backup of fyp_Humrah_Test. Backup checksums are absent; VERIFYONLY succeeded without checksum evidence.

Source (including uncommitted project/tests/docs), SQL, private uploads archive and SHA256 upload manifest were preserved under:
D:\fyp_Humrah\tests\.local\08A-checkpoint-20261128-081554

The checkpoint contains source.zip, uploads.zip, uploads-manifest.csv, Git HEAD/status, before/after inventories, exported column metadata and the exact executed SQL. Existing ignored DPAPI connection remains in tests/.local, associated with the current Windows user. A full restoration drill was deferred under the user's explicit approval.

## Executed SQL and schema

SHA256 of the unchanged repository 08A proposal:
308C0D28CA19783041E2471DDDDF1E5E79F4AB68F537111CE2CD3F9C8A75BE07

Only the in-memory approval declaration was changed from 0 to 1 for execution. The exact executed SQL is in the checkpoint. Created only SavedLocation and SavedRoute and their approved PKs, owner FKs, defaults, coordinate/JSON checks and user indexes.

Automated metadata checks verified the full column names/order, SQL types, precision, scale, length, nullability and identity flags. Defaults matched SYSUTCDATETIME and N'[]'. The owner FKs were trusted and enabled, referenced User.UserId, and had no cascading delete. PK and index columns/order matched the proposal. CHECK definitions were read and reviewed against the approved bounds and JSON ARRAY/size constraint.

Existing object IDs and names were retained. Timestamp comparison found only dbo.User's modify_date changed, consistent with adding the approved referencing foreign keys. No User column or business data migration was issued. No other existing object timestamp changed.

## Application

Prepared CRUD controllers and customDbContext mappings are enabled only by Testing process environment. SavedPlaces:Enabled remains absent/false in main configuration. Test record limits were two for each collection; normal defaults are 50 and configurable up to 500.

Location input uses label, address, latitude and longitude. Route input uses routeName, origin, destination, originLatitude, originLongitude, destinationLatitude, destinationLongitude and typed stopovers. Each stop has locationName, latitude and longitude. Route output returns a stopovers array, not raw JSON. POST returns 201, PUT 200, DELETE 204, foreign resources 404, invalid input 400, count limit 409 and anonymous access 401.

An implementation defect allowed missing non-nullable coordinate inputs to default to zero. Added JsonRequired attributes so missing coordinates return 400. Existing typed validation covers finite decimal bounds and five ordered stops. Application files include SavedPlacesController.cs, SavedPlacesService.cs, customDbContext.SavedPlaces.cs, customDbContext.cs and Program.cs. No unused scaffold context changes.

## Results

| Check | Result |
| --- | --- |
| Backup identity and readability | PASS; no checksums present |
| Approved hash, target and additive schema execution | PASS |
| Schema column/default/FK/index/check review | PASS |
| Saved-place validation unit tests | 3 PASS |
| Expanded HTTP matrix | 41 PASS, 0 FAIL |
| Restart with fresh login, both saved record types | PASS |
| Actual EF provider session probe | 1 PASS |
| Existing ride publication/trip planning without saved records | NOT RUN in this stage |

Actual Microsoft.Data.SqlClient session values through EF: ANSI_NULLS=1, ANSI_PADDING=1, ANSI_WARNINGS=1, ARITHABORT=0, CONCAT_NULL_YIELDS_NULL=1, QUOTED_IDENTIFIER=1, NUMERIC_ROUNDABORT=0. No server setting was changed.

The HTTP matrix covered both modes, CRUD SQL read-back, anonymous and foreign access, missing/invalid coordinates, empty/oversized labels, malformed stopovers, zero/one/five/six stops, ordered responses, and final-slot concurrent creates. Each two-request race returned 201 and 409; SQL showed exactly two owned records. Delete persistence and absence of new ride/request/booking commitments passed. Authentication and profile smoke checks passed. Saved records survived a Testing restart with a fresh login and unchanged account ID.

Additional oversized address/origin boundary permutations and direct seat-side-effect read-back were not separately exercised. Existing publishing/trip-planning code was not changed or rerun. These coverage limits remain explicit.

[Expanded HTTP CSV](SavedPlaces-20261128-081833.csv). Tests were tests/Api/SavedPlaces-Expanded.ps1 and the targeted SavedPlaceTests/ProviderTests filters. A date parsing issue in the inventory comparison was corrected to en-GB; comparison then identified the expected User parent timestamp change.

No main database migration, commits or pushes. Authentication sessions, recovery, vehicles, seeds, messaging and booking/group indexes were untouched. Saved Places is active only in the isolated Testing process.

## Targeted boundary follow-up
Eleven additional checks passed for exact address/origin/destination bounds, trip-plan independence and survival after saved-record deletion, and no RideSeat creation. See DriverPreferences-DatabaseIntegrity-Batch.md. Published ride survival after deleting saved records remains unexecuted.

Final independent follow-up PASS: a published ride survived deleting both a saved location and a saved route, retained Scheduled state and remained readable by its owner. The earlier unexecuted note is superseded by ModeStress-20261128-082654.csv.
