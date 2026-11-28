# HumRah Lecture 59 Backend Audit

27 November 2026 · Read-only source audit of the current `main` working tree at `D:\fyp_Humrah`. This is an inventory of source paths, contracts and integration risks. Runtime verification is deferred.

## Executive summary

The backend contains account, offline map and routing, matching, transactional booking, GPS, ETA, navigation, notifications, private messaging and group workflows. **The journey is not API-complete.** The 95 declared actions include tracking, ETA and navigation routes, but no controller action exposes the existing lifecycle start, arrival, boarding, drop-off or completion operations. These operations exist in [RideLifecycleService.cs](../fyp_Humrah/Services/RideManagement/RideLifecycle/RideLifecycleService.cs:60). A source-wide search found only its declaration and interface, with no DI registration or consumer. Driver and booking cancellations have separate API paths. Consequently a normal client cannot drive a new booking through the full journey on this snapshot.

## Source inventory and baseline

The comparable denominator includes application C# files, the solution and project configuration, and the two authored map assets. It excludes the four separately reviewed SQL scripts, generated outputs, dependencies, binary maps and documentation. Functional file labels describe the local responsibility, without implying that every feature using a file is callable. The current tree contains **243 files**, 81 more than the 162-file baseline. Empty files fell from 49 to 20 as earlier placeholders gained implementations. Source structure grew from 89 to 148, functional files from 18 to 68, and partial remained at six. One integration failure has its own classification. Some helpers and response types are classified by responsibility despite their physical directories.

| Category | Total | Implemented | Partial | Structural | Placeholder | Empty | Suspected broken |
|---|---:|---:|---:|---:|---:|---:|---:|
| Configuration | 7 | 0 | 1 | 6 | 0 | 0 | 0 |
| Middleware | 1 | 1 | 0 | 0 | 0 | 0 | 0 |
| Hubs | 1 | 1 | 0 | 0 | 0 | 0 | 0 |
| Models | 31 | 0 | 0 | 31 | 0 | 0 | 0 |
| Helpers | 3 | 3 | 0 | 0 | 0 | 0 | 0 |
| DbContexts | 3 | 0 | 0 | 3 | 0 | 0 | 0 |
| Interfaces | 42 | 0 | 0 | 32 | 0 | 10 | 0 |
| Services | 48 | 36 | 1 | 0 | 0 | 10 | 1 |
| DTOs | 61 | 0 | 0 | 61 | 0 | 0 | 0 |
| Business logic | 8 | 8 | 0 | 0 | 0 | 0 | 0 |
| Other structural | 15 | 0 | 0 | 15 | 0 | 0 | 0 |
| Controllers | 21 | 19 | 2 | 0 | 0 | 0 | 0 |
| Map assets | 2 | 0 | 2 | 0 | 0 | 0 | 0 |
| **Total** | **243** | 68 | 6 | 148 | 0 | 20 | 1 |

## Functional audit

| Module | Source status and flow | Remaining work |
|---|---|---|
| Account, Identity, JWT, session and mode | Signup/login routes in `AuthController` L37/L107, JWT generated in `JwtTokenService.GenerateToken`, bearer validation in `Program.cs`. Rider and Driver use the same account with mode-specific resources. | No refresh-token, reset-password or server-side session revocation routes found. Secure client storage and session restoration are frontend concerns. |
| Profile, preferences, emergency contacts | `ProfileService.GetMyProfileAsync` L28, contacts L189–373, account details and photos L381–814, Rider/Driver preferences L839 onward. Uses User, EmergencyContact, Preference and UserPreference. | Verify owner checks and persisted updates in a dedicated test catalog. Contact management provides groundwork for SOS. |
| Driver verification and vehicles | `DriverVerificationController.Submit` L27, `DriverVerificationService.SubmitDriverVerificationAsync` L142, `DriverVehicleService.GetMyVehiclesAsync` L22 and `UpdateVehicleAsync` L78. Vehicle/doc creation occurs in submission. Files use private storage. | Auto-approval is an FYP simulation. Standalone add/delete vehicle routes are absent. |
| Tiles, map and location search | `TilesController.GetTile` L20 and `MapTileService.GetTile` use read-only SQLite and XYZ-to-TMS. `LocationsController.Search` L29 and `ReverseGeocode` L70 call local `LocationService`. Authored MapLibre page supports POIs and local styles. | Confirm the configured datasets and render without internet. Tile response assumes gzip. Map style hardcodes loopback. |
| OSRM and stopovers | `RoutingController.GetRoutes` L20, `OsrmRoutingService.GetRoutesAsync` L18. Ordered waypoints, legs, GeoJSON, alternatives and optional visual steps. Uses local road data. | Existing adapter limits requests to five intermediate stops. Confirm actual local service and data coverage. |
| Driver publication and Rider planning | `DriverRideController.PublishRide` L36, `DriverRideService.PublishRideAsync`, and `RiderTripPlanController` L36–141. Instant and scheduled records, vehicle/seats and stopovers. | Check DTO mappings and persistence through both modes. |
| Matching and compromises | `RideMatchingService.FindRidesForRiderAsync` and `FindRidersForDriverAsync` filter before the candidate cap. `RouteMatchingService.EvaluateAsync` L65 projects coordinates, checks direction and road detour and calls `MatchingFilterService.GetCompatibleAgreementAsync` to evaluate Driver, Rider and existing passenger preferences. `PreferenceCompatibilityCalculator` contains compromise rules. | Verify conflict cases across multiple riders, corridor ordering and stale previews. |
| Cost, requests and booking | `CostEstimationService`, `CostAllocationService.Allocate` L8, `CostFinalizationService`, `RideRequestService.CreateAsync`, `BookingService.AcceptRequestAsync`. Acceptance locks the ride and updates seats, request, booking, stops, fare and notification inside a transaction. | Verify duplicate acceptance, last-seat race and rollback. Ordinary public matching still calls OSRM in the existing acceptance/request transaction. |
| Lifecycle, cancellation and final fare | `RideLifecycleService` L60–180 implements start, arrival, pickup, drop-off, no-show, completion and cancellation; `RideFareSettlementService.SettleAsync` L39 finalizes fares. Legacy driver/booking cancellations are reachable separately. | **P0:** expose central lifecycle via JWT routes and check parity with legacy cancellations and participant cleanup. |
| GPS, ETA, deviation, reroute and visual guidance | `RideTrackingController` L37–83, `PickupEtaController` L27–51, `RideNavigationController` L26–36. Latest GPS and consent, ETA storage, driver-only route state, deviation counter, ordered stops and visual step projection. | Requires active lifecycle state and the Lecture 49 table. Verify OSRM step geometry and waypoint-limit compatibility. Client triggers the processing loop. |
| SignalR and durable notifications | `Program.cs` L468 onward, `HumRahHub`, `RealtimeService`, `NotificationController` L23–68, `NotificationDeliveryWorker`. Persisted outbox, retries, ACK and unread/read states. | Verify reconnect, expiry, account targeting and unique dedup index. Delivery hints are best effort. |
| Private text messaging | `RideMessagingController` L26–57 and `RideMessagingService` in `MessagingService.cs`. Send writes chat and notification atomically. Participants alone can read, and terminal rides close sending. | No client-generated idempotency key. An ambiguous retry can duplicate a message. |
| Groups and voluntary rotation | `GroupService` L35–646 and `GroupRideAccessService`. Creator/member gates, invitations, templates, schedules and derived occurrences. Scheduled offers use persisted template geometry. | Apply reviewed uniqueness indexes after approval. Confirm group locks and membership-removal race behavior. No automatic driver assignment. |
| History and rating | `ProfileActivityController` L28/L58, `RideRatingsController` L28/L62 and their services. Reads bookings/rides and applies participant/completion gates. | The missing lifecycle HTTP entry points prevent normal clients from generating newly completed records. |
| SOS, live sharing, issue reporting and favourites | `EmergencyService.cs` and `RideSharingService.cs` are empty. ShareRide and IssueReport are structural EF models. No favourite-place API found. | Separate authorized feature work. Live GPS and emergency contact CRUD already exist independently. |

## Workflow and integration findings

1. Driver publishes through `DriverRideService.PublishRideAsync`; Rider creates a plan through `RiderTripPlanController.CreateTripPlan`. Matching runs `RouteMatchingService.EvaluateAsync`, which checks agreement and obtains the fare quote. `RideRequestService.CreateAsync` persists the request and notice. `BookingService.AcceptRequestAsync` rechecks ownership, agreement and the ride version, then allocates seats and locks the fare. The notification worker delivers after commit. The booking unlocks private chat through `RideMessagingService.SendAsync`.
2. The next step is blocked at HTTP journey start. If ride state already exists, tracking, pickup ETA and navigation can be called by eligible participants. Lifecycle source records pickup, drop-off, audit events and fare finalization, but a standard client cannot invoke those actions. History and ratings read persisted terminal records.
3. Group publication adds template and membership validation under a group lock. `VisibleRides` and `VisibleRiderPlans` apply audience rules before limiting candidates. The matching filter and post-OSRM group recheck gate direct match evaluation. Request creation, preview and booking acceptance recheck the actual Rider. `DriverRideController.GetRideById` is owner scoped. Request and booking history remain participant scoped. Group mutations use group-then-ride locking and confirmed history survives membership loss.
4. Empty older group and preference service files declare no competing types. The notification, messaging and group registrations are present. No runtime registration or route activation claim follows from source inspection. The previously observed repeated matching-filter registration warrants cleanup only after confirming the two registration bodies and their consumers.

## Database integration and constraints

