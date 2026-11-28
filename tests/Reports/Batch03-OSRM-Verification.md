# Batch 03 — OSRM verification

Verified local OSRM road distance, estimated duration, geographic ordering, waypoint count, leg count and visual steps through the API. Alternative routes were requested for direct routes. OSRM can return a single alternative. Duration is a routing estimate without live traffic. Four isolated mock failure cases verified no-route, unavailable, timeout and malformed response mappings, while shared OSRM stayed running.

HTTP matrix status counts (PASS / FAIL / ERROR / BLOCKED / N/A): **11 / 0 / 0 / 0 / 0**. Targeted xUnit: 4 PASS.

| Scenario | Result | Expected | Actual | Extra assertion |
| --- | --- | --- | --- | --- |
| Rawalpindi to Islamabad with 0 ordered stopovers | PASS | 200 | 200 | True |
| Rawalpindi to Islamabad with 1 ordered stopovers | PASS | 200 | 200 | True |
| Rawalpindi to Islamabad with 2 ordered stopovers | PASS | 200 | 200 | True |
| Rawalpindi to Islamabad with 3 ordered stopovers | PASS | 200 | 200 | True |
| Rawalpindi to Islamabad with 4 ordered stopovers | PASS | 200 | 200 | True |
| Rawalpindi to Islamabad with 5 ordered stopovers | PASS | 200 | 200 | True |
| Rawalpindi to Islamabad with 6 ordered stopovers | PASS | 400 | 400 | True |
| Long intercity route to Lahore | PASS | 200 | 200 | True |
| Unsupported local road coverage | PASS | 422 | 422 | True |
| Invalid coordinate | PASS | 400 | 400 | True |
| Identical endpoints produce zero straight-line distance | PASS | 200 | 200 | True |

[Live run evidence](Batch02-03-20261127-173204-419.csv)
