# Batch 1 — Modes verification

9 PASS, 0 FAIL, 0 ERROR, 3 BLOCKED, 0 N/A.

One JWT and one persisted account reached both permitted Rider and Driver list resources. No additional User row was created. An unverified synthetic account could not publish (403, zero inserted rides), and anonymous publish returned 401. A guarded test-only SQL fixture set Driver mode and verification and added a verified vehicle for a synthetic owner. The profile then reported eligibility, both lists remained available, and the same ID persisted. This was fixture setup, not a mode-switch API test.

No account mode-switch endpoint or CurrentMode writer was found. Persistent switching, an active-ride restriction and switching a verified driver were therefore blocked. A successful ride publication was outside this account-management scope.

The SQL column indicates whether the case’s persistence condition passed where specified. A true value on an HTTP-only assertion does not mean a SQL query ran.

| Scenario | Result | Expected | Actual | Persistence condition satisfied |
| --- | --- | --- | --- | --- |
| Rider resources from same account | PASS | 200 | 200 | True |
| Driver read resource from same account | PASS | 200 | 200 | True |
| Anonymous driver operation | PASS | 401 | 401 | True |
| Same identity with both resources | PASS | 200 | 200 | True |
| Unverified driver publish rejected | PASS | 403 | 403 | True |
| Anonymous publish rejected | PASS | 401 | 401 | True |
| Verified driver with verified vehicle is eligible | PASS | 200 | 200 | True |
| Verified driver can read driver resources | PASS | 200 | 200 | True |
| Verified driver retains rider access and same identity | PASS | 200 | 200 | True |
| Persistent mode switching | BLOCKED | — | No dedicated mode-switch endpoint or CurrentMode writer found. | — |
| Active-ride mode switching restriction | BLOCKED | — | No server-side switching workflow to exercise. | — |
| Verified-driver mode switching | BLOCKED | — | Dedicated mode-switch endpoint absent. | — |

[Final run evidence](Batch01-20261127-171308-735.csv)
