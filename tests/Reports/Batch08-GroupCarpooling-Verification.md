# Batch 08 — Group carpooling verification

Executed on main on 2026-11-28 using the guarded Testing API at http://127.0.0.1:5285 and fyp_Humrah_Test.

| Matrix | PASS | FAIL | ERROR | BLOCKED | N/A |
| --- | ---: | ---: | ---: | ---: | ---: |
| Group workflow plus reroute | 75 | 0 | 0 | 0 | 0 |
| Group workflow plus two-passenger journey | 77 | 0 | 0 | 0 | 0 |

The two completed executions share a core fixture matrix. Their counts are per run. Remaining unexecuted coverage is called out separately below.

## Verified workflow

- Group creation with atomic creator membership, owner and member lists, field limits, update, unauthenticated and nonmember denial, noncreator restrictions, member removal and voluntary leave, and deactivation. Inactive groups return 404 on a repeated deactivate.
- Invitations rejected self, missing recipients and existing members. Parallel sends produced one pending invitation. Simultaneous accept and reject committed one decision and consistent membership. Recipient notification persisted, and repeated acceptance was idempotent.
- Local OSRM route template creation and retrieval, unauthorized and invalid inputs, and two ordered stops persisted with StopOrder 1 and 2. A Monday-first weekday bitmask produced the expected Pakistan-local occurrence in UTC. Schedule deactivation hid the future occurrence.
- A verified owner published a GroupOnly scheduled occurrence linked to the group and schedule. An unverified member was denied. A rider in the group matched the offered road route, an outsider could not see it or make a direct request, and simple membership reserved no seats.
- Group acceptance stored a booking and assigned a seat. The rider kept authorized booking and chat access after membership removal. One- and two-passenger journeys reached settlement through real lifecycle endpoints.

## Baseline corrections

The test harness initially queried the wrong membership table and invitation status column. An incorrect weekday fixture incorrectly used Sunday-first numbering, causing a mismatch and 409 publication rejection. Corrected to Monday-first without changing schedule policy. Reroute assertions initially looked at an intentionally hidden RouteId during off-route states, then incorrectly skipped its cooldown wait. The corrected tests read persisted route IDs to verify continuity and replacement. Inactive group deactivation was aligned to the established 404 contract. These were harness findings. Application code remained unchanged.

## Live SQL integrity review

Unique metadata inspection and duplicate preflight ran read-only. All seven reviewed business keys had zero duplicate groups at inspection.

| Key | Live SQL protection |
| --- | --- |
| Group membership per group and user | Business unique key absent |
| Pending invitation per group and recipient | Business unique key absent |
| Stop position per group route | Business unique key absent |
| Booking per request | Business unique key absent |
| Numbered seat per ride | Business unique key absent |
| Active request per ride and rider | Business unique key absent |
| Notification user and dedup key | Present, filtered unique index |

Group membership, invitation and stop order index draft was prepared with a guarded duplicate preflight. The earlier booking proposal was reviewed. No SQL was applied.

## Remaining coverage

Invitation expiry, expired and boundary schedules, distinct verified volunteers on different occurrences, GroupFirst release and Public visibility permutations, candidate-limit ordering and revalidation at every stage, a group-specific final-seat race, and membership changes concurrent with acceptance were not executed. Earlier Driver preference seed approval remains pending. No original database or schema changes, commits, pushes, release verification or deployment.

Changed test files: Batch08-Groups.ps1, Batch08-RerouteChecks.ps1, Batch08-MultiplePassengers.ps1 and Batch08-AdvancedCommunication.ps1 under tests/Api. Added the guarded group SQL proposal and three reports. Added the opt-in SkipBuild switch to the Testing launcher for restart verification. Eleven existing Release xUnit fare and visual guidance regressions passed without rebuilding.

[Group and reroute CSV](Batch08-Groups-20261128-041244.csv) · [Two-passenger CSV](Batch08-Groups-20261128-041518.csv) · [Group index proposal](../Sql/07-ProposedGroupUniqueness.sql) · [Booking index proposal](../Sql/06-ProposedBookingUniqueness.sql)
