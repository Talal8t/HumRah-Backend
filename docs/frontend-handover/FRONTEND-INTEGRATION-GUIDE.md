# HumRah API — Frontend Team Handover

**Contract snapshot:** 28 November 2026 · ASP.NET Core .NET 10 · JSON REST + SignalR.
**Scope:** 133 controller operations, 26 controllers. This package documents current source, not a promise that every environment has been migrated or deployed.

## Setup: backend stays on the owner's PC
The backend owner runs HumRah and keeps SQL Server, private uploads, JWT signing secrets, local OSRM and SQLite resources on that PC. The frontend team receives this guide, endpoint reference and Postman files. They do not need the backend source, SQL credentials or database files.

## Important: current connection restriction
The prepared Testing API is http://127.0.0.1:5285. It is deliberately loopback-only: TestEnvironmentGuard.cs binds Kestrel to IPAddress.Loopback. Start-TestApi.ps1 and the test verification helpers expect that address. Replacing 127.0.0.1 with the owner's Wi-Fi IP or adding a firewall rule alone will NOT expose this API. The earlier generic LAN example must not be treated as an already configured endpoint.
Do not change test guards or connect the frontend to the original fyp_Humrah database to work around this. Use the existing fyp_Humrah_Test environment and authorized synthetic accounts. No tunnel, HTTPS gateway, VPN or remote access service was configured by this documentation update.

## Option A: easiest desktop connection through an approved SSH tunnel
Prerequisites: the owner has explicitly configured Windows OpenSSH Server (or another approved SSH server), a permitted OS account/key, and a reachable LAN/VPN address. SSH setup is separate from API authentication. Do not use SQL credentials for SSH.

1. Owner starts the existing isolated Testing API using the already provisioned tests/Api/Start-TestApi.ps1 workflow. Keep its protected local configuration intact. Check the setup using tests/Api/Verify-Setup.ps1. Keep the PC awake and the API running.
2. Owner privately gives the developer the SSH host address and authorized SSH identity. Same Wi-Fi/LAN or an established VPN is required. Do not expose the Testing API directly to the internet.
3. Frontend developer opens PowerShell and runs: ssh -N -L 15285:127.0.0.1:5285 <ssh-user>@<owner-pc-address>
4. Keep that terminal open. Set Postman baseUrl to http://127.0.0.1:15285 on the developer's PC. Here 127.0.0.1 is the developer's tunnel entry; SSH forwards it to the owner's API.
5. Run the read-only connection check below, then login with the authorized test account. Stop the tunnel with Ctrl+C after testing.

If port 15285 is already used, choose another local port and update baseUrl. This desktop tunnel does not automatically connect a physical phone: localhost on the phone is still the phone. Use Option B for physical phones.

## Option B: phone or shared frontend access through an HTTPS gateway
The owner provisions a trusted HTTPS reverse proxy on the LAN/VPN, forwarding to http://127.0.0.1:5285 on the SAME owner PC. The proxy needs WebSocket support for /hubs/humrah. The team uses one reachable gateway URL such as https://humrah-test.example.internal; this hostname is illustrative and is not an existing deployed service.

1. Owner chooses a LAN/VPN hostname and prepares DNS (or an approved device-resolvable hostname) and a TLS certificate trusted by every test device. TLS terminates at the gateway; the backend remains loopback-only.
2. Owner configures the gateway's upstream as http://127.0.0.1:5285. Keep that upstream local; requests must arrive at the loopback backend. Preserve paths and WebSocket upgrades. Do not cache private API responses, token responses or uploaded documents, and do not log bearer tokens, refresh tokens or share-link secrets.
3. Owner allows only the gateway's selected HTTPS port on the Private network/firewall and checks access from another authorized device. Do not open SQL Server or OSRM ports to the frontend team. DNS, certificates, proxy software and firewall changes are owner setup tasks; no such changes have been executed here.
4. Team connects the phone to the reachable LAN/VPN, verifies certificate trust, and sets baseUrl to the supplied HTTPS gateway origin. Never disable TLS verification to hide a certificate problem.
5. Verify REST login and an authenticated read, then SignalR reconnect. The backend must remain running for both.

Browser-based Flutter Web needs an additional backend review: current CORS permits http://localhost:8085 only in Development, and that policy is not enabled in Testing. A tunnel alone does not remove browser CORS restrictions. Use a same-origin gateway for the web app and API, or have the backend owner explicitly configure the exact permitted frontend origin. Native Flutter and Postman do not enforce browser CORS.

## First connection check: expected results
Use the chosen reachable baseUrl (desktop tunnel or supplied HTTPS gateway). PowerShell: curl.exe -i <baseUrl>/api/Auth/me

