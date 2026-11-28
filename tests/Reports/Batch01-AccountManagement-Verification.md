# HumRah Batch 1 — Account management verification

Executed against the loopback Testing API on port 5285 with synthetic fixtures in fyp_Humrah_Test. Branch main, base revision ed98e0dd4aa47c215962a5526af4479af2ca8701. Verification date 2026-11-27. Final listener PID 23996. The original catalog was inaccessible to the restricted principal according to HAS_DBACCESS. Setup smoke tests confirmed the loopback process identity and HTTP 401 for anonymous access.

## Final results

| Feature | Executed | PASS | FAIL | ERROR | BLOCKED | N/A |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| [Registration](Batch01-Registration-Verification.md) | 26 | 26 | 0 | 0 | 0 | 2 |
| [Login](Batch01-Login-Verification.md) | 14 | 14 | 0 | 0 | 0 | 1 |
| [JWT and session](Batch01-JWT-Verification.md) | 14 | 14 | 0 | 0 | 0 | 0 |
| [Profile](Batch01-Profile-Verification.md) | 38 | 38 | 0 | 0 | 1 | 0 |
| [Emergency contacts](Batch01-Contacts-Verification.md) | 13 | 13 | 0 | 0 | 0 | 1 |
| [Rider and Driver modes](Batch01-Modes-Verification.md) | 9 | 9 | 0 | 0 | 3 | 0 |
| **Total** | **114** | **114** | **0** | **0** | **4** | **4** |

Executed means a final matrix scenario was exercised. Blocked and N/A rows are additional to that count. The 17 registration unit tests passed separately. The two SQL-backed xUnit tests for password hashing and rollback also passed and are included in registration scenarios R21 and R26. The supplemental contact rerun passed 13 applicable scenarios. Baseline and supplemental executions are kept as evidence and are excluded from the final matrix count.

## Original failures, fixes and regression

| Area | Original evidence and cause | Applied fix and final evidence |
| --- | --- | --- |
| Profile input bounds | Oversized gender returned 500 because DTO validation allowed values larger than the mapped column. | Aligned gender and profile email DTO bounds with SQL column sizes. Oversized inputs returned 400 with the original row preserved. |
| Phone identity | Profile changes saved local-format numbers, signup/login used canonical numbers, and duplicate checks compared raw strings. The duplicate update returned 204, and the updated phone could not log in. | Applied the existing signup normalizer to profile phone writes. Profile and signup detect both stored formats. Login supports legacy local rows when no canonical match exists. Canonical updates log in successfully and duplicates return 409. No data migration. |
| JWT subject | Signed tokens with missing, nonnumeric or nonexistent subjects returned 200. Bearer validation verified the token envelope and /me returned its subject without checking the user. | Authentication now requires a positive integer subject belonging to a database user. All three cases return 401. Correctly signed wrong issuer, wrong audience and expired JWTs also return 401. The previous key's JWT fails after restart, and a fresh JWT succeeds. |
| Contact concurrency | Count/duplicate/primary reads were separate from competing writes. Between three and five of eight requests claimed one remaining slot in reproduced runs. A concurrent primary update left multiple primary rows. | EF Core transactions now take the same owner-row lock for all contact mutations. Final and supplemental runs each produced one 201, seven 409s, a maximum of three contacts and exactly one primary. |

The first contact run also had a test fixture array-unwrapping error. It was corrected before the actual contact baseline. An initial full managed launch could not bind the optional feature list; the launcher now omits that argument when running all features.

## Commands and database evidence

- Backend build `dotnet build fyp_Humrah/fyp_Humrah.csproj --no-restore --nologo` exited 0.
- `dotnet test tests/HumRah.Tests/HumRah.Tests.csproj --no-restore --filter FullyQualifiedName~Authentication.SignupBusinessLogicTests` passed 17, failed 0, skipped 0. The existing registration runner invoked two additional targeted xUnit tests, both PASS.
- `tests/Api/Run-Batch01WithTestApi.ps1 -IsolationVerified` passed the final applicable account matrix. The launcher kept signing material in process memory and restarted the verified Testing API to check key rotation.
- `tests/Api/01-Registration.ps1 -IsolationVerified` exited 0 before and after implementation. `tests/Api/Batch01-AccountManagement.ps1 -IsolationVerified -Only Contacts` repeated the corrected contact race.
- SQL read-back verified identity, contact, preference, profile and lockout state. Guarded SQL fixture writes affected only newly created test accounts and one verified test vehicle. The dedicated catalog ended with 115 synthetic users and 149 contact rows including retained prior and baseline fixtures. No fixture cleanup, source database changes or schema changes were performed.

## Remaining gaps

- No mode-switch endpoint or server-side active-ride switching restriction. Direct Driver eligibility was verified with a controlled fixture. Persistent switching, switching with an active ride and switching a verified account were blocked.
- The test reference catalog lacks driver preference definitions. A non-empty Driver preference save remains blocked, although the endpoint's read, empty save and invalid input were verified.
- Emergency-contact phone values have required/length validation but no nonblank format rule. The profile cap is enforced for contact mutations. Signup still has its separate contact validation.
- No inactive-account state, refresh token or server-side session revocation was added. Existing Identity lockout was verified.

## Modified files

- Backend: Program.cs, DTOs/Profile/UpdatePersonalInfoDto.cs, DTOs/Profile/UpdateEmailDto.cs, Services/Authentication/Login/LoginService.cs, Services/Authentication/Signup/SignupService.cs and Services/UserManagement/Profile/ProfileService.cs under the fyp_Humrah project.
- Tests: tests/Api/Start-TestApi.ps1, new tests/Api/Run-Batch01WithTestApi.ps1 and new tests/Api/Batch01-AccountManagement.ps1. Reused Lecture 60 setup and Lecture 61 fixture and xUnit helpers.
- Reports: individual feature reports, this consolidated report and sanitized per-run CSVs.

[Profile and login baseline](Batch01-20261127-170803-631.csv) · [Signed JWT baseline](Batch01-20261127-170918-344.csv) · [Contact race baseline](Batch01-20261127-171102-563.csv) · [Final account suite](Batch01-20261127-171308-735.csv) · [Supplemental contact regression](Batch01-20261127-171407-796.csv) · [Final registration CSV](Lecture61-9f7515df62504a10a24329e7c80746af.csv).

Batch 2 was not started. No commits or pushes were made.
