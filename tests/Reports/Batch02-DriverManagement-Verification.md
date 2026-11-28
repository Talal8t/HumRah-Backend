# Batch 02 — Driver management

**Stopped at user request.** The table reflects the last completed expanded HTTP run. The final rerun was terminated before it produced a CSV. The subsequent preference concurrency fix and corrected search assertion were saved, with live regression still unverified. Release xUnit passed 33 after the last code change. The linked Batch 1 CSVs predate the last preference fix.

Last completed live execution on main, using the verified Testing API and restricted fyp_Humrah_Test catalog. Executed live scenarios: **51**.

| Feature | PASS | FAIL | ERROR | BLOCKED | N/A |
| --- | ---: | ---: | ---: | ---: | ---: |
| [Verification](Batch02-Verification-Verification.md) | 25 | 0 | 0 | 0 | 0 |
| [Vehicles](Batch02-Vehicles-Verification.md) | 10 | 0 | 0 | 0 | 1 |
| [Documents](Batch02-Documents-Verification.md) | 7 | 0 | 0 | 0 | 0 |
| [Preferences](Batch02-Preferences-Verification.md) | 8 | 1 | 0 | 1 | 0 |
| **Total** | 50 | 1 | 0 | 1 | 1 |

**Fixes.** Duplicate registration now returns 409 while retaining rollback and file cleanup. Verification rejects a separator-only registration and enforces the existing vehicle capacity range of 1–20. Private document reads now enforce the existing GUID filename boundary. No government verification was introduced. Batch 1 policy proposals and the unapplied seed are linked below.

## Automated evidence

- Live runner: tests/Api/Batch02-03-Verification.ps1 -IsolationVerified. [Last completed CSV](Batch02-03-20261127-173204-419.csv).
- Release xUnit filter Batch03, Batch02PrivateStorageTests and SignupBusinessLogicTests passed 33 tests (16 new coverage cases and 17 signup regression cases).
- Earlier HTTP Batch 1 regression: 114 PASS, 0 FAIL, 0 ERROR, 4 BLOCKED and 4 N/A. [Account CSV](Batch01-20261127-172835-089.csv) · [Registration CSV](Lecture61-06af3b53ee24407b8ca680453231eabe.csv).
- [Initial combined baseline](Batch02-03-20261127-172042-750.csv) · [Duplicate registration rollback baseline](Batch02-03-20261127-172321-246.csv). The first multipart baseline mislabeled valid PNG bytes as GIF and contaminated later preconditions; the corrected fixture sent actual GIF bytes. The same-origin failure and duplicate-registration 500 were independently recorded. The identical-endpoint expectation was corrected to the route contract of 200 with zero straight-line distance. The path-boundary xUnit baseline failed and passed after the guard was added.

## Modified files

DriverVerificationController.cs, DriverVerificationService.cs and PrivateFileStorageService.cs in the backend; Batch02PrivateStorageTests.cs; the shared Batch02-03 PowerShell runner, seed draft and evidence reports.

## Isolation and pending work

Original database and schema untouched. Synthetic test fixtures retained. No commits or pushes. Tests stopped before ride publishing, rider trip planning and route matching integration.

[Deferred account contracts](Batch02-DeferredAccountContracts.md) · [Proposed driver reference seed](../Sql/05-ProposedDriverPreferenceSeed.sql).

## Targeted follow-up

The preference concurrency regression passed with two HTTP 204 responses and a coherent saved set. The earlier table remains historical. [Batch 04 evidence](Batch04-20261128-022048.csv).
