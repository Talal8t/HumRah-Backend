# Batch 1 — Registration regression

26 PASS, 0 FAIL, 0 ERROR, 0 BLOCKED, 2 N/A.

Reviewed the [Lecture 61 report](Lecture61-Registration-Verification.md) and reran its pinned 28-scenario suite before and after the Batch 1 fixes. Both runs passed all 26 applicable scenarios. The two username cases are N/A because the server generates the username. SQL checked Identity persistence, confirmed flags, normalized identifiers, emergency contacts and stable row counts on negative requests. The race committed exactly one account and winner contact. The fault-injection test saw the inserted user within the same transaction and confirmed rollback left no user or contact. Password hash verification checked the correct and incorrect fixture password without exposing either password or hash. The 17-case registration unit class and both scenario-specific SQL xUnit tests passed.

| ID | Result | Expected | Actual |
| --- | --- | --- | --- |
| R01 | PASS | 200 | 200 (DB=True) |
| R02 | PASS | 200 | 200 (DB=True) |
| R03 | PASS | 200 | 200 (DB=True) |
| R04 | PASS | 400 | 400 (DB=True) |
| R05 | PASS | 400 | 400 (DB=True) |
| R06 | PASS | 400 | 400 (DB=True) |
| R07 | PASS | 400 | 400 (DB=True) |
| R08 | N/A | Server-generated username | No username request field |
| R09 | PASS | 400 | 400 (DB=True) |
| R10 | PASS | 400 | 400 (DB=True) |
| R11 | PASS | 400,400,400,400 | 400 (DB=True); 400 (DB=True); 400 (DB=True); 400 (DB=True) |
| R12 | PASS | 200,400 | 200 (DB=True); 400 (DB=True) |
| R13 | PASS | 200,200,200,200,200,200,400,400,400,400,400,400 | 200 (DB=True); 200 (DB=True); 200 (DB=True); 200 (DB=True); 200 (DB=True); 200 (DB=True); 400 (DB=True); 400 (DB=True); 400 (DB=True); 400 (DB=True); 400 (DB=True); 400 (DB=True) |
| R14 | PASS | 400 | 400 (DB=True) |
| R15 | PASS | 400,400,400 | 400 (DB=True); 400 (DB=True); 400 (DB=True) |
| R16 | PASS | 200 | 200 (DB=True) |
| R17 | PASS | 200,409 | 200 (DB=True); 409 (DB=True) |
| R18 | PASS | 200,409 | 200 (DB=True); 409 (DB=True) |
| R19 | PASS | 200,409 | 200 (DB=True); 409 (DB=True) |
| R20 | N/A | Server-generated username | No username request field |
| R21 | PASS | 200 + Identity hash verification | 200 (DB=True); targeted xUnit exit 0 |
| R22 | PASS | 200 signup then 200 same user | 200 (DB=True); /me=200; same user=True |
| R23 | PASS | 200 | 200 (DB=True) |
| R24 | PASS | 400,400 | 400 (DB=True); 400 (DB=True) |
| R25 | PASS | 200,409; one winner and its contacts | 200,409 (DB=True) |
| R26 | PASS | Inserted user rolled back on contact save fault | Targeted xUnit exit 0; unchanged DB=True |
| R27 | PASS | 200,200 | 200 (DB=True); 200 (DB=True) |
| R28 | PASS | 200 and public scalar fields only | 200 (DB=True); public scalar fields=True |

[Pre-fix registration regression](Lecture61-426816e561cd4aefa495b8a260c1971c.csv) · [Final registration regression](Lecture61-9f7515df62504a10a24329e7c80746af.csv)
