# HumRah resource locking verification

The production caller audit found no use of the old gate. It was removed from HumrahWriteCoordinator. Keys remain exclusive, transaction owned, sorted User, Group, Ride, TripPlan, with one five-second wait budget. Signup uses SQL uniqueness. Notification claiming and acknowledgement use SQL row/range locks and conditional updates.

## Changed sources in the final batch

- Infrastructure/HumrahWriteCoordinator.cs
- Services/Booking/RideRequest/RideRequestService.cs
- Services/RideManagement/RideLifecycle/RideLifecycleService.cs
- Services/Groups/GroupService.cs
- Services/Common/RideTracking/RideTrackingService.cs, RideNavigationService.cs, PickupEtaService.cs
- Services/Common/RideSharing/RideSharingService.cs
- Services/Common/Messaging/MessagingService.cs
- Services/Common/Emergency/EmergencyService.cs
- Services/Common/Notifications/NotificationService.cs, NotificationDeliveryWorker.cs, RideReminderService.cs
- Tests: AuthCoordinatorHttpTests.cs, Batch1CompletionTests.cs, WriteCoordinationProviderTests.cs and ResourceLockProviderTests.cs.

Earlier source changes and regression evidence are recorded in the account, signup, publication, and public matching stage reports. The final batch changed no main database data or schema.

## Actual results

- Gate-free isolated full runner: 104 passed, 7 failed. Same fixture/launcher prerequisites as baseline.
- Authentication contention was then rerun with the existing encrypted synthetic account and authenticated Testing API, and passed. The held account lock produced HTTP 409 within the asserted 4.5-to-12-second window. Rollback allowed the next login.
- An initial exclusive row-lock probe returned 200 in 252 ms. That lock did not block the endpoint's query. The isolated exclusive User table lock produced HTTP 503 DATABASE_UNAVAILABLE in 15,314 ms. After rollback, the same authenticated read returned 200 in 298 ms. No business record was changed by either lock.
- The full suite has not been rerun with all prerequisites populated. The remaining prerequisite cases are the three messaging provider cases, the registration hash fixture, the luggage fixture and the vehicle fixture.
- Existing latency evidence is in Locking-Session-Stage.md and Locking-Account-Stage.md. Controlled timeout recovery is not evidence that intermittent main LocalDB timeouts are fixed.

## Open acceptance checks

Delayed OSRM with concurrent input changes, final-seat and fare consistency under the gate-free application, controlled notification ACK/expiry/retry, authenticated load comparison and concurrent deadlock measurements remain unverified in this batch.
