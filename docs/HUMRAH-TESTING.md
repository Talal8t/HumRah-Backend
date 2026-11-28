# HumRah automated testing setup

Lecture 60 prepares the isolated test environment. Registration and other feature tests belong to later lectures. The API project is `fyp_Humrah/fyp_Humrah.csproj`; the external xUnit project is `tests/HumRah.Tests/HumRah.Tests.csproj`.

## Database preparation and approval

1. On the intended instance, have the database owner confirm whether `fyp_Humrah_Test` already exists. If it exists, review it in place. After approval, run `tests/Sql/00-Create-TestDatabase.sql` using the schema owner's connection.
2. In SSMS, generate **schema only** from `fyp_Humrah`. Include keys, indexes, checks, defaults, triggers and required programmable objects. Remove source database creation, source `USE` statements, file paths, login definitions and grants. Review the resulting script with an explicit `fyp_Humrah_Test` target guard before applying it. Use SQL metadata from the actual instance to reconcile EF mappings. Application rows, credentials, GPS records, messages and uploads are excluded from the export.
3. Compare the resulting catalog using `tests/Sql/01-Inspect-TestSchema.sql`. Check Lecture 49 navigation state, Lecture 52 notification deduplication and the group uniqueness indexes. If an approved index is missing, adapt the prepared script to the test catalog and review it before execution. Existing scripts under `Database/` may name the original database. Seed only required reference entries with reviewed synthetic or catalog values.
4. Provision a separate login mapped only to `fyp_Humrah_Test`. Grant only needed application DML permissions. Keep schema ownership separate. Verify the intended instance and absence of access to the original catalog using the restricted principal. Provide its connection as a session-only environment variable through a secure local entry mechanism. Include a connection timeout of 1–15 seconds.

The read-only source catalog inspection confirmed **29 tables, 57 foreign keys, 8 CHECK constraints and 11 defaults**, with no user triggers, views, procedures or functions visible. `RideNavigationState` exists in the source catalog. One of four proposed notification/group unique index names was visible. The application principal could not see a test catalog ID. No test-side parity or login isolation has been demonstrated. Obtain a reviewed schema-only export before provisioning and avoid EF `EnsureCreated`.

## Start and verify after approval

Use a disposable PowerShell session from the repository root. Supply `HUMRAH_TEST_CONNECTION` securely in that session. Its target is `fyp_Humrah_Test` on the approved instance.

```powershell
.\tests\Api\Start-TestApi.ps1 -IsolationVerified
```

The launcher generates a random test key in memory and sets `Jwt__Key`, `Jwt__Issuer` and `Jwt__Audience`. Issuer and audience are both `HumRah.Testing`. Both registered contexts use `ConnectionStrings__DefaultConnection`. The test-only guard checks the connection, actual catalog and restricted login, checks that essential tables exist, compares the resolved contexts, and binds Kestrel to `127.0.0.1:5285`. Private files use `tests/.local/PrivateUploads`. The notification worker uses the same guarded application context. Testing sets a loopback HTTP exception and keeps the existing production HTTPS behavior.

`MapTiles:DatabasePath` and `LocationSearch:DatabasePath` refer to existing files and both services open them in SQLite read-only mode. `OSRM:BaseUrl` is configured locally and its route adapter performs HTTP GETs. Runtime reachability is pending. No map data generation is part of verification.

In a second PowerShell session, run only the infrastructure checks.

```powershell
.\tests\Api\Verify-Setup.ps1 -IsolationVerified
dotnet test .\tests\HumRah.Tests\HumRah.Tests.csproj --filter FullyQualifiedName~Infrastructure.SetupTests
```

The API helper verifies the process marker, PID and listener, and refuses redirects, proxies, cookies and normalized paths outside `/api/`. Setup sends an anonymous GET to `/api/auth/me` and expects 401. The xUnit check verifies test discovery only. Save sanitized results using [the setup report template](../tests/Reports/Setup-Report-Template.md). Stop the launcher with Ctrl+C. No signup, login or data-changing API request belongs to this lecture.

## Current evidence

| Check | Status | Evidence |
|---|---|---|
| Branch, SDK and cached dependencies | PASS | `main`; .NET 10 SDK and pinned xUnit packages are installed locally. |
| Source database metadata | PASS | Read-only catalog query against `fyp_Humrah`. |
| SQLite sharing suitability | PASS | Both source services open SQLite read-only and both configured files exist. |
| Dedicated schema, seed and restricted principal | BLOCKED | Database-owner approval, reviewed schema export and test-only principal required. |
| Restore/build, test PID, JWT and storage runtime checks, 401 and xUnit setup check | NOT RUN | Deferred until isolation is authorized and provisioned. |
| Functional feature tests | NOT RUN | Begin with Lecture 61 after setup is verified. |
