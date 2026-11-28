# Batch 04 — Core carpooling verification

Tested on main against the guarded loopback Testing API and fyp_Humrah_Test on 2026-11-28. Synthetic accounts and plans were created via HTTP. No synthetic eligibility was forced into SQL.

## Previous failures closed

| Scenario | Earlier result | Targeted rerun |
| --- | --- | --- |
| Concurrent preference saves | Both HTTP 204 responses but SQL contained a mixed payload. | Both 204, exactly two expected SQL rows from one complete preference set. Clearing preferences removed both. |
| Location tokenizer | HTTP 200 with rows, which the previous assertion incorrectly treated as failure. | The punctuated input and its literal-token form both returned HTTP 200 and equal result ID sets. |

## Independent xUnit assertions

Nine targeted tests passed. Assertions covered a driver-only contribution, a half-journey rider at PKR 250 of PKR 1,000, overlapping passengers with multiple seats, proportional eligible detour costs, a rounded accepted maximum, zero platform fee and conservation of the total. Geometry tests exercised ordered projection, reverse direction and off-route pickup and drop-off. Preference tests covered all strict/flexible combinations and a conflict with strict or locked smoking choices across multiple participants. These are independent calculator checks. Existing cost policy was preserved.

Command: dotnet test tests/HumRah.Tests/HumRah.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~Batch04CarpoolingTests

## Live matrix and gaps

The live matrix covers rider plan create, validation, reads, update, cancellation, ownership, persisted seats and luggage, local OSRM distance, empty matches and driver publishing authorization. An initial empty-match test counted the response envelope as one candidate. The assertion now inspects the Matches collection. This was a test defect. The synthetic unauthorized publishing attempt left zero ride rows.

| Scenario group | Status | Reason |
| --- | --- | --- |
| Verified instant and scheduled publication, ordered stopovers, ride updates, cancellations and RowVersion races | BLOCKED | Eligibility requires CurrentMode=Driver along with verification, a verified vehicle and emergency contact. There is no persistent mode-switch endpoint. No mode or eligibility was set directly in SQL. |
| Matching positive candidates in both directions, ranking, departure, detour, seats and luggage filters with persisted rides | BLOCKED | No eligible published driver fixture through the API. Projection and empty-search checks ran independently. |
| Journey agreements persisted and revalidated against a match | BLOCKED | Needs a published ride and a valid request fixture. |
| Driver reference profile preference save | BLOCKED | Seed approval remains pending. The draft was not executed. |
| Conflicting rider commitments | BLOCKED | Creating a valid conflicting commitment requires a published ride and booking fixture. |

Files added: tests/Api/Batch04-CoreCarpooling.ps1, tests/HumRah.Tests/Matching/Batch04CarpoolingTests.cs, this report and the incremental HTTP evidence. Prior Batch 02 and 03 reports were updated with the targeted follow-up. No application changes, schema changes, commits or pushes.

[Targeted baseline CSV](Batch04-20261128-022048.csv) · [Initial match-envelope assertion](Batch04-20261128-030043.csv)

## Final live results

25 core checks passed. Five additional PASS checks belong to Batch 05. The combined runner exited 0 with no FAIL or ERROR rows.

| Scenario | Status | Expected | Observed |
| --- | --- | --- | --- |
| Location literal tokenizer | PASS | 200,200 | 200,200 |
| Preference setup | PASS | 204 | 204 |
| Parallel preference SQL consistency | PASS | 204,204 | 204,204 |
| Clear preferences | PASS | 204 | 204 |
| Local OSRM route | PASS | 200 | 200 |
| Anonymous publish | PASS | 401 | 401 |
| Unverified publish | PASS | 403 | 403 |
| Anonymous plan | PASS | 401 | 401 |
| Invalid requiredSeats | PASS | 400 | 400 |
| Invalid luggageBags | PASS | 400 | 400 |
| Invalid origin | PASS | 400 | 400 |
| Invalid dropOff | PASS | 400 | 400 |
| Invalid departureWindowEnd | PASS | 400 | 400 |
| Create scheduled plan | PASS | 201 | 201 |
| Scheduled plan SQL | PASS | 2,1 | 2,1 |
| Read own plan | PASS | 200 | 200 |
| Read foreign plan | PASS | 404 | 404 |
| Update foreign plan | PASS | 404 | 404 |
| Update own plan | PASS | 200 | 200 |
| Foreign matching access | PASS | 404 | 404 |
| Owner matching returns an empty list when no rides are published | PASS | 200,0 | 200,0 |
| Driver matching missing ride | PASS | 404 | 404 |
| Cancel foreign plan | PASS | 404 | 404 |
| Cancel own plan | PASS | 200 | 200 |
| Create instant plan | PASS | 201 | 201 |

[Final CSV](Batch04-20261128-030151.csv).

## Approved mode follow-up

The approved mode API removed the earlier eligibility blocker. The synthetic Driver verified through multipart, published scheduled and instant rides, updated an existing ride while in Rider mode, and rejected stale RowVersion. Rider and Driver searches returned the expected real OSRM match, and a same-route strict smoking conflict was excluded. Further independent matrix coverage for mixed routes, candidate ranking, all stopover combinations and conflicting rider commitments was outside this live follow-up. The earlier blocked table is historical. [Mode and booking scenario evidence](ModeSwitching-Verification.md).
