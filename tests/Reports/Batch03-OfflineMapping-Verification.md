# Batch 03 — Offline mapping

**Stopped at user request.** The table reflects the last completed expanded HTTP run. The final rerun was terminated before it produced a CSV. The subsequent preference concurrency fix and corrected search assertion were saved, with live regression still unverified. Release xUnit passed 33 after the last code change. The linked Batch 1 CSVs predate the last preference fix.

Last completed live execution on main, using the verified Testing API and restricted fyp_Humrah_Test catalog. Executed live scenarios: **52**.

| Feature | PASS | FAIL | ERROR | BLOCKED | N/A |
| --- | ---: | ---: | ---: | ---: | ---: |
| [Tiles](Batch03-Tiles-Verification.md) | 18 | 0 | 0 | 0 | 0 |
| [Locations](Batch03-Locations-Verification.md) | 22 | 1 | 0 | 0 | 1 |
| [OSRM](Batch03-OSRM-Verification.md) | 11 | 0 | 0 | 0 | 0 |
| [Geospatial](Batch03-Geospatial-Verification.md) | 0 | 0 | 0 | 0 | 0 |
| **Total** | 51 | 1 | 0 | 0 | 1 |

**Fixes.** Replaced hardcoded map asset hosts with same-origin paths. Tile responses now advertise gzip according to the actual bytes. Local OSRM and SQLite were used, and isolated doubles exercised dependency failures without stopping any shared service. Device rendering and browser traffic capture were not run.

## Automated evidence

- Live runner: tests/Api/Batch02-03-Verification.ps1 -IsolationVerified. [Last completed CSV](Batch02-03-20261127-173204-419.csv).
- Release xUnit filter Batch03, Batch02PrivateStorageTests and SignupBusinessLogicTests passed 33 tests (16 new coverage cases and 17 signup regression cases).
- Earlier HTTP Batch 1 regression: 114 PASS, 0 FAIL, 0 ERROR, 4 BLOCKED and 4 N/A. [Account CSV](Batch01-20261127-172835-089.csv) · [Registration CSV](Lecture61-06af3b53ee24407b8ca680453231eabe.csv).
- [Initial combined baseline](Batch02-03-20261127-172042-750.csv) · [Duplicate registration rollback baseline](Batch02-03-20261127-172321-246.csv). The first multipart baseline mislabeled valid PNG bytes as GIF and contaminated later preconditions; the corrected fixture sent actual GIF bytes. The same-origin failure and duplicate-registration 500 were independently recorded. The identical-endpoint expectation was corrected to the route contract of 200 with zero straight-line distance. The path-boundary xUnit baseline failed and passed after the guard was added.

## Modified files

TilesController.cs, the map index and humrah-light.json in the backend; Batch03MappingTests.cs, Batch03TileTests.cs and the shared Batch02-03 PowerShell runner and evidence reports.

## Isolation and pending work

Original database and schema untouched. Synthetic test fixtures retained. No commits or pushes. Tests stopped before ride publishing, rider trip planning and route matching integration.

[Deferred account contracts](Batch02-DeferredAccountContracts.md) · [Proposed driver reference seed](../Sql/05-ProposedDriverPreferenceSeed.sql).

## Targeted follow-up

The corrected literal-token location search assertion passed with HTTP 200 and equal result IDs. The earlier table remains historical. [Batch 04 evidence](Batch04-20261128-022048.csv).
