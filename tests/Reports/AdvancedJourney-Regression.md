# Batch 08 — Advanced journey regression

The real API-created GroupOnly fixture reached started state without any direct SQL eligibility or lifecycle writes. Live results were recorded incrementally and SQL was used for read-back only.

## Targeted scenario counts

| Section | PASS | FAIL | ERROR | BLOCKED | N/A |
| --- | ---: | ---: | ---: | ---: | ---: |
| Reroute assertions | 17 | 0 | 0 | 0 | 0 |
| Two-passenger active journey and settlement | 21 | 0 | 0 | 0 | 0 |

These are the advanced-stage rows within the two combined group runs.

## Actual rerouting

The 75-PASS combined group and reroute run produced an initial usable navigation route. Candidate GPS coordinates were snapped using local OSRM. Independent point-to-segment distance verified the snapped candidate was outside the original corridor. Three distinct 8 m accuracy samples followed the configured 50 m deviation threshold and three-fix requirement. Reprocessing the same fix did not increment the counter. The 15-second cooldown held the stored route ID, then a fresh fix installed a different usable persisted route. Remaining leg count was preserved. Published route JSON, RideShare RowVersion and locked fare were unchanged. Driver opt-out removed the usable navigation route.

The test asserted a changed API and SQL RouteId plus usable geometry. HTTP 200 alone was insufficient. A read-only follow-up found no navigation state rows for the two completed group fixtures. The reroute fixture had already opted out before completion, so teardown was verified for that combined sequence. A deliberately concurrent stale install and full remaining waypoint order comparison remain unverified.

## Multiple passengers

The 77-PASS combined follow-up confirmed two GroupOnly bookings through the API. Driver and both riders shared synthetic GPS. Each passenger response contained only their own booking location, and each denied cross-booking chat. Both pickup ETA rows persisted below 0.25 km when the driver fix was at the shared pickup. These are car-routing estimates without traffic validation.

All six ordered arrival, pickup and drop-off actions and overall completion returned 200. Completed passengers switched mode while the overall ride remained InProgress. Independent decimal calculation used persisted segment endpoints, occupied seats and published cost. It matched both SQL FinalAmount values after rounding down and enforcing the locked and accepted limits. Total rider charges did not exceed the published journey cost. The driver's residual is the difference between published cost and rider charges; this run did not read a separate persisted driver contribution.

Intermediate driver-stop traversal, timed no-show, independent ETA on different pickup legs, and settlement/notification rollback injection remain unexecuted. No audio or Flutter device verification was performed.

[Actual reroute evidence](Batch08-Groups-20261128-041244.csv) · [Multiple passenger evidence](Batch08-Groups-20261128-041518.csv)
