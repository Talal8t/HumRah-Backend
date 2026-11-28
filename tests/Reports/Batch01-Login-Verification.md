# Batch 1 — Login verification

14 PASS, 0 FAIL, 0 ERROR, 0 BLOCKED, 1 N/A.

Tested POST /api/auth/login using the actual Identifier and Password DTO. The account can sign in by canonical phone or normalized email, with no additional account. SQL confirmed failed-attempt increments and a future lockout after five failures. Correct password was refused while locked. The Identity hasher check in the registration regression independently verifies the persisted hash for a synthetic fixture.

The profile-phone defect also exposed historical local-format numbers. Login now prefers the canonical number and falls back to its old local form only when no canonical row exists. Signup and profile reject collisions with either stored representation. A scoped SQL update prepared one legacy-format synthetic fixture, and both login and duplicate rejection passed. No migration of existing rows was performed. Inactive-account behavior is N/A because there is no corresponding Identity state. Lockout is implemented; no separate request-rate policy was identified for login.

The SQL column indicates whether the case’s persistence condition passed where specified. A true value on an HTTP-only assertion does not mean a SQL query ran.

| Scenario | Result | Expected | Actual | Persistence condition satisfied |
| --- | --- | --- | --- | --- |
| Email | PASS | 200 | 200 | True |
| Phone | PASS | 200 | 200 | True |
| Normalized email | PASS | 200 | 200 | True |
| Normalized phone | PASS | 200 | 200 | True |
| Public response fields only | PASS | accessToken,message,tokenType,userId | accessToken,message,tokenType,userId | True |
| Wrong password | PASS | 401 | 401 | True |
| Unregistered account | PASS | 401 | 401 | True |
| Empty credentials | PASS | 400 | 400 | True |
| Wrong JSON types | PASS | 400 | 400 | True |
| Password hash verified by Identity | PASS | 200 | 200 | True |
| Five failures trigger lockout | PASS | 401,401,401,401,401 | 401,401,401,401,401 | True |
| Correct password while locked | PASS | 401 | 401 | True |
| Legacy local-format account remains accessible | PASS | 200 | 200 | True |
| Legacy local-format phone cannot be registered twice | PASS | 409 | 409 | True |
| Inactive account | N/A | — | No active-account flag in the Identity user mapping; Identity lockout tested separately. | — |

[Final run evidence](Batch01-20261127-171308-735.csv)
