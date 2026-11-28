# Batch 03 — Locations verification

**Stopped at user request.** The table reflects the last completed expanded HTTP run. The final rerun was terminated before it produced a CSV. The subsequent preference concurrency fix and corrected search assertion were saved, with live regression still unverified. Release xUnit passed 33 after the last code change. The linked Batch 1 CSVs predate the last preference fix.

Tested authorized local SQLite search and reverse endpoints, including Pakistani locations, noise and boundary inputs. An unavailable read-only SQLite fixture returned 503 for search and reverse. Dataset misses are recorded separately. The SQLite file was not modified.

HTTP matrix status counts (PASS / FAIL / ERROR / BLOCKED / N/A): **22 / 1 / 0 / 0 / 1**. Targeted xUnit: 1 PASS.

| Scenario | Result | Expected | Actual | Extra assertion |
| --- | --- | --- | --- | --- |
| Search Rawalpindi | PASS | 200 | 200 | True |
| Dataset result Rawalpindi | PASS | True | True | True |
| Search Islamabad | PASS | 200 | 200 | True |
| Dataset result Islamabad | PASS | True | True | True |
| Search Saddar | PASS | 200 | 200 | True |
| Dataset result Saddar | PASS | True | True | True |
| Search Faizabad | PASS | 200 | 200 | True |
| Dataset result Faizabad | PASS | True | True | True |
| Search Satellite Town | PASS | 200 | 200 | True |
| Dataset result Satellite Town | PASS | True | True | True |
| Search BIIT | PASS | 200 | 200 | True |
| Dataset result BIIT | N/A | — | No catalog result returned; fixture coverage unavailable. | — |
| Search Rawal | PASS | 200 | 200 | True |
| Search  rawalpindi  | PASS | 200 | 200 | True |
| Search RAWALPINDI | PASS | 200 | 200 | True |
| Dataset result RAWALPINDI | PASS | True | True | True |
| Search - - | PASS | 200 | 200 | True |
| Search unknown_place_987654 | PASS | 200 | 200 | True |
| Search ' OR 1=1 -- | FAIL | 200 | 200 | False |
| Empty search | PASS | 400 | 400 | True |
| Valid reverse | PASS | 200 | 200 | True |
| Invalid latitude | PASS | 400 | 400 | True |
| Invalid longitude | PASS | 400 | 400 | True |
| Outside local dataset | PASS | 404 | 404 | True |

[Live run evidence](Batch02-03-20261127-173204-419.csv)
