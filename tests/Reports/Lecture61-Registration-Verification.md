# Lecture 61 registration verification

**Final result: 26 PASS, 0 FAIL, 0 ERROR, 0 BLOCKED, 2 N/A.** All 26 applicable registration scenarios passed. R08 and R20 are N/A because signup generates the username and accepts no username field.

- Branch: main, base commit ed98e0dd4aa47c215962a5526af4479af2ca8701 with local implementation changes.
- Final CSV timestamp: 2026-11-27 17:01:47 UTC.
- Testing API: http://127.0.0.1:5285, final PID 27036. Verify-Setup.ps1 returned PASS for loopback listener identity and HTTP 401 on anonymous GET /api/auth/me.
- SQL: fyp_Humrah_Test with humrah_test_user. DB_NAME(), ORIGINAL_LOGIN(), non-admin role and HAS_DBACCESS=0 for fyp_Humrah checked before fixture writes. No original database or schema writes were issued.
- [Pinned request, response and persistence contract](Lecture61-Registration-Contract.md).

## Final scenario evidence

DB=True means the persistence assertions for that attempt passed. Successful attempts checked the returned user ID, one matching SQL user, identifier normalization, confirmation flags, driver/mode defaults and linked contact values and flags. Rejected attempts checked unchanged user and contact counts and, where applicable, the targeted user snapshot. HTTP statuses are in attempt order.

| Scenario | Result | Expected | Actual |
| --- | --- | --- | --- |
| R01 Email-only signup | PASS | 200 | 200 (DB=True) |
| R02 Phone-only signup | PASS | 200 | 200 (DB=True) |
| R03 Both contacts | PASS | 200 | 200 (DB=True) |
| R04 No signup identifier | PASS | 400 | 400 (DB=True) |
| R05 Malformed email | PASS | 400 | 400 (DB=True) |
| R06 Invalid signup phone | PASS | 400 | 400 (DB=True) |
| R07 Blank name | PASS | 400 | 400 (DB=True) |
| R08 Missing caller username | N/A | Server-generated username | No username request field |
| R09 Password below minimum | PASS | 400 | 400 (DB=True) |
| R10 Missing password | PASS | 400 | 400 (DB=True) |
| R11 Digit, uppercase, lowercase and symbol independently | PASS | 400,400,400,400 | 400 (DB=True); 400 (DB=True); 400 (DB=True); 400 (DB=True) |
| R12 Password boundary | PASS | 200,400 | 200 (DB=True); 400 (DB=True) |
| R13 Storage boundaries: name, gender, email, contact name, phone and relationship | PASS | 200,200,200,200,200,200,400,400,400,400,400,400 | 200 (DB=True); 200 (DB=True); 200 (DB=True); 200 (DB=True); 200 (DB=True); 200 (DB=True); 400 (DB=True); 400 (DB=True); 400 (DB=True); 400 (DB=True); 400 (DB=True); 400 (DB=True) |
| R14 No emergency contacts | PASS | 400 | 400 (DB=True) |
| R15 Blank contact fields independently | PASS | 400,400,400 | 400 (DB=True); 400 (DB=True); 400 (DB=True) |
| R16 Multiple submitted primary flags | PASS | 200 | 200 (DB=True) |
| R17 Duplicate email | PASS | 200,409 | 200 (DB=True); 409 (DB=True) |
| R18 Case-normalized duplicate email | PASS | 200,409 | 200 (DB=True); 409 (DB=True) |
| R19 Normalized duplicate phone | PASS | 200,409 | 200 (DB=True); 409 (DB=True) |
| R20 Duplicate caller username | N/A | Server-generated username | No username request field |
| R21 Identity hash verifies correct password only | PASS | 200 + Identity hash verification | 200 (DB=True); targeted xUnit exit 0 |
| R22 Signup JWT on protected /me | PASS | 200 signup then 200 same user | 200 (DB=True); /me=200; same user=True |
| R23 Server-controlled fields | PASS | 200 | 200 (DB=True) |
| R24 Malformed JSON and empty JSON body | PASS | 400,400 | 400 (DB=True); 400 (DB=True) |
| R25 Parallel requests using same email | PASS | 200,409; one winner and its contacts | 200,409 (DB=True) |
| R26 Rollback after user insert | PASS | Inserted user rolled back on contact save fault | Targeted xUnit exit 0; unchanged DB=True |
| R27 Independent signups | PASS | 200,200 | 200 (DB=True); 200 (DB=True) |
| R28 Response allowlist and scalar values | PASS | 200 and public scalar fields only | 200 (DB=True); public scalar fields=True |

