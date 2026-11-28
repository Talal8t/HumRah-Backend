# Approved mode switching verification

**73 live checks passed, 0 failed, 0 errored** across the combined mode, carpooling and booking runner on main. The isolated API and fyp_Humrah_Test guard passed. Release xUnit passed 26 targeted cases. The affected Profile and Contacts regression passed 51 cases, with one existing Driver reference-data block and one emergency-phone-policy N/A.

The previous mode gap is closed. Users can select either mode before verification and retain the same identity after fresh login. Future and pending commitments stay accessible. The lifecycle API already exists. Real API fixtures proved that a started driver, a confirmed waiting passenger and an onboard passenger cannot switch. Idempotence works during an active drive. A completed passenger can switch even while the overall ride is active. A completed or cancelled journey permits switching.

The synchronized mode/start test used two HTTP calls released together. It required the start to succeed, then verified that the mode write either committed first (204) or was rejected after start (409), with matching persisted mode and InProgress journey state. A subsequent opposite-mode write returned 409. No journey state was forced in SQL.

Source review found that editing an existing ride and accepting a booking reused a publishing-only mode check. They now apply verification, ownership, contact, vehicle and licence rules independently of mode. New publication from Rider mode still returns 403. The first instant-start fixture attempted to start immediately and received 409 because the configured instant departure is 10 minutes after publication with a 5-minute early-start window. The regression used a normally published scheduled ride inside the permitted window.

| Scenario | Result | Expected | Observed | SQL or extra assertion |
| --- | --- | --- | --- | --- |
| Anonymous GET mode | PASS | 401 | 401 | True |
| Anonymous PUT mode | PASS | 401 | 401 | True |
| Unsupported mode | PASS | 400 | 400 | True |
| Unverified account can select Driver | PASS | 204 | 204 | True |
| Driver to Rider without commitments | PASS | 204 | 204 | True |
| Rider to Driver without commitments | PASS | 204 | 204 | True |
| Idempotence | PASS | 204 | 204 | True |
| Mode and same identity after fresh login | PASS | 200 | 200 | True |
| Multipart approval | PASS | 200 | 200 | True |
| Scheduled publish | PASS | 201 | 201 | True |
| Switch with scheduled commitment | PASS | 204 | 204 | True |
| Scheduled ride retains owner and state | PASS | 200 | 200 | True |
| New publishing still requires Driver mode | PASS | 403 | 403 | True |
| Scheduled rider trip | PASS | 201 | 201 | True |
| OSRM rider match agreement and geometry score | PASS | True | True | True |
| Driver finds rider | PASS | 200 | 200 | True |
| Passenger withdraws own pending request | PASS | 200 | 200 | True |
| Pending request ready for ride-start expiry | PASS | 201 | 201 | True |
| Rider submits request without reserving seat | PASS | 201 | 201 | True |
| Rider switches with pending request | PASS | 204 | 204 | True |
| Owner can read pending request across modes | PASS | 200 | 200 | True |
| Driver accepts existing request from Rider mode and allocates one seat | PASS | 200 | 200 | True |
| Rider switches with confirmed future booking | PASS | 204 | 204 | True |
| Rider retains booking and locked fare | PASS | 200 | 200 | True |
| Owner returns to Driver with confirmed booking | PASS | 204 | 204 | True |
| Concurrent lifecycle start and mode change serialize | PASS | True | True | True |
| Starting expires unaccepted requests | PASS | Expired | Expired | True |
| Active driver cannot change mode | PASS | 409 | 409 | True |
| Active driver same mode is idempotent | PASS | 204 | 204 | True |
| Confirmed passenger in started ride cannot switch | PASS | 409 | 409 | True |
| Passenger arrive for mode fixture | PASS | 200 | 200 | True |
| Passenger pickup for mode fixture | PASS | 200 | 200 | True |
| Onboard passenger cannot change mode | PASS | 409 | 409 | True |
| Passenger drop-off for mode fixture | PASS | 200 | 200 | True |
| Completed passenger can switch while ride remains active | PASS | 204 | 204 | True |
| Complete journey for mode fixture | PASS | 200 | 200 | True |
| Driver can change mode after completion | PASS | 204 | 204 | True |
| Driver verification preserved | PASS | 204 | 204 | True |
| Publish instant ride | PASS | 201 | 201 | True |
| Switch with unstarted instant ride | PASS | 204 | 204 | True |
| Owner can cancel unstarted instant ride from Rider mode | PASS | 200 | 200 | True |
| Switch after cancellation | PASS | 204 | 204 | True |
| Publish final-seat fixture | PASS | 201 | 201 | True |
| Owner selects Rider before editing existing ride | PASS | 204 | 204 | True |
| Existing ride update from Rider mode persists | PASS | 200 | 200 | True |
| Old ride RowVersion rejected | PASS | 409 | 409 | True |
| Return to Driver for new publishing | PASS | 204 | 204 | True |
| Request with stale matching RowVersion is rejected | PASS | 409 | 409 | True |
| Competing pending request created | PASS | 201 | 201 | True |
| Duplicate pending request rejected | PASS | 409 | 409 | True |
| Request with stale matching RowVersion is rejected | PASS | 409 | 409 | True |
| Competing pending request created | PASS | 201 | 201 | True |
| Duplicate pending request rejected | PASS | 409 | 409 | True |
| Two pending requests leave seat unassigned | PASS | 0 | 0 | True |
| Synchronized acceptance commits one booking and seat | PASS | 200,409 | 200,409 | True |
| Repeat acceptance returns existing booking | PASS | 200 | 200 | True |
| Other rider cannot access existing booking | PASS | 404 | 404 | True |
| Winning booking retains matching stops and locked fare | PASS | True | True | True |
| Cancel confirmed booking before departure | PASS | 200 | 200 | True |
| Driver rejects losing pending request | PASS | 200 | 200 | True |
| Cancellation releases its seat | PASS | 0 | 0 | True |
| Cancel final-seat test ride | PASS | 200 | 200 | True |
| Publish two-seat invitation fixture | PASS | 201 | 201 | True |
| Same road route cannot override strict smoking conflict | PASS | False | False | True |
| Create two-seat rider plan | PASS | 201 | 201 | True |
| Find two-seat invitation match | PASS | True | True | True |
| Driver sends invitation | PASS | 201 | 201 | True |
| Rider can switch with pending invitation | PASS | 204 | 204 | True |
| Rider accesses invitation after switching | PASS | 200 | 200 | True |
| Invitation sender cannot accept it | PASS | 403 | 403 | True |
| Rider accepts invitation with two seats | PASS | 200 | 200 | True |
| Two distinct seat numbers persisted | PASS | 2 | 2 | True |
| Booking confirmation persisted | PASS | True | True | True |

New driver reference definitions remain absent and the proposed seed requires approval. The proposed booking uniqueness keys were checked against read-only SQL aggregates. Zero duplicate groups were observed for the tested catalog keys. No index or seed was applied. No original data or schema was changed. No commits or pushes. The lifecycle calls above were limited to mode-policy fixtures. Batch 06 was not started.

[Final CSV](ModeAndBooking-20261128-031819.csv) · [API contract](../../docs/flows/profile-mode-switching.md) · [Driver preference seed draft](../Sql/05-ProposedDriverPreferenceSeed.sql) · [Booking uniqueness draft](../Sql/06-ProposedBookingUniqueness.sql)
