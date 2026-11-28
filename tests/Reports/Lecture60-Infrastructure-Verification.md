# Lecture 60 infrastructure verification

Verified on 2026-11-27 on the local Windows host, branch `main`.

| Check | Result | Evidence |
| --- | --- | --- |
| SQL provisioning | PASS | Created `fyp_Humrah_Test` with source collation SQL_Latin1_General_CP1_CI_AS and compatibility level 170. Applied the reviewed schema-only export inside the test catalog. |
| Schema parity | PASS | Read-only re-export yielded zero normalized DDL differences. Both catalogs had 29 tables, 303 columns, 49 indexes, 57 foreign keys, 8 CHECK constraints, 11 defaults, 34 identity columns and 3 rowversion columns. The comparison includes PKs, composite FKs, index definitions and Identity table mappings in the exported definitions. |
| Reference data and isolation | PASS | Seeded 3 global preference definitions. All other test tables had zero rows at provisioning verification. No original catalog writes were issued. |
| SQL principal | PASS | `humrah_test_user` had test dbo DML grants, no sysadmin or db_owner membership, and no database ALTER permission. HAS_DBACCESS returned 0 for the original catalog. A direct catalog switch was denied with SQL error 916. |
| Both EF Core contexts | PASS | Startup guard opened separate Identity and application EF SQL sessions and checked test catalog, login and original catalog access before publishing listener evidence. |
| JWT and uploads | PASS | Testing launcher generated an in-process signing key with Testing issuer and audience. Startup created isolated private upload directories under `tests/.local`. SQL connection is encrypted at rest with Windows DPAPI. |
| Test API | PASS | Listening on http://127.0.0.1:5285 in Testing. |
| Setup PowerShell | PASS | `Verify-Setup.ps1 -IsolationVerified` exited 0 and reported two PASS checks, including 401 for protected GET without JWT. |
| Backend build | PASS | `dotnet build fyp_Humrah/fyp_Humrah.csproj --no-restore --nologo` exited 0. The recompilation during API startup reported existing warnings CS1030 and CS8629. |
| xUnit discovery and setup | PASS | One test discovered. The setup filter passed 1 of 1 with 0 failed and 0 skipped. |
| OSRM | PASS | Local driving route request returned code Ok and positive distance. |
| SQLite | PASS | Opened both shared files read-only with query_only enabled. Queried the MBTiles tiles view and the Locations and LocationSearch tables successfully. |
| Outstanding failures or blockers | None | Final infrastructure checks completed. |
| Registration and functional feature tests | NOT RUN | Outside the approved verification scope. |

## Recovered verification errors

- ERROR: Installed SMO runtime could not load its dependencies. The export was regenerated from SQL Server catalog metadata and independently replayed and compared.
- ERROR: Initial provisioning catalog selection and test-login credential verification failed. Explicit catalog switching and a test-only credential rotation recovered provisioning.
- ERROR: Initial API guard compared connection string representations and refused startup. The guard now verifies the target and opens both SQL sessions to validate actual isolation.
- FAIL: The first original-catalog probe used a connection builder override that did not establish its target. The corrected probe verified the starting test catalog before calling ChangeDatabase. SQL Server denied the switch.
- ERROR: Python was unavailable. SQLite verification passed using Node's SQLite reader.