- HTTP 401 without a token: the protected API is reachable. This is only a connectivity/authentication-boundary check, not proof that login or other features work.
- POST /api/Auth/login with the actual identifier/password supplied privately: expect HTTP 200 and accessToken for valid credentials. Never paste passwords into shared commands, Git, screenshots or reports.
- Set Postman accessToken manually from the private response. GET /api/Auth/me and /api/Profile/me with Authorization: Bearer {{accessToken}} should return HTTP 200 for the authenticated account.
- Run only authorized mutations. Read state after a write and use the returned IDs and rowVersion. Keep separate Driver and Rider environments/tokens.

## Postman and Flutter setup
Import HumRah.postman_collection.json and HumRah.postman_environment.json. Select the environment and set baseUrl with no trailing slash or /api suffix. The collection already adds each endpoint's path. The supplied baseUrl is intentionally blank until the owner provides access details.
For a desktop SSH tunnel, use http://127.0.0.1:15285. For a phone, use the owner's reachable HTTPS gateway origin. Use the SAME origin plus /hubs/humrah for SignalR, and resolve relative private file/share links against that origin.
Set the existing Flutter API client's base URL centrally; do not edit every screen. If that client supports the existing HUMRAH_API_URL define, launch with: flutter run --dart-define=HUMRAH_API_URL=<reachable-baseUrl>. Confirm the actual app reads that define before relying on it. An Android app using desktop-tunnel HTTP would additionally need an appropriate local-testing cleartext policy; the HTTPS gateway avoids that requirement for phones.
The frontend must never connect directly to SQL Server. Frontend loading/empty/error states and backend 204 responses still need handling.

## Troubleshooting checklist
| Symptom | Check / action |
|---|---|
| Connection refused at 127.0.0.1:15285 | Start the SSH tunnel and confirm the owner's API is running. |
| Owner LAN-IP:5285 does not connect | Expected: Testing is loopback-only. Use the approved tunnel or HTTPS gateway. |
| Timeout | Confirm PC is awake, LAN/VPN is reachable and the selected gateway/SSH port is allowed. Guest Wi-Fi can isolate clients. |
| HTTP 307 or HTTPS redirect | Inspect Location; current backend redirects non-loopback HTTP. Use a correctly configured HTTPS gateway with local upstream, rather than bypassing HTTPS. |
| Certificate error | Correct hostname/certificate trust on the device; do not disable validation. |
| Browser CORS error | Use a same-origin gateway or get the exact frontend origin configured by the backend owner. |
| HTTP 401 | Confirm correct environment and current token; login/refresh according to the session policy. |
| HTTP 409 | API is reachable; resolve the reported state/fare/duplicate/concurrency conflict. |
| HTTP 503 | Check feature flag or local routing/data dependency with the backend owner. |
| REST works but SignalR fails | Check WebSocket forwarding, /hubs/humrah URL, token freshness and reconnect behavior. |
| Address worked yesterday | Owner's LAN IP may have changed; update the SSH host/gateway DNS. A DHCP reservation can stabilize it. |

## Owner-to-team connection card
Owner supplies these privately before the first session: chosen connection method, reachable SSH/gateway address, API baseUrl, testing availability/time, authorized test identities, permitted writes, and a contact for errors. Backend release and schema availability must match this handover snapshot. The frontend team supplies its browser origin if building Flutter Web. Secrets are never included in the handover ZIP.

## Main database upgrade update
The owner's main fyp_Humrah database was upgraded on 28 November 2026 after a verified backup and restored-copy rehearsal. All five approved features can now activate in Development with an exact startup schema fingerprint and existing feature guards. The owner's main API uses port 5275 when started with the usb-http profile. The connection setup above still describes the isolated Testing API on 5285; choose the environment explicitly with the owner. For a desktop tunnel to main use local port 15275 forwarding to owner loopback port 5275. Never run the whole collection or create fixtures on main without authorization. IIS/Production were not deployed. See HUMRAH-DEMO-GUIDE.md in the backend docs for owner startup.

## Start here
1. Read this guide and the endpoint reference in API-HANDOVER.html.
2. Import HumRah.openapi.json into Swagger Editor or your API client; import HumRah.postman_collection.json and HumRah.postman_environment.json into Postman.
3. Set baseUrl using the connection method above. The API owner keeps the backend on their PC; the frontend team uses an approved tunnel or HTTPS gateway.
4. Obtain authorized credentials privately. Login, then set accessToken in the environment. The files contain no working credentials or JWTs.
5. Use two separate environments/token stores for Driver and Rider tests. Collection imports do not execute requests. Requests that create/update/delete records require authorized test data.