| Data area | Registered EF and business evidence | Live verification and gaps |
|---|---|---|
| Identity and profile | `HumrahIdentityDbContext` maps Identity and signup contact to User and EmergencyContact. `customDbContext` maps the same application tables and preferences. | Live uniqueness, concurrency on contact edits and credential storage were not rechecked. Scaffolded alternate context includes a connection configuration warning. |
| Ride, plan, booking, stops and seats | `customDbContext` maps RideShare/Vehicle owner binding; RideRequest/trip-plan association; RideBooking composite request binding; RideSeat and Stopover booking/ride binding. RideShare and RideCostCalculation use rowversion. Seat allocation uses the acceptance transaction and ride lock. | Verify live unique seat rules and all rollback paths. Do not infer database protection for competing seats from rowversion alone. |
| Fare and live tracking | RideCostCalculation, RideLiveStatus and BookingPickupEstimate use persisted decimal distances/costs and nullable fields. GPS and response times are normalized to UTC in tracking/ETA code. | Confirm status literals, precisions and UTC preservation under live SQL. |
| Navigation | EF `RideNavigationState` maps one row per ride with rowversion and FK. `Lecture49_RideNavigationState.sql` prepares the table. | Script application was not verified. Missing table affects navigation as well as Driver opt-out and central lifecycle terminal cleanup. |
| Notification | Notification links to User/RideShare and composite booking/ride and event/ride. Optional FK, retry and ACK properties are nullable. `Lecture52_NotificationIndexes.sql` proposes recipient-key uniqueness and query indexes. | Live dedup index and status acceptance remain unverified. Validate before relying on concurrent outbox inserts. |
| Messaging | RideMessage mapping limits text to 2,000, binds sender/recipient to User and booking/ride to RideBooking. API caps input at 500. Optional `Lecture53_RideMessage_Indexes.sql` supports paging and unread scans. | Verify identity, nullable ReadAt, collation and FK behavior in the approved test catalog. |
| Groups | GroupMembers, GroupInvitation, RideGroup, GroupRoute, GroupRouteStop and GroupSchedule. GroupSchedule references GroupRoute by route/group; RideShare references GroupSchedule by schedule/group. | Prior Lecture 58 read-only catalog evidence confirmed both composite FKs enabled/trusted, nullable group and schedule links, tinyint weekday mask, date/time fields, decimal(9,6) coordinates, varchar(20) visibility/status and zero duplicates. Missing unique indexes for membership, pending invitation, and stop order are prepared in `Lectures54_58_GroupIndexes.sql`. No DDL ran in this audit. |
| Other | Rating is read/written through participant APIs. IssueReport, ShareRide remain model-level here. | No current execution evidence for safety workflows. |

## Security and offline deployment

- JWT protects the hub and ride APIs. The hub uses a canonical positive `sub` identity and a caller's own device group. `RealtimeChanged` is a small `{ resource, serverTime }` hint. It carries no coordinates, chat body or amounts. Group membership is checked in SQL. Booking chat independently requires the original pair. GPS reads depend on current ownership, consent and freshness.
- `POST /hubs/humrah/negotiate` and transport connection `/hubs/humrah` are framework endpoints. Hub methods are `Ping`, `RequestSync`, and `SyncMyDevices`. REST refresh reauthorizes the resource. Exact-path query token support requires avoiding access-token query logging in the hosting stack. JWT diagnostics in `Program.cs` log authentication exception messages and need a deployment logging review.
- Local runtime dependencies are .NET 10, SQL Server, SQLite MBTiles and location data, local OSRM and MapLibre assets. `Program.cs` registers static files before HTTPS redirection. Review the ordering for trusted deployments. Development USB accepts loopback HTTP and an explicitly configured browser origin. IIS or LAN needs a reachable host, trusted HTTPS, correct local data paths and a compatible SignalR transport.
- The authored map page references local assets, but `wwwroot/maps/styles/humrah-light.json` L7–15 points to loopback for glyphs, sprites and tiles. Other devices need reachable asset URLs. No external runtime provider is required by the inspected .NET route/map/notification paths when local data and OSRM are available. This source review does not certify device connectivity, Docker, IIS, Flutter integration or offline rendering.

## Priority and Lecture 61 verification

| Priority | Next step | Later acceptance evidence |
|---|---|---|
| P0 | Expose existing central lifecycle with ownership and consistent cancellation behavior. Review and approve the navigation table script. | Two accounts publish, request, accept, start, track, board, drop off, settle, complete, retrieve history and rate. Verify wrong actor, invalid states and retries. |
| P0 | Validate the deployment catalog and approve necessary uniqueness indexes. | Parallel final-seat acceptance, duplicate invitations, concurrent group removal vs acceptance, duplicate notification, rollback with no SignalR on rollback. |
| P0 | Check local data and OSRM dependencies from the target client. | Air-gapped LAN startup, native JWT, route lookup, POI search, navigation/ETA and reconnect. |
| P1 | Exercise all display and communication paths. | Dashboard, ETA freshness, opt-out, repeated/out-of-order GPS, reroute/cooldown, old step-free route, message privacy and read receipts, delivery retries, unread count, recovery after restart, and multi-device SignalR. |
| P2 | Scope SOS, share links, issue reports, favourites, password recovery and refresh policy. | Each selected feature has an authorized endpoint and persistence/expiry/negative-path checks. |

Suggested order is lifecycle exposure, SQL and local infrastructure verification, one public two-account workflow, then group and realtime regression scenarios. Pursue optional features after the core demo is repeatable.

### Weighted completion estimate

A source-based estimate, explicitly separate from runtime confidence. A score of 1 means the feature family has a callable source path, 0.5 means a material integration or deployment gap, and 0 means the release evidence does not exist. Weighted score is the sum of weight × score.

| Area | Weight | Score | Points |
|---|---:|---:|---:|
| Accounts, profile and driver eligibility | 15 | 1 | 15 |
| Local mapping, geocoding and routing | 15 | 1 | 15 |
| Publishing, planning, matching, fares and booking | 25 | 1 | 25 |
| Lifecycle, tracking, navigation, history and rating | 20 | 0.5 | 10 |
| Realtime, communications and groups | 15 | 1 | 15 |
| Release verification and deployment | 10 | 0 | 0 |
| **Total source-based estimate** | **100** | | **80** |

The 80% estimate is not test coverage or a release-readiness claim. Builds, tests, HTTP smoke tests and SQL scripts were not executed.

## API inventory

All listed controller actions have source implementations. This list does not attest to runtime success. The service/data column identifies the backing feature family. For exact parameter binding and response projection, follow the action reference into the controller and its service. Static map assets and development OpenAPI are separate from the 95 controller actions.

