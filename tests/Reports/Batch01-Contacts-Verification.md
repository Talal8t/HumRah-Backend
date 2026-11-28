# Batch 1 — Contacts verification

13 PASS, 0 FAIL, 0 ERROR, 0 BLOCKED, 1 N/A.

Exercised list, add, edit, soft delete, primary reassignment, last-contact protection, duplicate phone, limit, required phone and cross-user authorization using the actual profile endpoints. Read-back checks covered owner, active rows, phone updates, unchanged foreign records, and exactly one primary.

In three pre-fix stress runs, 3, 5 and 4 of eight simultaneous requests obtained HTTP 201 while competing for one slot. In one pre-fix run, two competing primary updates both returned 204 and SQL found more than one primary. The separate reads and writes had no common per-account lock. ProfileService now uses an EF Core transaction and an owner-row update lock around add, edit, delete and set-primary operations. The final suite returned one 201 and seven 409 responses, exactly three active contacts and one primary. Both primary updates returned 204. The DTO does not specify a grammar for nonblank emergency phones or normalized duplicates. Signup does not currently share the profile-specific contact cap. These policy gaps were left as-is.

The SQL column indicates whether the case’s persistence condition passed where specified. A true value on an HTTP-only assertion does not mean a SQL query ran.

| Scenario | Result | Expected | Actual | Persistence condition satisfied |
| --- | --- | --- | --- | --- |
| Retrieve sole active contact | PASS | 200 | 200 | True |
| Reject deleting mandatory contact | PASS | 409 | 409 | True |
| Add contact | PASS | 201 | 201 | True |
| Duplicate contact | PASS | 409 | 409 | True |
| Edit contact | PASS | 204 | 204 | True |
| Set primary | PASS | 204 | 204 | True |
| Cross-user delete | PASS | 404 | 404 | True |
| Cross-user primary update | PASS | 404 | 404 | True |
| Delete primary and reassign | PASS | 204 | 204 | True |
| Blank contact phone | PASS | 400 | 400 | True |
| Nonblank malformed contact phone | N/A | — | Current approved contact contract treats phone as nonblank text up to 30 characters; no phone format policy. | — |
| Concurrent additions competing for final slot | PASS | 201,409,409,409,409,409,409,409 | 201,409,409,409,409,409,409,409 | True |
| Maximum three contacts | PASS | 409 | 409 | True |
| Concurrent primary updates | PASS | 204,204 | 204,204 | True |

[Final run evidence](Batch01-20261127-171308-735.csv)
