# Batch 1 — JWT verification

14 PASS, 0 FAIL, 0 ERROR, 0 BLOCKED, 0 N/A.

Verified the protected GET /api/auth/me against the actual JWT bearer middleware. The test launcher generated ephemeral Testing keys in memory. Expiry exceeded the configured 30-second skew, and issuer, audience and subject negatives were signed with the same key as the listener to isolate each validation rule. Changed signatures and invalid tokens returned 401. Cross-user contact mutation returned 404 and SQL confirmed the target contact was unchanged.

The baseline incorrectly accepted missing, malformed and unknown subjects with HTTP 200. Program.cs now validates a positive integer subject and checks the account exists through the application DbContext. All three cases returned 401 after the fix. Replacing the Testing listener rotated the key: the old token returned 401, and a token from a fresh login succeeded with the same persisted account. This verified the configured test-key rotation behavior. Refresh tokens and server-side revocation were outside scope and were not added.

The SQL column indicates whether the case’s persistence condition passed where specified. A true value on an HTTP-only assertion does not mean a SQL query ran.

| Scenario | Result | Expected | Actual | Persistence condition satisfied |
| --- | --- | --- | --- | --- |
| Valid token and correct identity | PASS | 200 | 200 | True |
| Missing token | PASS | 401 | 401 | True |
| Malformed token | PASS | 401 | 401 | True |
| Modified signature | PASS | 401 | 401 | True |
| Cross-user contact update | PASS | 404 | 404 | True |
| Controlled signed token matches listener | PASS | 200 | 200 | True |
| Expired | PASS | 401 | 401 | True |
| Incorrect issuer | PASS | 401 | 401 | True |
| Incorrect audience | PASS | 401 | 401 | True |
| Missing subject | PASS | 401 | 401 | True |
| Malformed subject | PASS | 401 | 401 | True |
| Unknown subject | PASS | 401 | 401 | True |
| Previous token after test key rotation | PASS | 401 | 401 | True |
| Fresh token after restart | PASS | 200 | 200 | True |

[Final run evidence](Batch01-20261127-171308-735.csv)