| Method | URL | Controller action and source line | Service and data | Authorization |
|---|---|---|---|---|
| GET | `/api/driver/documents` | `DriverDocumentsController.GetMyDocuments` L28 | DriverDocumentService / DriverDocument, private files | JWT · owner |
| GET | `/api/driver/documents/{documentId:int}` | `DriverDocumentsController.GetDocumentById` L47 | DriverDocumentService / DriverDocument, private files | JWT · owner |
| GET | `/api/driver/documents/{documentId:int}/file` | `DriverDocumentsController.GetDocumentFile` L78 | DriverDocumentService / DriverDocument, private files | JWT · owner |
| POST | `/api/auth/signup` | `AuthController.Signup` L37 | Identity / User, EmergencyContact; me reads claims | Public |
| GET | `/api/auth/me` | `AuthController.GetCurrentUser` L93 | Identity / User, EmergencyContact; me reads claims | JWT |
| POST | `/api/auth/login` | `AuthController.Login` L107 | Identity / User, EmergencyContact; me reads claims | Public |
| POST | `/api/bookings/requests/{requestId:int}/accept` | `BookingController.AcceptRequest` L40 | BookingService / RideBooking, RideSeat, RideShare, RideRequest, Stopover, RideCostCalculation, Notification | JWT · participant or authorized candidate |
| GET | `/api/bookings` | `BookingController.GetMyBookings` L65 | BookingService / RideBooking, RideSeat, RideShare, RideRequest, Stopover, RideCostCalculation, Notification | JWT · participant or authorized candidate |
| GET | `/api/bookings/{bookingId:int}` | `BookingController.GetBooking` L83 | BookingService / RideBooking, RideSeat, RideShare, RideRequest, Stopover, RideCostCalculation, Notification | JWT · participant or authorized candidate |
| PATCH | `/api/bookings/{bookingId:int}/cancel` | `BookingController.CancelBooking` L104 | BookingService / RideBooking, RideSeat, RideShare, RideRequest, Stopover, RideCostCalculation, Notification | JWT · participant or authorized candidate |
| POST | `/api/driver-verification/submit` | `DriverVerificationController.Submit` L27 | DriverVerificationService / User, Vehicle, DriverDocument, private files | JWT · participant or authorized candidate |
| GET | `/api/driver-verification/status` | `DriverVerificationController.GetStatus` L62 | DriverVerificationService / User, Vehicle, DriverDocument, private files | JWT · participant or authorized candidate |
| POST | `/api/driver/rides` | `DriverRideController.PublishRide` L36 | DriverRideService / RideShare, Stopover, RideSeat, JourneyPreference, Vehicle, group tables, Notification | JWT · owner |
| GET | `/api/driver/rides` | `DriverRideController.GetMyRides` L64 | DriverRideService / RideShare, Stopover, RideSeat, JourneyPreference, Vehicle, group tables, Notification | JWT · owner |
| GET | `/api/driver/rides/{rideId:int}` | `DriverRideController.GetRideById` L81 | DriverRideService / RideShare, Stopover, RideSeat, JourneyPreference, Vehicle, group tables, Notification | JWT · owner |
| PUT | `/api/driver/rides/{rideId:int}` | `DriverRideController.UpdateRide` L110 | DriverRideService / RideShare, Stopover, RideSeat, JourneyPreference, Vehicle, group tables, Notification | JWT · owner |
| PATCH | `/api/driver/rides/{rideId:int}/cancel` | `DriverRideController.CancelRide` L142 | DriverRideService / RideShare, Stopover, RideSeat, JourneyPreference, Vehicle, group tables, Notification | JWT · owner |
| GET | `/api/driver/vehicles` | `DriverVehiclesController.GetMyVehicles` L29 | DriverVehicleService / Vehicle, RideShare | JWT · owner |
| GET | `/api/driver/vehicles/{vehicleId:int}` | `DriverVehiclesController.GetVehicleById` L51 | DriverVehicleService / Vehicle, RideShare | JWT · owner |
| PUT | `/api/driver/vehicles/{vehicleId:int}` | `DriverVehiclesController.UpdateVehicle` L85 | DriverVehicleService / Vehicle, RideShare | JWT · owner |
| GET | `/api/locations/search` | `LocationsController.Search` L29 | LocationService / local SQLite | JWT |
| GET | `/api/locations/reverse` | `LocationsController.ReverseGeocode` L70 | LocationService / local SQLite | JWT |
| POST | `/api/groups` | `GroupsController.Create` L22 | GroupService / group tables, RideShare, Notification | JWT · member/creator/recipient |
| GET | `/api/groups` | `GroupsController.Mine` L26 | GroupService / group tables, RideShare, Notification | JWT · member/creator/recipient |
| GET | `/api/groups/{groupId:int}` | `GroupsController.Get` L30 | GroupService / group tables, RideShare, Notification | JWT · member/creator/recipient |
| PUT | `/api/groups/{groupId:int}` | `GroupsController.Update` L34 | GroupService / group tables, RideShare, Notification | JWT · member/creator/recipient |
| POST | `/api/groups/{groupId:int}/leave` | `GroupsController.Leave` L38 | GroupService / group tables, RideShare, Notification | JWT · member/creator/recipient |
| DELETE | `/api/groups/{groupId:int}/members/{memberUserId:int}` | `GroupsController.Remove` L42 | GroupService / group tables, RideShare, Notification | JWT · member/creator/recipient |
| POST | `/api/groups/{groupId:int}/deactivate` | `GroupsController.Deactivate` L47 | GroupService / group tables, RideShare, Notification | JWT · member/creator/recipient |
| POST | `/api/groups/{groupId:int}/invitations` | `GroupsController.Invite` L51 | GroupService / group tables, RideShare, Notification | JWT · member/creator/recipient |
| GET | `/api/groups/invitations` | `GroupsController.Invitations` L55 | GroupService / group tables, RideShare, Notification | JWT · member/creator/recipient |
| POST | `/api/groups/invitations/{invitationId:int}/accept` | `GroupsController.Accept` L59 | GroupService / group tables, RideShare, Notification | JWT · member/creator/recipient |
| POST | `/api/groups/invitations/{invitationId:int}/reject` | `GroupsController.Reject` L63 | GroupService / group tables, RideShare, Notification | JWT · member/creator/recipient |
| POST | `/api/groups/{groupId:int}/routes` | `GroupsController.CreateRoute` L67 | GroupService / group tables, RideShare, Notification | JWT · member/creator/recipient |
| GET | `/api/groups/{groupId:int}/routes` | `GroupsController.Routes` L72 | GroupService / group tables, RideShare, Notification | JWT · member/creator/recipient |
| POST | `/api/groups/{groupId:int}/routes/{routeId:int}/deactivate` | `GroupsController.DeactivateRoute` L76 | GroupService / group tables, RideShare, Notification | JWT · member/creator/recipient |
| POST | `/api/groups/{groupId:int}/schedules` | `GroupsController.CreateSchedule` L81 | GroupService / group tables, RideShare, Notification | JWT · member/creator/recipient |
| GET | `/api/groups/{groupId:int}/schedules` | `GroupsController.Schedules` L86 | GroupService / group tables, RideShare, Notification | JWT · member/creator/recipient |
| POST | `/api/groups/{groupId:int}/schedules/{scheduleId:int}/deactivate` | `GroupsController.DeactivateSchedule` L90 | GroupService / group tables, RideShare, Notification | JWT · member/creator/recipient |
| GET | `/api/groups/{groupId:int}/schedules/{scheduleId:int}/occurrences` | `GroupsController.Occurrences` L95 | GroupService / group tables, RideShare, Notification | JWT · member/creator/recipient |
| GET | `/api/notifications` | `NotificationController.Get` L23 | NotificationService / Notification | JWT · owner |
| GET | `/api/notifications/unread-count` | `NotificationController.GetUnreadCount` L31 | NotificationService / Notification | JWT · owner |
| GET | `/api/notifications/{id:int}` | `NotificationController.GetById` L40 | NotificationService / Notification | JWT · owner |
| PATCH | `/api/notifications/{id:int}/acknowledge` | `NotificationController.Acknowledge` L47 | NotificationService / Notification | JWT · owner |
| PATCH | `/api/notifications/{id:int}/read` | `NotificationController.MarkRead` L58 | NotificationService / Notification | JWT · owner |
| PATCH | `/api/notifications/read-all` | `NotificationController.MarkAllRead` L68 | NotificationService / Notification | JWT · owner |
| POST | `/api/rides/{rideId:int}/tracking/pickup-eta/refresh` | `PickupEtaController.Refresh` L27 | PickupEtaService / BookingPickupEstimate, RideLiveStatus, Stopover, RideEvent, RideBooking, RideShare, Notification | JWT · owning Driver |
| GET | `/api/rides/{rideId:int}/tracking/pickup-eta` | `PickupEtaController.Get` L40 | PickupEtaService / BookingPickupEstimate, RideLiveStatus, Stopover, RideEvent, RideBooking, RideShare, Notification | JWT · participant or authorized candidate |
| POST | `/api/rides/{rideId:int}/tracking/driver-stops/{stopId:int}/complete` | `PickupEtaController.CompleteDriverStop` L51 | PickupEtaService / BookingPickupEstimate, RideLiveStatus, Stopover, RideEvent, RideBooking, RideShare, Notification | JWT · owning Driver |
| GET | `/api/profile/rider/activity` | `ProfileActivityController.GetRiderActivity` L28 | ProfileActivityService / User, RideShare, RideBooking, Rating | JWT · owner |
| GET | `/api/profile/driver/activity` | `ProfileActivityController.GetDriverActivity` L58 | ProfileActivityService / User, RideShare, RideBooking, Rating | JWT · owner |
| GET | `/api/profile/me` | `ProfileController.GetMyProfile` L22 | ProfileService / User, EmergencyContact, Preference, UserPreference, private files | JWT · owner |
| PUT | `/api/profile/personal` | `ProfileController.UpdatePersonalInfo` L43 | ProfileService / User, EmergencyContact, Preference, UserPreference, private files | JWT · owner |
| GET | `/api/profile/emergency-contacts` | `ProfileController.GetEmergencyContacts` L69 | ProfileService / User, EmergencyContact, Preference, UserPreference, private files | JWT · owner |
| POST | `/api/profile/emergency-contacts` | `ProfileController.AddEmergencyContact` L83 | ProfileService / User, EmergencyContact, Preference, UserPreference, private files | JWT · owner |
| PUT | `/api/profile/emergency-contacts/{contactId:int}` | `ProfileController.UpdateEmergencyContact` L120 | ProfileService / User, EmergencyContact, Preference, UserPreference, private files | JWT · owner |
| DELETE | `/api/profile/emergency-contacts/{contactId:int}` | `ProfileController.DeleteEmergencyContact` L134 | ProfileService / User, EmergencyContact, Preference, UserPreference, private files | JWT · owner |
| PATCH | `/api/profile/emergency-contacts/{contactId:int}/primary` | `ProfileController.SetPrimaryEmergencyContact` L147 | ProfileService / User, EmergencyContact, Preference, UserPreference, private files | JWT · owner |
| PUT | `/api/profile/email` | `ProfileController.UpdateEmail` L184 | ProfileService / User, EmergencyContact, Preference, UserPreference, private files | JWT · owner |
| PUT | `/api/profile/phone` | `ProfileController.UpdatePhoneNumber` L235 | ProfileService / User, EmergencyContact, Preference, UserPreference, private files | JWT · owner |
| POST | `/api/profile/email` | `ProfileController.AddEmail` L281 | ProfileService / User, EmergencyContact, Preference, UserPreference, private files | JWT · owner |
| POST | `/api/profile/phone` | `ProfileController.AddPhone` L319 | ProfileService / User, EmergencyContact, Preference, UserPreference, private files | JWT · owner |
| PUT | `/api/profile/password` | `ProfileController.ChangePassword` L360 | ProfileService / User, EmergencyContact, Preference, UserPreference, private files | JWT · owner |
| PUT | `/api/profile/photo` | `ProfileController.UploadProfilePhoto` L409 | ProfileService / User, EmergencyContact, Preference, UserPreference, private files | JWT · owner |
| GET | `/api/profile/photo` | `ProfileController.GetProfilePhoto` L450 | ProfileService / User, EmergencyContact, Preference, UserPreference, private files | JWT · owner |
| GET | `/api/profile/rider/preferences` | `ProfileController.GetRiderPreferences` L470 | ProfileService / User, EmergencyContact, Preference, UserPreference, private files | JWT · owner |
| PUT | `/api/profile/rider/preferences` | `ProfileController.SaveRiderPreferences` L484 | ProfileService / User, EmergencyContact, Preference, UserPreference, private files | JWT · owner |
| GET | `/api/profile/driver/preferences` | `ProfileController.GetDriverPreferences` L514 | ProfileService / User, EmergencyContact, Preference, UserPreference, private files | JWT · owner |
| PUT | `/api/profile/driver/preferences` | `ProfileController.SaveDriverPreferences` L528 | ProfileService / User, EmergencyContact, Preference, UserPreference, private files | JWT · owner |
| GET | `/api/matching/rider/{tripPlanId:int}/rides` | `RideMatchingController.FindRides` L36 | RideMatchingService / RideShare, RiderTripPlan, RideSeat, preferences, groups, OSRM | JWT · participant or authorized candidate |
| GET | `/api/matching/driver/{rideId:int}/riders` | `RideMatchingController.FindRiders` L59 | RideMatchingService / RideShare, RiderTripPlan, RideSeat, preferences, groups, OSRM | JWT · participant or authorized candidate |
| GET | `/api/messages/conversations` | `RideMessagingController.GetConversations` L26 | RideMessagingService / RideMessage, RideBooking, RideShare, Notification | JWT · participant or authorized candidate |
| GET | `/api/messages/rides/{rideId:int}/bookings/{bookingId:int}` | `RideMessagingController.GetMessages` L37 | RideMessagingService / RideMessage, RideBooking, RideShare, Notification | JWT · participant or authorized candidate |
| POST | `/api/messages/rides/{rideId:int}/bookings/{bookingId:int}` | `RideMessagingController.Send` L48 | RideMessagingService / RideMessage, RideBooking, RideShare, Notification | JWT · participant or authorized candidate |
| PATCH | `/api/messages/rides/{rideId:int}/bookings/{bookingId:int}/read` | `RideMessagingController.MarkRead` L57 | RideMessagingService / RideMessage, RideBooking, RideShare, Notification | JWT · participant or authorized candidate |
| POST | `/api/rides/{rideId:int}/tracking/navigation/process` | `RideNavigationController.Process` L26 | RideNavigationService / RideNavigationState, RideShare, RideLiveStatus, Stopover, RideBooking, BookingPickupEstimate | JWT · owning Driver |
| GET | `/api/rides/{rideId:int}/tracking/navigation` | `RideNavigationController.Get` L36 | RideNavigationService / RideNavigationState, RideShare, RideLiveStatus, Stopover, RideBooking, BookingPickupEstimate | JWT · owning Driver |
| GET | `/api/ratings/bookings/{bookingId:int}/mine` | `RideRatingsController.GetMyRatingStatus` L28 | RideRatingService / Rating, User, RideBooking, RideShare | JWT · participant or authorized candidate |
| POST | `/api/ratings/bookings/{bookingId:int}` | `RideRatingsController.SubmitRating` L62 | RideRatingService / Rating, User, RideBooking, RideShare | JWT · participant or authorized candidate |
| POST | `/api/ride-requests` | `RideRequestController.Create` L38 | RideRequestService / RideRequest, RideShare, RiderTripPlan, RideCostCalculation, Notification | JWT · participant or authorized candidate |
| GET | `/api/ride-requests` | `RideRequestController.GetMyRequests` L68 | RideRequestService / RideRequest, RideShare, RiderTripPlan, RideCostCalculation, Notification | JWT · participant or authorized candidate |
| GET | `/api/ride-requests/{requestId:int}` | `RideRequestController.GetById` L119 | RideRequestService / RideRequest, RideShare, RiderTripPlan, RideCostCalculation, Notification | JWT · participant or authorized candidate |
| GET | `/api/ride-requests/{requestId:int}/preview` | `RideRequestController.Preview` L140 | RideRequestService / RideRequest, RideShare, RiderTripPlan, RideCostCalculation, Notification | JWT · participant or authorized candidate |
| PATCH | `/api/ride-requests/{requestId:int}/reject` | `RideRequestController.Reject` L163 | RideRequestService / RideRequest, RideShare, RiderTripPlan, RideCostCalculation, Notification | JWT · participant or authorized candidate |
| PATCH | `/api/ride-requests/{requestId:int}/cancel` | `RideRequestController.Cancel` L187 | RideRequestService / RideRequest, RideShare, RiderTripPlan, RideCostCalculation, Notification | JWT · participant or authorized candidate |
| POST | `/api/rider/trip-plans` | `RiderTripPlanController.CreateTripPlan` L36 | RiderTripPlanService / RiderTripPlan, JourneyPreference | JWT · owner |
| GET | `/api/rider/trip-plans` | `RiderTripPlanController.GetMyTripPlans` L64 | RiderTripPlanService / RiderTripPlan, JourneyPreference | JWT · owner |
| GET | `/api/rider/trip-plans/{tripPlanId:int}` | `RiderTripPlanController.GetTripPlanById` L81 | RiderTripPlanService / RiderTripPlan, JourneyPreference | JWT · owner |
| PUT | `/api/rider/trip-plans/{tripPlanId:int}` | `RiderTripPlanController.UpdateTripPlan` L110 | RiderTripPlanService / RiderTripPlan, JourneyPreference | JWT · owner |
| PATCH | `/api/rider/trip-plans/{tripPlanId:int}/cancel` | `RiderTripPlanController.CancelTripPlan` L141 | RiderTripPlanService / RiderTripPlan, JourneyPreference | JWT · owner |
| PUT | `/api/rides/{rideId:int}/tracking/sharing` | `RideTrackingController.SetSharing` L37 | RideTrackingService / RideLiveStatus, RideShare, RideBooking, ETA/navigation cleanup | JWT · participant or authorized candidate |
| POST | `/api/rides/{rideId:int}/tracking/location` | `RideTrackingController.UpdateLocation` L60 | RideTrackingService / RideLiveStatus, RideShare, RideBooking, ETA/navigation cleanup | JWT · participant or authorized candidate |
| GET | `/api/rides/{rideId:int}/tracking` | `RideTrackingController.GetTracking` L83 | RideTrackingService / RideLiveStatus, RideShare, RideBooking, ETA/navigation cleanup | JWT · participant or authorized candidate |
| POST | `/api/routing/routes` | `RoutingController.GetRoutes` L20 | OsrmRoutingService / local OSRM | JWT |
| GET | `/api/tiles/{zoom:int}/{x:int}/{y:int}.pbf` | `TilesController.GetTile` L20 | MapTileService / SQLite MBTiles | Public |

