# Public matching and booking locking evidence

Public request creation and acceptance prepare OSRM responses before opening the write transaction. They acquire the sorted account, optional group, ride and trip-plan keys, then run matching again against fresh database state. Only an exact routing request can reuse a prepared response. A different ordered route request returns HTTP 409. Existing authorization, row-version, seat, preference and fare-consent checks remain in the write path. Group matching retains its existing snapshot path. Pending-status changes still use the legacy gate.

Files changed: IRouteMatchingService.cs, RouteMatchingService.cs, GroupRideAccessService.cs, RideRequestService.cs, BookingService.cs and the constructor setup in FinalExpiryTests.cs.

The restricted isolated regression run built successfully and executed 111 tests. 104 passed and seven failed. The failing identities matched the existing fixture-prerequisite baseline. No HTTP race with delayed OSRM was executed in this run.

The shared migration gate remains. Lifecycle, groups, tracking, navigation, messaging, safety and notification migration and the controlled SQL timeout/recovery and performance tests remain open. No main database changes were made.
