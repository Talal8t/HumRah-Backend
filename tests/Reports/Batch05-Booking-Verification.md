# Batch 05 — Booking verification

The shared driver/rider runner was executed against the guarded fyp_Humrah_Test catalog. Rider fixtures were created through signup. No direct SQL eligibility override, existing-account edit, schema change or original-catalog write was performed.

| Scenario | Expected | Observed | Result |
| --- | --- | --- | --- |
| Anonymous acceptance | 401 | 401 | PASS |
| Authenticated booking list | 200 | 200 | PASS |
| Missing booking | 404 | 404 | PASS |
| Anonymous request list | 401 | 401 | PASS |
| Missing request | 404 | 404 | PASS |
| Rider request, driver invitation, duplicate, reject, cancel, expiry, updated conditions and stale preview | Valid published fixture required | No eligible fixture reachable through the existing driver flow | BLOCKED |
| Ownership of existing requests and bookings | Valid fixtures required | No published fixture | BLOCKED |
| Pending requests do not reserve seats and persist notifications | Valid request fixture required | No published fixture | BLOCKED |
| Acceptance, multiseat allocation, insufficient seats, repeated acceptance and cancellation release | Valid request fixture required | No published fixture | BLOCKED |
| Synchronized final-seat competition, rollback and SQL referential consistency | Two pending requests on one ride required | No published fixture | BLOCKED |
| Booking fare locking, recalculation, preference revalidation and notifications | Valid committed booking fixture required | No published fixture | BLOCKED |

Five executed endpoint checks passed. Six scenario groups remain blocked. No positive request, booking, rollback or concurrency result was inferred from the successful probes.

## Database inspection

The live test catalog showed the RideSeat primary key and composite keys for booking/request referential integrity. It lacked unique indexes on RideSeat(RideShareId, SeatNumber), RideBooking(RequestId), and the active RideRequest(RideShareId, RiderUserId) business key. BookingService uses an EF transaction and SQL Server owner-row locking around the ride. These protections were inspected and have no new concurrency execution evidence.

Prepared a test-only draft with existing-data conflict checks. The proposal is unexecuted and requires review and approval before applying any schema change. No fixtures were cleaned up and journey lifecycle, tracking, ETA and navigation testing did not begin.

[Guarded uniqueness proposal](../Sql/06-ProposedBookingUniqueness.sql) · [Final executed evidence](Batch04-20261128-030151.csv)

## Approved mode follow-up

The earlier publishing blocker was removed through the approved mode API. The isolated follow-up accepted existing requests across modes, verified pending requests leave seats unassigned, rejected duplicate pending requests, and verified a synchronized final-seat race returned one HTTP 200 and one 409 with a single confirmed booking and allocated seat. Repeated acceptance reused the booking. Verified linked stops and locked fare, before-departure cancellation and seat release, invitation acceptance allocating two distinct seats, and persisted booking notification. The final run also verified initiator withdrawal, recipient rejection, start-triggered expiry and stale matching RowVersion rejection. A controlled late-write rollback and separate fare recalculation cases remain unverified. The earlier blocked table is historical. [Mode and booking scenario evidence](ModeSwitching-Verification.md).