## Complete source file inventory

### API request and response contracts

These action families supplement the route table. Route IDs, query parameters and cancellation tokens are bound by the referenced actions. JSON bodies are listed where present.

| Controller | Request bodies | Main success payloads |
|---|---|---|
| Auth | `SignupRequestDto`, `LoginRequestDto` | Auth response with access token on signup/login, claims projection on me |
| Profile | `UpdatePersonalInfoDto`, `AddEmergencyContactDto`, `UpdateEmailDto`, `UpdatePhoneNumberDto`, `ChangePasswordDto`, multipart `IFormFile image`, `SaveRiderPreferencesDto`, `SaveDriverPreferencesDto` | Profile DTO, contacts/preferences collections, photo file or operation-specific mutation result |
| ProfileActivity | — | `ActivityOverviewDto` |
| DriverVerification | Multipart `DriverVerificationRequestDto` | Submission result or `DriverVerificationStatusDto` |
| DriverVehicles and DriverDocuments | `UpdateVehicleDto` for vehicle update | `VehicleDto`, `DriverDocumentDto`, collections or document stream |
| DriverRide | `PublishRideRequestDto`, `UpdateRideRequestDto`, `CancelRideRequestDto` | `DriverRideResponseDto`, collection or cancellation result |
| RiderTripPlan | `CreateTripPlanDto` for create/update | `TripPlanResponseDto`, collection or cancellation result |
| RideMatching | Route IDs and query only | `RideMatchingResponseDto` |
| RideRequest | `CreateRideRequestDto` | `RideRequestResponseDto`, collection, `RideMatchDto` preview or mutation result |
| Booking | `AcceptBookingDto` | `BookingResponseDto`, collection or cancellation result |
| RideRatings | `SubmitRideRatingDto` | `RatingStatusDto` or submission result |
| Routing, Locations and Tiles | Routing uses `RouteRequestDto`; locations use query; tiles use XYZ path | `RouteResponseDto`, location lookup results or binary vector tile |
| RideTracking | `LocationSharingDto`, `LocationUpdateDto` | `ParticipantLocationDto` for updates and `RideTrackingDto` for read |
| PickupEta and RideNavigation | Route IDs only | `PickupEtaDto` or `NavigationDto` with optional visual guidance |
| Notification | Route IDs and paging query only | `NotificationPageDto`, `NotificationDto`, unread-count projection or empty mutation response |
| RideMessaging | `SendRideMessageDto`, `MarkMessagesReadDto` | `ConversationPageDto`, message history page, `RideMessageDto` or empty read response |
| Groups | `CreateGroupDto`, `GroupInviteDto`, `CreateGroupRouteDto`, `CreateGroupScheduleDto` | `GroupDto`, `GroupInvitationDto`, `GroupRouteDto`, `GroupScheduleDto`, `GroupOccurrenceDto`, collections or empty mutation response |

### Inventory entries

Method/declaration locations are source anchors, not assertions that all listed definitions execute. Config and static asset rows give line counts where declarations do not apply.