## Release and evidence boundary
The contracts are extracted from controllers, DTOs and service return shapes. JSON examples are illustrative shapes, not captured live responses or pre-authorized fixtures. Numeric IDs, timestamps, coordinates, money and rowversions must come from real responses. This documentation task does not claim new authenticated or device tests passed.
VehicleManagement, AuthCompletion, JourneyShare, MessageIdempotency and SavedPlaces remain enabled in Testing and are now approved for the upgraded main database in Development. Production/IIS activation remains deferred. Feature-disabled requests can return 503. See ../HUMRAH-FINAL-ACCEPTANCE.md for prior test evidence and outstanding scope.

## HTTP conventions
- Send Content-Type: application/json for JSON and Authorization: Bearer <accessToken> for protected operations. Do not send a JSON header for multipart uploads; let the HTTP library generate the boundary.
- Property names are camelCase. Responses are not wrapped in one universal data/success envelope. Arrays can be top-level. HTTP 204 has no JSON body.
- Integer resource IDs are distinct: rideShareId, tripPlanId, requestId and bookingId are not interchangeable. Create a booking only through driver acceptance; never derive its ID from requestId.
- Date/time fields use ISO 8601; send a UTC Z or explicit offset where the DTO uses DateTimeOffset. Do not parse local display time as UTC. PKR decimal amounts come from backend calculations; display two decimals.
- Coordinate objects use latitude/longitude. Route coordinate arrays use [longitude, latitude]. Use actual road geometry returned by routing. A straight line is not an accepted road-route substitute.
- SQL rowVersion / rideRowVersion is Base64 for eight bytes. Preserve it unchanged. On a concurrency conflict refetch the resource, explain the change and reconfirm before resubmitting. Never hard-code the example Base64.
- Required flags/ranges in the schema describe DTO validation, not every service rule. Conditional rules in this guide still apply. Nullable fields must be handled safely. UI capability fields such as canAccept/canCancel/canStart are preferable to local guesses; the server remains authoritative.

## Authentication and session flow
POST /api/Auth/login accepts identifier (email or phone), password and optional deviceLabel. Signup requires at least one email/phone identity; the other is optional. Inspect the request field table for emergency contacts and other required fields.
With AuthCompletion enabled, signup/login/refresh return userId, sessionId, accessToken, refreshToken, tokenType and sessionExpiresAt. sessionExpiresAt is session expiry, not an access-token TTL. Obtain access-token expiry from JWT exp; do not treat a decoded JWT as server authorization. Legacy disabled-mode login/signup omit session and refresh fields and include message.
Signup normally returns 200. A special 201 with accountCreated=true, requiresLogin=true and code=session_unavailable means the account was created but session issuance failed: navigate to login, do not repeat signup.
Persist tokens using platform secure storage. Use one refresh operation at a time; refresh rotation invalidates the old token. A reused refresh token revokes that device session. Do not blindly retry refresh after an ambiguous timeout with the old token. On invalid/revoked refresh clear the session and show login.
POST /api/auth/logout revokes the current sid; logout-all revokes all sessions. DELETE /api/auth/sessions/{sessionId} revokes an owned device. Clear local tokens and disconnect SignalR after logout. Password change and successful recovery revoke sessions; require fresh login.
Offline recovery codes are generated only after current-password confirmation, displayed once and stored hashed on the server. A recovery code contains 32 random bytes and is single-use. Failed new-password validation does not consume it. There is no SMS/email or administrator reset bypass. Auth-sensitive endpoints are rate limited; handle 429 without repeated automatic retries.

## Driver onboarding and vehicles
Load profile and GET /api/driver-verification/status. Use backend eligibility and document metadata rather than a locally saved verified flag. Offline verification is the application's current policy; do not present it as a government verification service.
Initial verification is multipart. Later vehicle-specific uploads use POST /api/driver/vehicles/{vehicleId}/documents. Fetch document metadata separately from authenticated /file bytes. Display private images using authorized HTTP requests, not an unauthenticated public path.
A driver can own multiple cars/motorcycles. Registration does not require existing DriverVerified=true. Vehicle type and association are required for new vehicle-document writes. Legacy documents with no vehicleId must not be arbitrarily assigned to a vehicle by the client.
Vehicle update/state changes require the current rowVersion where enforced. Allowed state operations: deactivate, reactivate, remove, reverify. Unfinished ride assignments can block these operations. Soft removal preserves history. Re-registering an owned removed registration follows server identity/concurrency rules; it is not a duplicate vehicle record. Removing the last eligible vehicle can revoke driver eligibility; eligibility can return when requirements are satisfied.
Read preferences from catalog-backed driver/rider preference endpoints. Send actual preference IDs and supported values, not hard-coded catalog IDs. Mode selection does not grant driver eligibility.