## Original failures and regression

| Scenario | Original evidence | Fix and verified result |
| --- | --- | --- |
| R02 | FAIL. Phone-only signup returned 400. Identity's RequireUniqueEmail caused its default validator to require an email even with a valid phone. | Reused the default Identity validator with a narrow exception for the missing-email error when a valid Pakistani phone is present. Supplied-email and username checks are preserved. Phone-only signup now returns 200 with a normalized phone, null email and linked contact. Duplicate email and phone checks still return 409. |
| R13 | FAIL. All six in-limit requests returned 200. Oversized full name and gender returned 400. Oversized email and three emergency-contact fields returned 500. No rejected request inserted rows. | Added DTO limits matching SQL storage: email 256, contact name 100, contact phone 30, relationship 50. All six boundary successes returned 200 and all six max+1 requests returned 400. |
| R24 | FAIL in baseline harness. Malformed JSON returned 400. The absent content header on the missing-body fixture produced 415. Both left SQL counts unchanged. | Sent a zero-length body with application/json for the missing JSON body case. Both cases returned the original expected 400. No API change. |
| First runner attempt | ERROR. The PowerShell closure lost access to the case dispatcher. No registration requests were sent by that attempt. | Passed the scenario ID explicitly into the scriptblock. Earlier test compilation errors for namespace casing and a nullable mapped ID were corrected before execution. |

The final parallel test used a shared start gate and returned 200 and 409. SQL showed one account with the winning request's contact. For rollback, the test-only EF interceptor saw the user inside the real transaction before forcing contact save to fail. A separate SQL session found zero rows for that user and zero linked contacts after rollback. No test endpoint, runtime flag or SQL trigger was introduced.

Test database inventory after both live runs was 41 synthetic users and 43 emergency contacts. The final run added 21 users and 22 contacts. The fixtures remain in the dedicated test catalog. No cleanup was executed.

## Executed commands and xUnit results

- `tests/Api/Start-TestApi.ps1 -IsolationVerified` rebuilt and started the updated isolated API. The compiler reported the existing CS1030 and CS8629 warnings.
- `tests/Api/Verify-Setup.ps1 -IsolationVerified` passed both infrastructure checks against the restarted listener.
- `dotnet test tests/HumRah.Tests/HumRah.Tests.csproj --no-restore --filter FullyQualifiedName~Authentication.SignupBusinessLogicTests` passed 17 cases, 0 failed, 0 skipped.
- `tests/Api/01-Registration.ps1 -IsolationVerified` ran the full matrix and exited 0. R21 and R26 each invoked one isolated xUnit test via the SignupPasswordHashTests and SignupRollbackTests filters, both exit 0. Across the three registration classes, 19 tests passed.
- Login and other functional feature tests were outside scope and were not run.

## Files

- Backend: fyp_Humrah/Program.cs, fyp_Humrah/DTOs/Authentication/SignupRequestDto.cs, fyp_Humrah/DTOs/Authentication/EmergencyContactRequestDto.cs and new OptionalEmailUserValidator.cs under fyp_Humrah/Services/Authentication/Signup.
- Harness: tests/Api/01-Registration.ps1, Registration.Cases.ps1 and Registration.Db.ps1. Existing Lecture 60 helpers were reused.
- xUnit: SignupBusinessLogicTests.cs, SignupPasswordHashTests.cs and SignupRollbackTests.cs under tests/HumRah.Tests/Authentication.
- Reports: this report, the pinned contract and the sanitized run CSVs. [Initial harness errors](Lecture61-4ba67e7f9a8341e2804bcb2899fa1735.csv), [baseline failures](Lecture61-faf3fcf865ed4bcba29034f265454b89.csv), [final regression](Lecture61-02b17e1858244730a4bdb7ab39da80d2.csv).

No outstanding registration failures or blockers. No schema changes, commits or pushes.
