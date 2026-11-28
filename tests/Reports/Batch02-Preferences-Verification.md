# Batch 02 — Preferences verification

**Stopped at user request.** The table reflects the last completed expanded HTTP run. The final rerun was terminated before it produced a CSV. The subsequent preference concurrency fix and corrected search assertion were saved, with live regression still unverified. Release xUnit passed 33 after the last code change. The linked Batch 1 CSVs predate the last preference fix.

Rider catalog and actual Boolean and numeric values were tested against SQL. Empty update clears the stored selections. Driver catalog endpoint is reachable, but two allowlisted Driver definitions are absent from the approved seed. A nonempty save on the Driver catalog remains blocked pending approval. See the deferred contract and seed draft.

HTTP matrix status counts (PASS / FAIL / ERROR / BLOCKED / N/A): **8 / 1 / 0 / 1 / 0**. Targeted xUnit: 0 PASS.

| Scenario | Result | Expected | Actual | Extra assertion |
| --- | --- | --- | --- | --- |
| Rider catalog | PASS | 200 | 200 | True |
| Boolean and numeric boundary zero persist for owner only | PASS | 204 | 204 | True |
| Unknown ID | PASS | 400 | 400 | True |
| Wrong value type | PASS | 400 | 400 | True |
| Negative numeric | PASS | 400 | 400 | True |
| Duplicate preference | PASS | 400 | 400 | True |
| Parallel rider preference updates preserve a coherent set | FAIL | 204,204 | 204,204 | False |
| Empty update clears stored rider values | PASS | 204 | 204 | True |
| Driver catalog endpoint | PASS | 200 | 200 | True |
| Nonempty driver save | BLOCKED | — | Missing reference rows. Awaiting separate seed approval. | — |

[Live run evidence](Batch02-03-20261127-173204-419.csv)
