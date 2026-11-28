# Batch 02 — Vehicles verification

Verified owner list, details and update routes, bounds, foreign ownership and authentication. The server protects any vehicle with ride history, according to source. An active/history-linked vehicle fixture was not exercised. Standalone add and delete routes are absent. Vehicle registration remains unchanged when updating general details.

HTTP matrix status counts (PASS / FAIL / ERROR / BLOCKED / N/A): **10 / 0 / 0 / 0 / 1**. Targeted xUnit: 0 PASS.

| Scenario | Result | Expected | Actual | Extra assertion |
| --- | --- | --- | --- | --- |
| Authenticated vehicle list | PASS | 200 | 200 | True |
| Owned vehicle details | PASS | 200 | 200 | True |
| Foreign vehicle | PASS | 404 | 404 | True |
| Invalid vehicle ID | PASS | 400 | 400 | True |
| Anonymous vehicle access | PASS | 401 | 401 | True |
| Update vehicle at capacity upper bound | PASS | 204 | 204 | True |
| Foreign vehicle update | PASS | 404 | 404 | True |
| Vehicle capacity above limit | PASS | 400 | 400 | True |
| Invalid model year update | PASS | 400 | 400 | True |
| Parallel vehicle updates persist a coherent payload | PASS | 204,204 | 204,204 | True |
| Standalone vehicle add and delete | N/A | — | Vehicle creation is part of verification; controller exposes GET and PUT only. | — |

[Live run evidence](Batch02-03-20261127-173204-419.csv)
