# Batch 1 — Profile verification

38 PASS, 0 FAIL, 0 ERROR, 1 BLOCKED, 0 N/A.

Exercised the ProfileController and ProfileActivityController routes, including SQL read-after-write for personal data, email, canonical phone, private photo metadata and rider preference values. Verified password changes by trying both credentials, and verified exact returned photo bytes, no-store caching, anonymous denial, cross-user denial, invalid media and the 2 MiB limit.

In the baseline, gender above the SQL maximum returned 500. Phone writes returned 204 but stored local-format numbers, accepted an existing account's canonical number in another format, and then failed phone login. UpdatePersonalInfoDto and UpdateEmailDto now enforce SQL bounds. ProfileService stores normalized numbers and checks collisions with canonical and legacy representations. Final regressions passed. Positive driver-preference persistence was blocked because the approved reference seed has no driver catalog definitions. Driver preference GET, empty PUT and invalid PUT were verified. No reference definitions were added.

The SQL column indicates whether the case’s persistence condition passed where specified. A true value on an HTTP-only assertion does not mean a SQL query ran.

| Scenario | Result | Expected | Actual | Persistence condition satisfied |
| --- | --- | --- | --- | --- |
| Profile retrieval | PASS | 200 | 200 | True |
| Profile without JWT | PASS | 401 | 401 | True |
| Completion with missing phone | PASS | 80 | 80 | True |
| Personal information update | PASS | 204 | 204 | True |
| Invalid name | PASS | 400 | 400 | True |
| Gender length above SQL limit | PASS | 400 | 400 | True |
| Add email on phone account | PASS | 204 | 204 | True |
| Add email already present | PASS | 409 | 409 | True |
| Duplicate email update | PASS | 409 | 409 | True |
| Oversized profile email | PASS | 400 | 400 | True |
| Update email persists normalized identity | PASS | 204 | 204 | True |
| Login after email update | PASS | 200 | 200 | True |
| Add phone in canonical form | PASS | 204 | 204 | True |
| Duplicate normalized signup phone | PASS | 409 | 409 | True |
| Update phone in canonical form | PASS | 204 | 204 | True |
| Login after phone update | PASS | 200 | 200 | True |
| Invalid phone | PASS | 400 | 400 | True |
| Completion with both contact methods | PASS | 100 | 100 | True |
| Incorrect current password | PASS | 400 | 400 | True |
| Weak new password | PASS | 400 | 400 | True |
| Password change | PASS | 204 | 204 | True |
| Old password rejected | PASS | 401 | 401 | True |
| New password accepted | PASS | 200 | 200 | True |
| Upload PNG | PASS | 200 | 200 | True |
| Retrieve exact private photo | PASS | 200 | 200 | True |
| Anonymous private photo | PASS | 401 | 401 | True |
| Another user cannot read owner photo | PASS | 404 | 404 | True |
| Invalid image type | PASS | 400 | 400 | True |
| Image larger than 2 MiB | PASS | 400 | 400 | True |
| Rider preference value persists | PASS | 204 | 204 | True |
| Driver preference value persistence | BLOCKED | — | Approved reference seed has no driver preference definitions. | — |
| rider preference retrieval | PASS | 200 | 200 | True |
| rider invalid preference identifier | PASS | 400 | 400 | True |
| rider preference empty save | PASS | 204 | 204 | True |
| rider activity | PASS | 200 | 200 | True |
| driver preference retrieval | PASS | 200 | 200 | True |
| driver invalid preference identifier | PASS | 400 | 400 | True |
| driver preference empty save | PASS | 204 | 204 | True |
| driver activity | PASS | 200 | 200 | True |

[Final run evidence](Batch01-20261127-171308-735.csv)