## Route → match → request → booking
1. Resolve origin/destination with locations search/reverse. Request actual road routes through POST /api/routing/routes.
2. Driver selects a route and publishes through POST /api/driver/rides, including vehicle, selected geometry, seats, departure/mode and preferences. Keep the returned ride ID and rowVersion. Stopovers must pass route/corridor validation.
3. Rider creates a trip plan through POST /api/rider/trip-plans, then GET /api/matching/rider/{tripPlanId}/rides. Driver can GET /api/matching/driver/{rideId}/riders. An empty match response is a valid result; never fabricate matches.
4. Inspect the returned match, compatibility, server estimate and preference agreement. POST /api/ride-requests creates a request using real rideShareId, tripPlanId and current rideRowVersion. MaximumAcceptedAmount is the passenger's explicit fare commitment, not an invented backend estimate. Driver invitations must still respect passenger approval rules.
5. Both sides refresh GET /api/ride-requests and /{requestId}; preview is /{requestId}/preview. Driver acceptance is POST /api/bookings/requests/{requestId}/accept using AcceptBookingDto. A pending request does not reserve a seat. Missing passenger fare approval can produce 409; do not hide that conflict or approve on behalf of the rider.
6. Use the returned bookingId to load GET /api/bookings/{bookingId}. Locked amount, assigned seatNumbers and status are persisted backend values. Existing /api/bookings gives the authorized user's bookings. Persist IDs for recovery, then refetch server state after app restart.
7. Reject/cancel a request through its request endpoint. Confirmed booking cancellation uses PATCH /api/bookings/{bookingId}/cancel. Ride cancellation uses the driver ride endpoint and latest rowVersion. An active started journey cannot use pre-departure cancellation to release seats.
Seats are reserved for the whole ride once a booking is accepted, even when passenger route segments do not overlap. Fare is segment-based cost sharing among driver and occupants, without surge or a separate pickup-detour fee. Final rider charges must not exceed the accepted commitment. Do not recalculate authoritative fares in Flutter.

## Active journey and history
Read GET /api/rides/{rideId}/lifecycle for state and permitted actions. Driver commands: start → booking arrive → pickup → drop-off → complete journey. no-show is a separate rule-checked outcome, not a substitute for delivered travel. Commands take no JSON body and return the current lifecycle DTO.
Ride states: Scheduled → InProgress → Completed, with Cancelled where allowed. Passenger states: Confirmed → Arrived → PickedUp → Completed; Cancelled/NoShow are terminal alternatives subject to business rules. Individual drop-off does not complete the whole ride. Overall completion validates passengers' terminal states and the driver's journey obligations.
Lifecycle reads are participant-scoped; only the owning driver performs lifecycle commands. Do not use application mode as resource authorization. After restart load driver rides/bookings or rider bookings, then lifecycle/tracking/navigation. History uses /api/profile/driver/activity and /api/profile/rider/activity. Ratings use /api/ratings/bookings/{bookingId}/mine and POST the same booking path, only when eligible.
Rider/Driver modes switch freely except active participation in an already InProgress ride. Future published rides, pending requests and future confirmed bookings do not alone block switching. PUT /api/Profile/mode returns 409 for active journey restrictions and 400 for unsupported modes. Selecting the same mode is idempotent. Commitments survive switching.

## GPS, ETA and navigation
Enable location sharing explicitly with PUT /api/rides/{rideId}/tracking/sharing. Driver uses bookingId=null; passenger uses their actual bookingId. Submit real GPS fixes through /tracking/location with capturedAt, accuracy and supported motion fields. Do not send fabricated coordinates as production data.
Tracking is participant-authorized. Stale, inaccurate or future GPS samples can be rejected. Treat null/unavailable location or ETA as unavailable rather than zero. GET tracking, pickup-eta and navigation provide server state; driver refresh/process and driver-stop completion are separate endpoints. Routing uses local resources; permissions, GPS availability and LAN connectivity still matter.

