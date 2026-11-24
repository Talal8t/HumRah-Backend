# Source audit — 2026-11-22

These paths identify verified entry points and calls. Individual imports and illustrative animation sequences are not evidence of end-to-end execution. The remaining Flutter-to-API call chains and failure branches need a complete call-site audit.

- Authentication. AuthController.cs:36 and :106 invoke SignupAsync and LoginAsync. JWT is returned on successful authentication. Program.cs configures bearer authentication and authorization. Ownership and individual error cases vary by service.
- Publishing. DriverRidesController.cs:14–33 invokes PublishAsync and GetAsync. DriverRideService verifies driver and vehicle, recalculates the selected route and writes RideShare, stops and seats. Full failure branch and Flutter read-back audit remains pending.
- Routing. RoutingController.cs:14–20 invokes IRoutingService.PreviewAsync. OsrmRoutingService requests OSRM and validates geometry and legs. Flutter route and stopover screens call the shared routing service. A complete stopover constraint and retry audit remains pending.
- Matching. RiderDiscoveryController.cs:14–20 invokes SearchAsync. RideMatchingService filters published public rides by time, luggage and free seats, then RouteMatchingService projects points and requires a 1000 m corridor and forward order. Acceptance rechecks seat availability.
- Acceptance. RideRequestsController.cs:41–48 invokes IBookingService.AcceptAsync. BookingService checks approved fare, route and seats and uses an EF transaction. The caller-to-every-write path and concurrent failure branches still require a full audit.
- Pickup, boarding, drop-off and completion. RideLifecycleController.cs:13–39 maps actions to lifecycle.ApplyAsync. RideLifecyclePolicy requires an active ride and valid booking transitions. The UI recovery and response paths still require a full audit.
- GPS and ETA. RideTrackingController.cs:13–39 maps location, tracking and ETA endpoints to services. GPS samples are validated by the backend. This is request-based tracking in the inspected code.
- Settlement. FareSettlementController.cs:13–32 exposes separate get and finalize endpoints. Completion does not itself prove settlement.
- Realtime. The inspected backend has RideMessage and Notification entities. A search for AddSignalR, MapHub and HubConnection found no implemented SignalR registration or connection. The realtime flow is marked planned.