| No. | Relative path | Category | Status | Source anchors |
|---:|---|---|---|---|
| 1 | `fyp_Humrah/efpt.config.json` | Configuration | Structural | 162 lines |
| 2 | `fyp_Humrah/Program.cs` | Configuration | Partial | 587 lines |
| 3 | `fyp_Humrah/fyp_Humrah.csproj` | Configuration | Structural | 29 lines |
| 4 | `fyp_Humrah/Middleware/GlobalExceptionHandler.cs` | Middleware | Implemented | 6:GlobalExceptionHandler, 11:GlobalExceptionHandler, 17:TryHandleAsync |
| 5 | `fyp_Humrah/Hubs/HumRahHub.cs` | Hubs | Implemented | 12:HumRahHub, 18:HumRahHub, 43:OnConnectedAsync, 63:OnDisconnectedAsync |
| 6 | `fyp_Humrah/Models/Vehicle.cs` | Models | Structural | 6:Vehicle |
| 7 | `fyp_Humrah/Models/UserPreference.cs` | Models | Structural | 6:UserPreference |
| 8 | `fyp_Humrah/Models/User.cs` | Models | Structural | 6:User |
| 9 | `fyp_Humrah/Models/Stopover.cs` | Models | Structural | 6:Stopover |
| 10 | `fyp_Humrah/Models/ShareRide.cs` | Models | Structural | 6:ShareRide |
| 11 | `fyp_Humrah/Models/RideShare.cs` | Models | Structural | 6:RideShare |
| 12 | `fyp_Humrah/Models/RideSeat.cs` | Models | Structural | 6:RideSeat |
| 13 | `fyp_Humrah/Models/RiderTripPlan.cs` | Models | Structural | 6:RiderTripPlan |
| 14 | `fyp_Humrah/Models/RideRequest.cs` | Models | Structural | 6:RideRequest |
| 15 | `fyp_Humrah/Models/RideNavigationState.cs` | Models | Structural | 5:RideNavigationState |
| 16 | `fyp_Humrah/Models/RideMessage.cs` | Models | Structural | 6:RideMessage |
| 17 | `fyp_Humrah/Models/RideLiveStatus.cs` | Models | Structural | 6:RideLiveStatus |
| 18 | `fyp_Humrah/Models/RideGroup.cs` | Models | Structural | 6:RideGroup |
| 19 | `fyp_Humrah/Models/RideEvent.cs` | Models | Structural | 6:RideEvent |
| 20 | `fyp_Humrah/Models/RideCostCalculation.cs` | Models | Structural | 6:RideCostCalculation |
| 21 | `fyp_Humrah/Models/RideBooking.cs` | Models | Structural | 6:RideBooking |
| 22 | `fyp_Humrah/Models/Rating.cs` | Models | Structural | 6:Rating |
| 23 | `fyp_Humrah/Models/Preference.cs` | Models | Structural | 6:Preference |
| 24 | `fyp_Humrah/Models/Notification.cs` | Models | Structural | 6:Notification |
| 25 | `fyp_Humrah/Models/JourneyPreference.cs` | Models | Structural | 6:JourneyPreference |
| 26 | `fyp_Humrah/Models/IssueReport.cs` | Models | Structural | 6:IssueReport |
| 27 | `fyp_Humrah/appsettings.Development.json` | Configuration | Structural | 8 lines |
| 28 | `fyp_Humrah/appsettings.json` | Configuration | Structural | 67 lines |
| 29 | `fyp_Humrah/Authentication/SignalRUserIdProvider.cs` | Helpers | Implemented | 8:SignalRUserIdProvider, 10:GetUserId |
| 30 | `fyp_Humrah/Models/Identity/HumrahIdentityUser.cs` | Models | Structural | 4:HumrahIdentityUser |
| 31 | `fyp_Humrah/Models/GroupSchedule.cs` | Models | Structural | 6:GroupSchedule |
| 32 | `fyp_Humrah/Models/GroupRouteStop.cs` | Models | Structural | 6:GroupRouteStop |
| 33 | `fyp_Humrah/Models/GroupRoute.cs` | Models | Structural | 6:GroupRoute |
| 34 | `fyp_Humrah/Models/GroupMember.cs` | Models | Structural | 6:GroupMember |
| 35 | `fyp_Humrah/Models/GroupInvitation.cs` | Models | Structural | 6:GroupInvitation |
| 36 | `fyp_Humrah/Models/fyp_HumrahContext.cs` | DbContexts | Structural | 9:fyp_HumrahContext, 11:fyp_HumrahContext, 15:fyp_HumrahContext |
| 37 | `fyp_Humrah/Models/EmergencyContact.cs` | Models | Structural | 6:EmergencyContact |
| 38 | `fyp_Humrah/Models/DriverDocument.cs` | Models | Structural | 6:DriverDocument |
| 39 | `fyp_Humrah/Models/BookingPickupEstimate.cs` | Models | Structural | 6:BookingPickupEstimate |
| 40 | `fyp_Humrah/Services/Groups/IGroupService.cs` | Interfaces | Structural | 5:IGroupService |
| 41 | `fyp_Humrah/Services/Groups/GroupService.cs` | Services | Implemented | 14:GroupService, 22:GroupService, 35:CreateAsync, 64:GetMineAsync |
| 42 | `fyp_Humrah/Services/Groups/GroupRideAccessService.cs` | Services | Implemented | 11:GroupRideAccessService, 14:GroupRideAccessService, 16:MatchSnapshot, 20:PrepareMatchAsync |
| 43 | `fyp_Humrah/DTOs/Authentication/SignupRequestDto.cs` | DTOs | Structural | 4:SignupRequestDto |
| 44 | `fyp_Humrah/DTOs/Authentication/LoginRequestDto.cs` | DTOs | Structural | 6:LoginRequestDto |
| 45 | `fyp_Humrah/DTOs/Authentication/EmergencyContactRequestDto.cs` | DTOs | Structural | 5:EmergencyContactRequestDto |
| 46 | `fyp_Humrah/DTOs/Profile/UpdatePhoneNumberDto.cs` | DTOs | Structural | 6:UpdatePhoneNumberDto |
| 47 | `fyp_Humrah/DTOs/Profile/UpdatePersonalInfoDto.cs` | DTOs | Structural | 6:UpdatePersonalInfoDto |
| 48 | `fyp_Humrah/DTOs/Profile/UpdateEmailDto.cs` | DTOs | Structural | 6:UpdateEmailDto |
| 49 | `fyp_Humrah/DTOs/Profile/SaveRiderPreferencesDto.cs` | DTOs | Structural | 3:SaveRiderPreferencesDto, 8:RiderPreferenceValueDto |
| 50 | `fyp_Humrah/DTOs/Profile/SaveDriverPreferencesDto.cs` | DTOs | Structural | 6:SaveDriverPreferencesDto, 13:DriverPreferenceValueDto |
| 51 | `fyp_Humrah/DTOs/Profile/RiderPreferenceDto.cs` | DTOs | Structural | 3:RiderPreferenceDto |
| 52 | `fyp_Humrah/DTOs/Profile/ProfileCompletionDto.cs` | DTOs | Structural | 4:ProfileCompletionDto, 8:new |
| 53 | `fyp_Humrah/DTOs/Profile/MyProfileDto.cs` | DTOs | Structural | 3:MyProfileDto, 24:new |
| 54 | `fyp_Humrah/DTOs/Profile/EmergencyContactDto.cs` | DTOs | Structural | 3:EmergencyContactDto |
| 55 | `fyp_Humrah/DTOs/Profile/DriverPreferenceDto.cs` | DTOs | Structural | 4:DriverPreferenceDto |
| 56 | `fyp_Humrah/DTOs/Profile/DriverEligibilityDto.cs` | DTOs | Structural | 3:DriverEligibilityDto, 13:new |
| 57 | `fyp_Humrah/DTOs/Profile/ChangePasswordDto.cs` | DTOs | Structural | 4:ChangePasswordDto |
| 58 | `fyp_Humrah/DTOs/Profile/AddEmergencyContactResult.cs` | DTOs | Structural | 4:AddEmergencyContactResult |
| 59 | `fyp_Humrah/DTOs/Profile/AddEmergencyContactDto.cs` | DTOs | Structural | 6:AddEmergencyContactDto |
| 60 | `fyp_Humrah/Services/Verification/VehicleVerification/VehicleVerificationService.cs` | Services | Empty | 0 lines |
| 61 | `fyp_Humrah/Services/Verification/VehicleVerification/IVehicleVerificationService.cs` | Interfaces | Empty | 0 lines |
| 62 | `fyp_Humrah/DTOs/ProfileActivity/ActivityOverviewDto.cs` | DTOs | Structural | 5:ActivityOverviewDto, 17:new, 19:new, 23:RideHistoryItemDto |
| 63 | `fyp_Humrah/DTOs/Vehicle/VehicleDto.cs` | DTOs | Structural | 4:VehicleDto |
| 64 | `fyp_Humrah/DTOs/Vehicle/UpdateVehicleDto.cs` | DTOs | Structural | 6:UpdateVehicleDto |
| 65 | `fyp_Humrah/DTOs/DriverRide/PublishRideRequestDto.cs` | DTOs | Structural | 6:PublishRideRequestDto, 67:DriverStopoverDto, 79:RidePreferenceInputDto |
| 66 | `fyp_Humrah/DTOs/DriverRide/DriverRideResponseDto.cs` | DTOs | Structural | 5:DriverRideResponseDto, 71:RideStopoverResponseDto |
| 67 | `fyp_Humrah/DTOs/Notifications/NotificationOptions.cs` | DTOs | Structural | 3:NotificationOptions |
| 68 | `fyp_Humrah/DTOs/Notifications/NotificationDto.cs` | DTOs | Structural | 4:NotificationDto, 19:NotificationPageDto, 21:new, 27:CreateNotificationDto |
| 69 | `fyp_Humrah/DTOs/Matching/RouteProjectionDto.cs` | DTOs | Structural | 5:RouteProjectionDto, 24:OrderedRouteMatchDto |
| 70 | `fyp_Humrah/DTOs/Matching/RideMatchDto.cs` | DTOs | Structural | 5:RideMatchDto, 104:RideMatchingResponseDto |
| 71 | `fyp_Humrah/DTOs/Matching/MatchScoreCalculator.cs` | Business logic | Implemented | 3:MatchScoreCalculator, 5:Calculate |
| 72 | `fyp_Humrah/DTOs/Matching/MatchingOptions.cs` | DTOs | Structural | 3:MatchingOptions |
| 73 | `fyp_Humrah/Services/Verification/VehicleManagement/VehicleService.cs` | Services | Empty | 0 lines |
| 74 | `fyp_Humrah/DTOs/Messaging/RideMessageDto.cs` | DTOs | Structural | 7:SendRideMessageDto, 16:MarkMessagesReadDto, 22:RideMessageDto, 37:RideMessagePageDto |
| 75 | `fyp_Humrah/Services/Verification/VehicleManagement/IVehicleService.cs` | Interfaces | Empty | 0 lines |
| 76 | `fyp_Humrah/Services/GroupManagement/GroupSchedule/IGroupScheduleService.cs` | Interfaces | Empty | 0 lines |
| 77 | `fyp_Humrah/Services/GroupManagement/GroupSchedule/GroupScheduleService.cs` | Services | Empty | 0 lines |
| 78 | `fyp_Humrah/Services/Verification/DriverVerification/IDriverVerificationService.cs` | Interfaces | Structural | 6:IDriverVerificationService |
| 79 | `fyp_Humrah/Services/Verification/DriverVerification/DriverVerificationService.cs` | Services | Partial | 10:DriverVerificationService, 17:DriverVerificationService, 45:CanSubmitAsync, 117:GetStatusAsync |
| 80 | `fyp_Humrah/DTOs/CostSharing/FareQuoteDto.cs` | DTOs | Structural | 3:FareQuoteDto |
| 81 | `fyp_Humrah/DTOs/CostSharing/CostSharingOptions.cs` | DTOs | Structural | 3:CostSharingOptions |
| 82 | `fyp_Humrah/DTOs/CostSharing/CostAllocationDto.cs` | DTOs | Structural | 4:PassengerCostInputDto, 23:CostSegmentDto, 44:PassengerCostDto, 66:CostAllocationResultDto |
| 83 | `fyp_Humrah/DTOs/DriverDocuments/DriverDocumentDto.cs` | DTOs | Structural | 4:DriverDocumentDto |
| 84 | `fyp_Humrah/Data/IdentityEntities/SignupEmergencyContact.cs` | Models | Structural | 3:SignupEmergencyContact |
| 85 | `fyp_Humrah/DTOs/Routing/RouteStepDto.cs` | DTOs | Structural | 3:RouteStepDto, 19:new, 20:new |
| 86 | `fyp_Humrah/Data/HumrahIdentityDbContext.cs` | DbContexts | Structural | 9:HumrahIdentityDbContext, 11:HumrahIdentityDbContext |
| 87 | `fyp_Humrah/DTOs/Routing/RouteResponseDto.cs` | DTOs | Structural | 3:RouteResponseDto, 20:RouteOptionDto, 40:RouteGeometryDto, 49:RouteLegDto |
| 88 | `fyp_Humrah/Data/customDbContext.cs` | DbContexts | Structural | 8:customDbContext, 10:customDbContext |
| 89 | `fyp_Humrah/DTOs/Routing/RouteRequestDto.cs` | DTOs | Structural | 3:RouteRequestDto |
| 90 | `fyp_Humrah/DTOs/Routing/CoordinateDto.cs` | DTOs | Structural | 3:CoordinateDto |
| 91 | `fyp_Humrah/DTOs/Locations/LocationDto.cs` | DTOs | Structural | 3:LocationDto |
| 92 | `fyp_Humrah/BusinessLogic/Matching/VisualGuidanceCalculator.cs` | Business logic | Implemented | 6:VisualGuidanceCalculator, 13:new, 22:new, 29:IsValid |
| 93 | `fyp_Humrah/BusinessLogic/Matching/RoutePath.cs` | Business logic | Implemented | 5:RoutePath, 29:Create, 89:PointAt, 160:Slice |
| 94 | `fyp_Humrah/BusinessLogic/Matching/PreferenceCompatibilityCalculator.cs` | Business logic | Implemented | 5:PreferenceCompatibilityCalculator, 8:AreCompatible, 106:IsGroupCompatible |
| 95 | `fyp_Humrah/BusinessLogic/Matching/PointToRouteCalculator.cs` | Business logic | Implemented | 7:PointToRouteCalculator |
| 96 | `fyp_Humrah/BusinessLogic/Matching/NavigationProgressCalculator.cs` | Business logic | Implemented | 5:NavigationProjection, 12:NavigationProgressCalculator, 37:GetLength, 49:Project |
| 97 | `fyp_Humrah/Services/VehicleManagement/VehicleUpdateResult.cs` | Other structural | Structural | 4:VehicleUpdateResult |
| 98 | `fyp_Humrah/Services/VehicleManagement/IDriverVehicleService.cs` | Interfaces | Structural | 6:IDriverVehicleService |
| 99 | `fyp_Humrah/Services/VehicleManagement/DriverVehicleService.cs` | Services | Implemented | 8:DriverVehicleService, 13:DriverVehicleService, 22:GetMyVehiclesAsync, 49:GetVehicleByIdAsync |
| 100 | `fyp_Humrah/Services/GroupManagement/GroupRoute/IGroupRouteService.cs` | Interfaces | Empty | 0 lines |
| 101 | `fyp_Humrah/Services/GroupManagement/GroupRoute/GroupRouteService.cs` | Services | Empty | 0 lines |
| 102 | `fyp_Humrah/BusinessLogic/Geospatial/DistanceCalculator.cs` | Business logic | Implemented | 3:DistanceCalculator, 9:IsValidCoordinate, 42:CalculateMeters |
| 103 | `fyp_Humrah/DTOs/Booking/BookingResponseDto.cs` | DTOs | Structural | 3:BookingResponseDto |
| 104 | `fyp_Humrah/DTOs/Booking/AcceptBookingDto.cs` | DTOs | Structural | 5:AcceptBookingDto |
| 105 | `fyp_Humrah/Controllers/TilesController.cs` | Controllers | Partial | 9:TilesController, 14:TilesController, 20:GetTile |
| 106 | `fyp_Humrah/Controllers/RoutingController.cs` | Controllers | Implemented | 9:RoutingController, 13:RoutingController, 20:GetRoutes |
| 107 | `fyp_Humrah/Controllers/RideTrackingController.cs` | Controllers | Implemented | 21:RideTrackingController, 25:RideTrackingController, 37:SetSharing, 60:UpdateLocation |
| 108 | `fyp_Humrah/Controllers/RiderTripPlanController.cs` | Controllers | Implemented | 19:RiderTripPlanController, 24:RiderTripPlanController, 36:CreateTripPlan, 64:GetMyTripPlans |
| 109 | `fyp_Humrah/Controllers/RideRequestController.cs` | Controllers | Implemented | 22:RideRequestController, 26:RideRequestController, 38:Create, 68:GetMyRequests |
| 110 | `fyp_Humrah/Controllers/RideRatingsController.cs` | Controllers | Implemented | 13:RideRatingsController, 17:RideRatingsController, 28:GetMyRatingStatus, 62:SubmitRating |
| 111 | `fyp_Humrah/Controllers/RideNavigationController.cs` | Controllers | Implemented | 15:RideNavigationController, 19:RideNavigationController, 26:Process, 36:Get |
| 112 | `fyp_Humrah/Controllers/RideMessagingController.cs` | Controllers | Implemented | 15:RideMessagingController, 19:RideMessagingController, 26:GetConversations, 37:GetMessages |
| 113 | `fyp_Humrah/Controllers/RideMatchingController.cs` | Controllers | Implemented | 19:RideMatchingController, 24:RideMatchingController, 36:FindRides, 59:FindRiders |
| 114 | `fyp_Humrah/Controllers/ProfileController.cs` | Controllers | Implemented | 13:ProfileController, 16:ProfileController, 22:GetMyProfile, 43:UpdatePersonalInfo |
| 115 | `fyp_Humrah/Controllers/ProfileActivityController.cs` | Controllers | Implemented | 13:ProfileActivityController, 17:ProfileActivityController, 28:GetRiderActivity, 58:GetDriverActivity |
| 116 | `fyp_Humrah/Controllers/PickupEtaController.cs` | Controllers | Implemented | 16:PickupEtaController, 20:PickupEtaController, 27:Refresh, 40:Get |
| 117 | `fyp_Humrah/Controllers/NotificationController.cs` | Controllers | Implemented | 14:NotificationController, 17:NotificationController, 23:Get, 31:GetUnreadCount |
| 118 | `fyp_Humrah/Controllers/LocationsController.cs` | Controllers | Implemented | 11:LocationsController, 17:LocationsController, 29:Search, 70:ReverseGeocode |
| 119 | `fyp_Humrah/Controllers/GroupsController.cs` | Controllers | Implemented | 16:GroupsController, 19:GroupsController, 22:Create, 26:Mine |
| 120 | `fyp_Humrah/Controllers/DriverVerificationController.cs` | Controllers | Partial | 14:DriverVerificationController, 18:DriverVerificationController, 27:Submit, 62:GetStatus |
| 121 | `fyp_Humrah/Controllers/DriverVehiclesController.cs` | Controllers | Implemented | 14:DriverVehiclesController, 18:DriverVehiclesController, 29:GetMyVehicles, 51:GetVehicleById |
| 122 | `fyp_Humrah/Controllers/DriverRideController.cs` | Controllers | Implemented | 20:DriverRideController, 24:DriverRideController, 36:PublishRide, 64:GetMyRides |
| 123 | `fyp_Humrah/Controllers/DriverDocumentsController.cs` | Controllers | Implemented | 13:DriverDocumentsController, 17:DriverDocumentsController, 28:GetMyDocuments, 47:GetDocumentById |
| 124 | `fyp_Humrah/Controllers/BookingController.cs` | Controllers | Implemented | 24:BookingController, 28:BookingController, 40:AcceptRequest, 65:GetMyBookings |
| 125 | `fyp_Humrah/Controllers/AuthController.cs` | Controllers | Implemented | 13:AuthController, 22:AuthController, 37:Signup, 93:GetCurrentUser |
| 126 | `fyp_Humrah/DTOs/RiderTripPlan/TripPlanResponseDto.cs` | DTOs | Structural | 7:TripPlanResponseDto |
| 127 | `fyp_Humrah/DTOs/RiderTripPlan/CreateTripPlanDto.cs` | DTOs | Structural | 9:CreateTripPlanDto |
| 128 | `fyp_Humrah/DTOs/Groups/GroupDtos.cs` | DTOs | Structural | 7:CreateGroupDto, 15:GroupDto, 23:new, 26:GroupInviteDto |
| 129 | `fyp_Humrah/BusinessLogic/Authentication/SignupBusinessLogic.cs` | Business logic | Implemented | 8:SignupBusinessLogic, 10:Validate, 52:NormalizePhone |
| 130 | `fyp_Humrah/Services/GroupManagement/GroupInvitation/IGroupInvitationService.cs` | Interfaces | Empty | 0 lines |
| 131 | `fyp_Humrah/Services/GroupManagement/GroupInvitation/GroupInvitationService.cs` | Services | Empty | 0 lines |
| 132 | `fyp_Humrah/DTOs/RealTime/RealtimeChangedDto.cs` | DTOs | Structural | 5:RealtimeChangedDto |
| 133 | `fyp_Humrah/DTOs/RideTracking/NavigationDto.cs` | DTOs | Structural | 5:NavigationDto |
| 134 | `fyp_Humrah/DTOs/RideTracking/LocationUpdateDto.cs` | DTOs | Structural | 5:LocationUpdateDto |
| 135 | `fyp_Humrah/DTOs/RideTracking/LocationSharingDto.cs` | DTOs | Structural | 5:LocationSharingDto |
| 136 | `fyp_Humrah/DTOs/RideTracking/NavigationOptions.cs` | DTOs | Structural | 3:NavigationOptions |
| 137 | `fyp_Humrah/DTOs/RideTracking/PickupEtaDto.cs` | DTOs | Structural | 3:PassengerPickupEtaDto, 20:PickupEtaDto |
| 138 | `fyp_Humrah/DTOs/RideTracking/VisualGuidanceDto.cs` | DTOs | Structural | 3:VisualGuidanceDto |
| 139 | `fyp_Humrah/DTOs/RideTracking/TrackingOptions.cs` | DTOs | Structural | 3:TrackingOptions |
| 140 | `fyp_Humrah/DTOs/RideTracking/RideTrackingDto.cs` | DTOs | Structural | 3:ParticipantLocationDto, 38:RideTrackingDto |
| 141 | `fyp_Humrah/DTOs/RideTracking/PickupEtaOptions.cs` | DTOs | Structural | 3:PickupEtaOptions |
| 142 | `fyp_Humrah/DTOs/Ratings/SubmitRideRatingDto.cs` | DTOs | Structural | 6:SubmitRideRatingDto, 18:new |
| 143 | `fyp_Humrah/DTOs/RideRequest/RideRequestResponseDto.cs` | DTOs | Structural | 5:RideRequestResponseDto |
| 144 | `fyp_Humrah/DTOs/Ratings/RatingStatusDto.cs` | DTOs | Structural | 4:RatingStatusDto, 20:new, 25:MySubmittedRatingDto, 33:new |
| 145 | `fyp_Humrah/DTOs/RideRequest/CreateRideRequestDto.cs` | DTOs | Structural | 5:CreateRideRequestDto |
| 146 | `fyp_Humrah/Services/GroupManagement/Group/IGroupService.cs` | Interfaces | Empty | 0 lines |
| 147 | `fyp_Humrah/Services/GroupManagement/Group/GroupService.cs` | Services | Empty | 0 lines |
| 148 | `fyp_Humrah/DTOs/RideLifecycle/RideLifecycleDto.cs` | DTOs | Structural | 3:RideLifecycleDto, 55:PassengerLifecycleDto, 97:RideEventDto |
| 149 | `fyp_Humrah/DTOs/RideLifecycle/JourneyTimingOptions.cs` | DTOs | Structural | 3:JourneyTimingOptions |
| 150 | `fyp_Humrah/Services/UserManagement/Profile/RiderPreferenceResult.cs` | Other structural | Structural | 3:RiderPreferenceResult |
| 151 | `fyp_Humrah/Services/UserManagement/Profile/RiderPreferenceCatalog.cs` | Other structural | Structural | 4:RiderPreferenceCatalog |
| 152 | `fyp_Humrah/Services/UserManagement/Profile/ProfileService.cs` | Services | Implemented | 11:ProfileService, 19:ProfileService, 28:GetMyProfileAsync, 168:UpdatePersonalInfoAsync |
| 153 | `fyp_Humrah/Services/UserManagement/Profile/ProfilePhotoUploadResult.cs` | Other structural | Structural | 4:ProfilePhotoUploadResult |
| 154 | `fyp_Humrah/Services/UserManagement/Profile/ProfilePhotoFile.cs` | Other structural | Structural | 4:ProfilePhotoFile |
| 155 | `fyp_Humrah/Services/UserManagement/Profile/PhoneUpdateResult.cs` | Other structural | Structural | 4:PhoneUpdateResult |
| 156 | `fyp_Humrah/Services/UserManagement/Profile/PasswordChangeResult.cs` | Other structural | Structural | 3:PasswordChangeResult |
| 157 | `fyp_Humrah/Services/UserManagement/Profile/IProfileService.cs` | Interfaces | Structural | 5:IProfileService, 7:GetMyProfileAsync, 9:UpdatePersonalInfoAsync |
| 158 | `fyp_Humrah/Services/UserManagement/Profile/EmailChangeResult.cs` | Other structural | Structural | 4:EmailUpdateResult |
| 159 | `fyp_Humrah/Services/UserManagement/Profile/DriverPreferenceResult.cs` | Other structural | Structural | 4:DriverPreferenceResult |
| 160 | `fyp_Humrah/Services/UserManagement/Profile/DriverPreferenceCatalog.cs` | Other structural | Structural | 4:DriverPreferenceCatalog |
| 161 | `fyp_Humrah/Services/UserManagement/Profile/ContactChangeResult.cs` | Other structural | Structural | 4:ContactChangeResult |
| 162 | `fyp_Humrah/DTOs/DriverVerification/DriverVerificationStatusDto.cs` | DTOs | Structural | 4:DriverVerificationStatusDto |
| 163 | `fyp_Humrah/DTOs/DriverVerification/DriverVerificationRequestDto.cs` | DTOs | Structural | 6:DriverVerificationRequestDto |
| 164 | `fyp_Humrah/Services/DriverDocuments/IDriverDocumentService.cs` | Interfaces | Structural | 6:IDriverDocumentService |
| 165 | `fyp_Humrah/Services/DriverDocuments/DriverDocumentService.cs` | Services | Implemented | 9:DriverDocumentService, 15:DriverDocumentService |
| 166 | `fyp_Humrah/Services/FileStorage/PrivateFileStorageService.cs` | Services | Implemented | 7:PrivateFileStorageService, 20:PrivateFileStorageService, 151:SaveImageAsync, 165:DeleteAsync |
| 167 | `fyp_Humrah/Services/FileStorage/IPrivateFileStorageService.cs` | Interfaces | Structural | 6:IPrivateFileStorageService |
| 168 | `fyp_Humrah/Services/UserManagement/Preferences/PreferenceService.cs` | Services | Empty | 0 lines |
| 169 | `fyp_Humrah/Services/UserManagement/Preferences/IPreferenceService.cs` | Interfaces | Empty | 0 lines |
| 170 | `fyp_Humrah/Services/Common/RideTracking/RideTrackingService.cs` | Services | Implemented | 15:RideTrackingService, 24:RideTrackingService, 40:SetSharingAsync, 165:UpdateLocationAsync |
| 171 | `fyp_Humrah/Services/Common/RideTracking/RideNavigationService.cs` | Services | Implemented | 15:RideNavigationService, 26:RideNavigationService, 47:new, 48:new |
| 172 | `fyp_Humrah/Services/Common/RideTracking/RemainingRideStops.cs` | Helpers | Implemented | 9:RemainingRideStops, 11:LoadAsync, 129:InvalidateEstimatesAsync, 143:ClearNavigationProgressAsync |
| 173 | `fyp_Humrah/Services/Common/RideTracking/PickupEtaService.cs` | Services | Implemented | 15:PickupEtaService, 28:PickupEtaService, 48:new, 49:new |
| 174 | `fyp_Humrah/Services/Common/RideTracking/IRideTrackingService.cs` | Interfaces | Structural | 5:IRideTrackingService |
| 175 | `fyp_Humrah/Services/Common/RideTracking/IRideNavigationService.cs` | Interfaces | Structural | 5:IRideNavigationService |
| 176 | `fyp_Humrah/Services/Common/RideTracking/IPickupEtaService.cs` | Interfaces | Structural | 5:IPickupEtaService |
| 177 | `fyp_Humrah/Properties/PublishProfiles/FolderProfile.pubxml` | Configuration | Structural | 19 lines |
| 178 | `fyp_Humrah/Properties/launchSettings.json` | Configuration | Structural | 33 lines |
| 179 | `fyp_Humrah/Services/ProfileActivity/ProfileActivityService.cs` | Services | Implemented | 8:ProfileActivityService, 12:ProfileActivityService, 21:GetRiderActivityAsync, 83:GetDriverActivityAsync |
| 180 | `fyp_Humrah/Services/ProfileActivity/IProfileActivityService.cs` | Interfaces | Structural | 6:IProfileActivityService |
| 181 | `fyp_Humrah/Services/Authentication/Signup/SignupService.cs` | Services | Implemented | 13:SignupService, 19:SignupService, 27:SignupAsync |
| 182 | `fyp_Humrah/Services/Authentication/Signup/SignupResult.cs` | Other structural | Structural | 6:SignupResult |
| 183 | `fyp_Humrah/Services/Authentication/Signup/ISignupService.cs` | Interfaces | Structural | 7:ISignupService |
| 184 | `fyp_Humrah/Services/Routing/RoutingException.cs` | Other structural | Structural | 3:RoutingException, 8:RoutingException |
| 185 | `fyp_Humrah/Services/Routing/OsrmStepReader.cs` | Helpers | Implemented | 5:OsrmStepReader, 7:Read |
| 186 | `fyp_Humrah/Services/Routing/OsrmRoutingService.cs` | Services | Implemented | 6:OsrmRoutingService, 13:OsrmRoutingService, 18:GetRoutesAsync |
| 187 | `fyp_Humrah/Services/Routing/IRoutingService.cs` | Interfaces | Structural | 3:IRoutingService |
| 188 | `fyp_Humrah/Services/Common/RideSharing/RideSharingService.cs` | Services | Empty | 0 lines |
| 189 | `fyp_Humrah/Services/Common/RideSharing/IRideSharingService.cs` | Interfaces | Empty | 0 lines |
| 190 | `fyp_Humrah/Services/Booking/SeatAllocation/SeatAllocationService.cs` | Services | Implemented | 9:SeatAllocationService, 13:SeatAllocationService, 21:GetAvailableSeatsAsync, 34:AllocateAsync |
| 191 | `fyp_Humrah/Services/Booking/SeatAllocation/ISeatAllocationService.cs` | Interfaces | Structural | 3:ISeatAllocationService |
| 192 | `fyp_Humrah/Services/UserManagement/EmergencyContact/IEmergencyContactService.cs` | Interfaces | Empty | 0 lines |
| 193 | `fyp_Humrah/Services/UserManagement/EmergencyContact/EmergencyContactService.cs` | Services | Empty | 0 lines |
| 194 | `fyp_Humrah/Services/Authentication/Login/LoginService.cs` | Services | Implemented | 11:LoginService, 17:LoginService, 27:LoginAsync |
| 195 | `fyp_Humrah/Services/Authentication/Login/LoginResult.cs` | Other structural | Structural | 6:LoginResult |
| 196 | `fyp_Humrah/Services/Authentication/Login/ILoginService.cs` | Interfaces | Structural | 6:ILoginService |
| 197 | `fyp_Humrah/Services/CostSharing/CostFinalization/RideFareSettlementService.cs` | Services | Implemented | 14:RideFareSettlementService, 22:RideFareSettlementService, 39:SettleAsync |
| 198 | `fyp_Humrah/Services/CostSharing/CostFinalization/JourneyFareUpdater.cs` | Services | Implemented | 12:JourneyFareUpdater, 18:JourneyFareUpdater, 28:UpdateAsync |
| 199 | `fyp_Humrah/Services/CostSharing/CostFinalization/ICostFinalizationService.cs` | Interfaces | Structural | 6:ICostFinalizationService |
| 200 | `fyp_Humrah/Services/CostSharing/CostFinalization/CostFinalizationService.cs` | Services | Implemented | 13:CostFinalizationService, 24:CostFinalizationService |
| 201 | `fyp_Humrah/Services/Common/RealTime/RealtimeService.cs` | Services | Implemented | 13:RealtimeService, 23:RealtimeService, 34:RequestChangedAsync, 58:BookingChangedAsync |
| 202 | `fyp_Humrah/Services/Common/RealTime/IRealtimeService.cs` | Interfaces | Structural | 3:IRealtimeService |
| 203 | `fyp_Humrah/Services/Booking/RideRequest/RideRequestService.cs` | Services | Implemented | 27:RideRequestService, 43:RideRequestService, 66:CreateAsync, 430:GetByIdAsync |
| 204 | `fyp_Humrah/Services/Booking/RideRequest/IRideRequestService.cs` | Interfaces | Structural | 6:IRideRequestService |
| 205 | `fyp_Humrah/Services/Matching/RouteMatching/RouteMatchingService.cs` | Services | Implemented | 15:RouteMatchingService, 27:RouteMatchingService, 69:EvaluateAsync |
| 206 | `fyp_Humrah/Services/Matching/RouteMatching/IRouteMatchingService.cs` | Interfaces | Structural | 6:IRouteMatchingService |
| 207 | `fyp_Humrah/Services/Common/Messaging/MessagingService.cs` | Services | Implemented | 15:RideMessagingService, 22:RideMessagingService, 32:GetConversationsAsync, 99:GetMessagesAsync |
| 208 | `fyp_Humrah/Services/Common/Messaging/IMessagingService.cs` | Interfaces | Structural | 5:IRideMessagingService |
| 209 | `fyp_Humrah/Services/CostSharing/CostEstimation/ICostEstimationService.cs` | Interfaces | Structural | 7:ICostEstimationService |
| 210 | `fyp_Humrah/Services/CostSharing/CostEstimation/CostEstimationService.cs` | Services | Implemented | 14:CostEstimationService, 24:CostEstimationService, 41:EstimateJourneyCost, 73:QuoteAsync |
| 211 | `fyp_Humrah/Services/Common/Ratings/RatingService.cs` | Services | Implemented | 12:RideRatingService, 24:RideRatingService, 33:GetMyRatingStatusAsync, 179:SubmitRatingAsync |
| 212 | `fyp_Humrah/Services/Common/Ratings/IRatingService.cs` | Interfaces | Structural | 5:SubmitRatingOutcome, 14:SubmitRatingResult, 18:IRideRatingService |
| 213 | `fyp_Humrah/Services/Booking/BookingManagement/IBookingService.cs` | Interfaces | Structural | 5:IBookingService |
| 214 | `fyp_Humrah/Services/Booking/BookingManagement/BookingService.cs` | Services | Implemented | 29:BookingService, 51:BookingService, 711:CancelAsync |
| 215 | `fyp_Humrah/Services/RideManagement/RiderTripPlan/RiderTripPlanService.cs` | Services | Implemented | 16:RiderTripPlanService, 21:RiderTripPlanService |
| 216 | `fyp_Humrah/Services/RideManagement/RiderTripPlan/IRiderTripPlanService.cs` | Interfaces | Structural | 5:IRiderTripPlanService |
| 217 | `fyp_Humrah/Services/Matching/RideMatching/RideMatchingService.cs` | Services | Implemented | 14:RideMatchingService, 24:RideMatchingService |
| 218 | `fyp_Humrah/Services/Matching/RideMatching/IRideMatchingService.cs` | Interfaces | Structural | 5:IRideMatchingService |
| 219 | `fyp_Humrah/Services/Common/Emergency/IEmergencyService.cs` | Interfaces | Empty | 0 lines |
| 220 | `fyp_Humrah/Services/Common/Emergency/EmergencyService.cs` | Services | Empty | 0 lines |
| 221 | `fyp_Humrah/Services/CostSharing/CostAllocation/ICostAllocationService.cs` | Interfaces | Structural | 5:ICostAllocationService |
| 222 | `fyp_Humrah/Services/CostSharing/CostAllocation/CostAllocationService.cs` | Services | Implemented | 5:CostAllocationService, 8:Allocate |
| 223 | `fyp_Humrah/Services/Common/Notifications/RideReminderService.cs` | Services | Implemented | 10:RideReminderService, 14:RideReminderService, 21:GenerateAsync |
| 224 | `fyp_Humrah/Services/Common/Notifications/RideNotificationService.cs` | Services | Implemented | 9:RideNotificationService, 13:RideNotificationService, 21:RequestAsync, 74:BookingConfirmedAsync |
| 225 | `fyp_Humrah/Services/Common/Notifications/NotificationService.cs` | Services | Implemented | 11:NotificationService, 16:NotificationService, 23:EnqueueAsync, 69:GetAsync |
| 226 | `fyp_Humrah/Services/Common/Notifications/NotificationDeliveryWorker.cs` | Services | Implemented | 16:NotificationDeliveryWorker, 23:NotificationDeliveryWorker |
| 227 | `fyp_Humrah/Services/Common/Notifications/INotificationService.cs` | Interfaces | Structural | 5:INotificationService |
| 228 | `fyp_Humrah/Services/RideManagement/RideLifecycle/IRideLifecycleService.cs` | Interfaces | Structural | 5:IRideLifecycleService |
| 229 | `fyp_Humrah/Services/RideManagement/RideLifecycle/RideLifecycleService.cs` | Services | Suspected broken | 24:RideLifecycleService, 38:RideLifecycleService, 60:StartAsync, 71:ArriveAsync |
| 230 | `fyp_Humrah/Services/Authentication/Jwt/JwtTokenService.cs` | Services | Implemented | 7:JwtTokenService, 11:JwtTokenService, 16:GenerateToken |
| 231 | `fyp_Humrah/Services/Authentication/Jwt/IJwtTokenService.cs` | Interfaces | Structural | 3:IJwtTokenService |
| 232 | `fyp_Humrah/Services/Matching/MatchingFilters/MatchingFilterService.cs` | Services | Implemented | 11:MatchingFilterService, 17:MatchingFilterService, 431:IsCompatibleAsync |
| 233 | `fyp_Humrah/Services/Matching/MatchingFilters/IMatchingFilterService.cs` | Interfaces | Structural | 5:IMatchingFilterService |
| 234 | `fyp_Humrah/Services/MapTile/MapTileService.cs` | Services | Implemented | 6:MapTileService, 13:MapTileService, 41:IsValidTile, 56:GetTile |
| 235 | `fyp_Humrah/Services/MapTile/IMapTileService.cs` | Interfaces | Structural | 3:IMapTileService |
| 236 | `fyp_Humrah/Services/RideManagement/DriverRide/UpdateRideRequestDto.cs` | DTOs | Structural | 5:UpdateRideRequestDto, 14:CancelRideRequestDto |
| 237 | `fyp_Humrah/Services/RideManagement/DriverRide/RideOperationException.cs` | Other structural | Structural | 3:RideOperationException, 8:RideOperationException |
| 238 | `fyp_Humrah/Services/RideManagement/DriverRide/IDriverRideService.cs` | Interfaces | Structural | 5:IDriverRideService |
| 239 | `fyp_Humrah/Services/RideManagement/DriverRide/DriverRideService.cs` | Services | Implemented | 19:DriverRideService, 40:DriverRideService, 67:PublishRideAsync, 329:CancelRideAsync |
| 240 | `fyp_Humrah/Services/LocationSearch/LocationService.cs` | Services | Implemented | 7:LocationService, 14:LocationService, 36:Search, 121:ReverseGeocode |
| 241 | `fyp_Humrah/Services/LocationSearch/ILocationService.cs` | Interfaces | Structural | 5:ILocationService |
| 242 | `fyp_Humrah/wwwroot/maps/index.html` | Map assets | Partial | 171 lines |
| 243 | `fyp_Humrah/wwwroot/maps/styles/humrah-light.json` | Map assets | Partial | 533 lines |