## SignalR and messaging
Connect to /hubs/humrah with the same authenticated session. SignalR is a hint channel; RealtimeChanged means refetch the relevant authorized REST state. Methods include Ping, RequestSync and SyncMyDevices. On reconnect call RequestSync/refetch, because disconnected events are not a durable history. Expiry/logout/revocation requires connection closure and a valid renewed token before reconnecting. Never log the access_token query used by some transports.
Messaging is private to authorized ride/booking participants. Send clientMessageId as a fresh UUID per intended new message; retain that UUID for an uncertain retry of the same message. Sender + UUID idempotency requires the same ride/booking/recipient/text. Conflicting reuse returns 409. A same-message authorized retry after terminal ride state can return the committed message; a new message then is rejected. Do not create duplicate notifications on retries.
Message pagination uses beforeId/afterId as defined in the endpoint parameters (do not send both). A read watermark must belong to that conversation. Notifications have separate acknowledge/read/read-all operations; a realtime hint is not proof a notification was read.

## Groups, saved places and safety
Group owners/admins and members have different endpoint permissions. Use backend invitations, expiry, membership and occurrence records; do not expand schedules or assume membership locally. Deactivating a schedule is distinct from cancelling an already published ride.
Saved locations/routes are per-user. Default configured limits are 50 each (configurable). Saved route stopovers are structured points, maximum five. Saving a route does not publish a ride or reserve seats.
SOS records an emergency event and returns the owner's emergency contacts. emergencyServicesContacted=false: no automatic police/ambulance dispatch is implemented. Issue reporting is persisted and participant-authorized.
Journey sharing creates an opaque secret in relativeUrl; resolve it against the API origin and preserve its #token fragment. The anonymous read endpoint accepts the token in a POST body. Do not put it in logs or ordinary query parameters. Expiry/revocation/terminal participation makes links unusable; 410 is an expected result. Location inclusion is opt-in, owner-only and subject to sharing/freshness checks. The built-in /journey-share page displays status/coordinates, not a full navigation map. LAN-only access requires the recipient to reach that LAN server.

## Errors and frontend behavior
| HTTP | Meaning and expected UI |
|---|---|
| 200 / 201 | Read returned shape; distinguish created resource from normal success. |
| 204 | Success with empty body; do not call JSON decode. |
| 400 | Validation/business input failure; show field errors or message. |
| 401 | Authentication absent/expired/revoked; refresh at most through coordinated session handling, otherwise login. |
| 403 / 404 | Operation forbidden or resource absent/not visible; do not disclose another user's resource. |
| 409 | State, duplicate, capacity, fare approval or concurrency conflict; refetch and explain. |
| 410 | Shared link expired/revoked/no longer available. |
| 413 / 415 | Request/file too large or unsupported media handling; exact controller/storage validation can also return 400. |
| 429 | Rate limited; back off. |
| 500 | Unexpected error; keep traceId for support without exposing internals or tokens. |
| 503 | Feature disabled or required infrastructure unavailable. |

Business errors commonly use {"message":"..."}; automatic ASP.NET validation uses ProblemDetails with errors keyed by field. Some 401/404 responses have no body. Do not assume every response has message or errors. Server generic 500 can include traceId. The operation reference lists explicit source branches; shared middleware and deployment failures can add responses beyond that list.
Identity password policy requires at least 8 characters with uppercase, lowercase, a digit and a non-alphanumeric character. Password confirmation must match.

Example validation response (illustrative): {"title":"One or more validation errors occurred.","status":400,"errors":{"Identifier":["The Identifier field is required."]},"traceId":"<request trace>"}. Example business conflict: {"message":"Vehicle changed. Refresh first."}. Empty 401/404 bodies must also be accepted.

No universal idempotency header exists. Only reuse where documented: message UUID, SOS event UUID, state-safe service behavior and explicit refresh rules. Do not automatically retry signup/publish/accept on a timeout without reading server state first.

## Frontend acceptance checklist
- Test email and phone identity; restore session, rotate refresh once, handle revocation and logout.
- Use two authorized accounts for publish → match → request → fare approval → accept → booking → start → arrival → pickup → drop-off → overall completion → both histories → rating.
- Verify returned IDs/seat/fare and persisted state after restart; test empty data and denied cross-user access.
- Test stale rowVersion, competing final seat, duplicate requests, cancellation before/after start, missing GPS and reconnect.
- Check private document loading, limits and feature-disabled responses without replacing actual server data with mocks.
- Backend contract documentation is not proof that a Flutter screen is integrated or a physical-device scenario passed.

## Package files and ownership
API-HANDOVER.html: searchable reference, examples and field definitions. HumRah.openapi.json: importable OpenAPI 3.0.3. Postman collection/environment: manually run requests with your own environment. Source references use repository-relative paths and line numbers at this snapshot and may move later. There is no API version prefix yet; coordinate breaking changes with both teams. Never hand over a production password, secret key or real private document with this package.
