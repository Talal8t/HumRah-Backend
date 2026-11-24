# Flutter backend integration

| Feature | Flutter implementation | Endpoint | Status | Live check |
|---|---|---|---|---|
| Login | Loginscreen.startLogin and HumrahApi | POST /api/auth/login | Connected in code | NOT RUN |
| JWT | HumrahApi.token | Authorization Bearer header | Memory only; secure persistence pending | NOT RUN |
| Signup/profile/emergency contacts/verification/vehicles | Existing screens | Existing APIs | Integration pending | NOT RUN |
| Driver publish/requests/lifecycle/GPS | Existing mock services | Existing APIs | Integration pending | NOT RUN |

HUMRAH_API_URL configures the API URL. Default targets Android emulator at http://10.0.2.2:5275. Physical devices and desktop require an explicit reachable URL. No credentials are stored by the client.

## IIS checkpoint

W3SVC and WAS are running. MSSQLLocalDB is running under TALALS-LAPTOP\UC and reports shared name HumRahShared. Connecting to (localdb)\.\HumRahShared with integrated authentication fails with Named Pipes error 2 and a bounded login timeout. IIS appcmd cannot read redirection.config due to insufficient Windows permissions even outside the tool sandbox. Stage 1 remains BLOCKED pending an administrator-authorized IIS inspection/configuration session. No database or IIS permissions were changed. Flutter integration and logout are paused by the explicit Stage 1 gate.

## Current IIS diagnosis

PASS: owner identity TALALS-LAPTOP\UC; LocalDB running with shared registration .\HumRahShared. Direct current Named Pipe accesses fyp_Humrah and confirms IIS APPPOOL\HumRahAPI server principal exists. BLOCKED: current Windows token is not elevated; prior appcmd inspection returned insufficient access to redirection.config. Current bounded IIS invalid-login request timed out, so HTTP 401/500 is not established on this run. No production configuration changed. Elevated read-only script Inspect-HumRahIIS.ps1 prepared. Valid login and authorized Profile NOT RUN.

## Clean deployment request — elevation gate

PASS: inspected Inspect-HumRahIIS.ps1; it contains only status/configuration reads and event metadata queries. BLOCKED: Windows Administrator role check again returned False even with tool sandbox escalation. The script was not run because its required elevation was absent. IIS export, deployment backup/promotion, pool configuration and recycling remain NOT RUN. No publishing screenshot was supplied in the current request. Previous direct-pipe database access passed; shared-alias/IIS connectivity remains unresolved. Do not republish over production or change connection strategy until elevated inspection and backups can run.

## Clean deployment follow-up

- PASS — IIS services, the .NET 10 ASP.NET Core runtime, ANCM V2, and required published application files are present. Published web.config specifies in-process hosting. Production JSON contains the JWT key and has no connection string override. The on-disk default still uses the private LocalDB name.
- PASS — MSSQLLocalDB was stopped. Started the existing instance as its Windows owner. Read-only database queries against both the private instance and the shared alias returned fyp_Humrah. This verifies owner-side access. IIS identity connectivity remains unverified.
- PASS — dotnet publish -c Release succeeded using a fresh temporary staging folder. The DLL, dependency and runtime manifests, and web.config are present. This was a CLI Folder Publish. No publishing screenshot was supplied. Live IIS promotion remains blocked.
- PASS — IIS GET /api/auth/login returned 405. FAIL — database-backed invalid login timed out even after starting LocalDB. Valid login, authenticated Profile, and recycle reliability are NOT RUN.
- BLOCKED — current Windows token is not elevated and AppCmd cannot read redirection.config. Live IIS and published configuration were not changed. Run Inspect-HumRahIIS.ps1 from Administrator PowerShell. If the expected path and pool match, Repair-HumRahIISLocalDb.ps1 verifies the shared alias, backs up configuration, applies the shared override, recycles HumRahAPI, and restores the prior Production file if the login probe fails. Script syntax passed.
- Flutter next phase uses http://127.0.0.1:8081 over ADB reverse after IIS verification.

- Windows Application event 1000 at 16:01:54 local time on 22 November 2026 recorded “Cannot create an automatic instance” after the owner-side restart. Both registered EF Core contexts read ConnectionStrings:DefaultConnection. The verified shared alias is therefore the candidate for the scoped IIS test.

## Stage 1 post-repair acceptance

- PASS — Production DefaultConnection targets the shared HumRahShared alias and fyp_Humrah with integrated authentication. JWT key presence confirmed without printing the value.
- PASS — IIS GET /api/auth/login returned 405 with Allow: POST. Invalid POST returned 401 with Login action’s invalid-credentials response. Visual Studio was closed during the check. Anonymous and invalid-Bearer requests to GET /api/profile/me returned 401.
- PASS — Inspected LoginRequestDto (identifier and password), login response (message, userId, accessToken, tokenType), authenticated GET /api/profile/me, and authenticated read-only GET /api/driver/vehicles backed by customDbContext.
- PASS — Checked Application events since the Production file write. IIS ANCM recorded lifecycle events 1032 and 1033. Four .NET Runtime event 1000 entries occurred at recycle time. None matched HumRah or LocalDB in their event messages. No later matching .NET Runtime errors were found.
- BLOCKED — Valid login/JWT, authenticated Profile and application DbContext test require an existing authorized test account. Additional app-pool recycle requires Windows Administrator elevation. The previous repair recycle succeeded as reported by the operator. Repeat HTTP checks after a fresh recycle are NOT RUN.
- PASS — Test-HumRahIISAcceptance.ps1 syntax check. It prompts locally for authorized test credentials, prints only test status or event metadata, and runs read-only HTTP checks before and after the IIS recycle.
- NOT RUN — Flutter changes and physical Android ADB reverse verification, pending completion of Stage 1. Next Flutter USB test uses IIS via http://127.0.0.1:8081.

## Stage 1 final acceptance — PASS

Operator verified invalid Login 401, valid Login 200 with JWT, authenticated Profile 200, and application DbContext Vehicles 200. IIS app-pool recycle passed and all essential requests passed again after recycle. This supersedes the earlier blocked entries.

## Stage 2 physical Android login

The existing HumrahApi defaults to IIS at http://127.0.0.1:8081. The Android debug network policy allows local HTTP loopback for ADB reverse. No IIS settings or Flutter layouts were changed.

## Current Flutter integration

Stage 1 IIS remains PASS based on the completed operator acceptance checks. Flutter uses `HUMRAH_API_URL` with `http://localhost:8081` as the IIS-host default. Other devices require a reachable IIS address.

| Feature | Flutter screen or service | IIS API | Status and evidence |
|---|---|---|---|
| Login | Login, HumrahApi | POST /api/auth/login | Wired. IIS invalid login 401 verified. Successful Flutter login NOT RUN. |
| Signup | Set password, Profile Setup | POST /api/auth/signup | Wired to account creation with profile and contacts. IIS empty payload 400 verified. Live creation NOT RUN. |
| Session and logout | HumrahApi, main, shared Profile | GET /api/auth/me | Secure token storage, startup validation and shared sign-out wired. Live restoration and logout NOT RUN. |
| Profile | Shared Profile, Personal Information | GET /api/profile/me, PUT /api/profile/personal | Wired. Widget test uses a simulated HTTP response. IIS anonymous guard 401 verified. Live save NOT RUN. Contact management and preferences remain local. |
| Driver verification | Existing verification form | POST /api/driver-verification/submit | Multipart submission wired. Two required vehicle fields collected in a final dialog. IIS anonymous status guard 401 verified. Live upload and standalone status/document retrieval NOT RUN. |
| Vehicles | My Vehicles, Vehicle Details | GET /api/driver/vehicles, GET/PUT /api/driver/vehicles/{id} | List and supported edit fields wired. IIS anonymous guard 401 verified. Live mutation NOT RUN. Document editing and publish selector still need integration. |
| Route preview | RoutingService | POST /api/routing/preview | Wired and maps geometry and metric units into existing map model. IIS anonymous guard 401 verified. Live route with JWT NOT RUN. |
| Rides | Driver and Rider ride screens | Existing ride, request, booking, lifecycle and tracking APIs | Pending. Publishing, incoming requests, Rider search and booking, lifecycle, GPS/ETA, history and ratings are not integrated in this change. |

Flutter dependency resolution passed. Final analysis reported no issues. All 26 Flutter tests passed after updating the profile test to use a test HTTP client. These checks do not establish successful authenticated device or full workflow integration. No test account was created and no private documents were submitted.

## Emergency contacts

The existing Flutter emergency contacts screen now uses GET and POST /api/profile/emergency-contacts, PUT and DELETE by contactId, and PATCH by contactId/primary. Saved data is reloaded from IIS after actions. The existing panel presents loading and retry states.

Live IIS checks — PASS: invalid login returned 401. Anonymous Profile and emergency contacts returned 401. BLOCKED: authenticated Flutter login, profile, logout, and emergency contact persistence require an authorized test account. No accounts or contact records were changed during live checks. Driver publishing and Rider booking remain pending.

## Driver and Rider ride integration

| Feature | Status |
|---|---|
| Driver publication | Verified vehicle picker uses GET /api/driver/vehicles. Publication sends the selected route ID, verified vehicle ID, named coordinates, ordered stops, offered seat numbers, luggage allowance and journey cost to POST /api/driver/rides. Leave Now submits a departure one minute ahead because the server requires a future time. The existing luggage choices map to zero bags for None and one bag for any other size. |
| Driver requests | The pending inbox reads /api/rides/{rideId}/requests. Accept and reject use server actions. Accepted seat numbers and locked fare come from the response. The current response does not provide rider coordinates, rated profile data, or historical booking rows. |
| Rider search and requests | The live mode uses /api/rider/rides/search and the join request endpoint. It displays server availability, obtains a fare quote on demand, and sends the rider's explicit approval. The request screen polls /mine and can withdraw a pending request. |
| Lifecycle and GPS | The driver arrival action starts the journey when needed and sends the arrival event. Boarding, drop-off and completion use server actions. The driver service submits fresh phone GPS periodically while the ride is active. |
| Booking and history reads | Implemented in source. See the verification below for IIS and live workflow status. |

Live IIS smoke tests returned 401 for anonymous Vehicles, driver inbox, Rider request status and booking ETA. Authenticated writes, GPS and the live two-account walkthrough are BLOCKED until authorized test accounts are available. The Rider request and fare test uses a simulated HTTP response.


## Booking, tracking, recovery and history — 2026-11-22

- Rider booking status and history read from `GET /api/rider/ride-history` and `GET /api/rider/ride-history/{rideId}/{requestId}`. The queries are scoped to the signed-in Rider. The response includes the request, ride state and optional persisted booking with seats, pickup/drop-off times and fare. The existing booking ETA API provides authorized live location and route ETA. Confirmed cancellation uses the existing booking cancel action and reloads the record.
- Driver My Rides reloads persisted ride, vehicle, itinerary and lifecycle state from `GET /api/driver/ride-history`. Opening a ride reloads its requests and bookings from `GET /api/driver/ride-history/{rideId}/requests`, scoped to the owning Driver. Active rides restore GPS submission and recorded pickup progress. Rider and Driver history use existing layouts.
- PASS — `flutter analyze --no-pub`: No issues found. `flutter test --no-pub --reporter expanded`: All 27 tests passed. The Rider mock HTTP fixture verifies the booking ID, locked fare, assigned seats, GPS/ETA parsing and cancellation route followed by status reload.
- PASS — `dotnet test Humrah.Backend.Tests/Humrah.Backend.Tests.csproj --no-restore --verbosity minimal`: 61 passed, 0 failed, 14 skipped. SQL integration writes remained disabled. Release publish to a temporary staging directory succeeded.
- BLOCKED — IIS deployment. The existing IIS instance returned HTTP 404 for the new Rider route before deployment. AppCmd could not read IIS redirection.config due to insufficient permissions. The running site was left unchanged.
- BLOCKED — Authenticated two-account publish-to-history walkthrough, real GPS/ETA, restart and persistence verification, and live authorization, cancellation, duplicate-request and seat-limit checks. No authorized test accounts or write-test approval were available.
- NOT RUN — Physical-device walkthrough and the 14 SQL integration checks. No account records, application data, database schema or IIS settings were changed.

## Final deployment and end-to-end test attempt — 2026-11-22

| Check | Evidence |
|---|---|
| Release staging | PASS — Release publish exited 0. The staged runtime in fyp_Humrah/bin/HumRahIisStage contains 29 root DLLs, including fyp_Humrah.dll with RideHistoryController. |
| Live IIS deployment | BLOCKED — Deploy-HumRahIis.ps1 passed parsing and stopped at the Windows Administrator preflight with exit 1. IIS remained on the previous build. GET /api/rider/ride-history and GET /api/driver/ride-history both returned 404. No files or IIS settings were changed in the live deployment. |
| Live negative authentication | PASS — Invalid POST /api/auth/login returned 401. GET /api/profile/me with a malformed bearer token returned 401. Expired signed JWT coverage was NOT RUN. |
| Authenticated workflow | BLOCKED — Valid Login/JWT, Profile, Vehicles, booking, cancellation, lifecycle, GPS/ETA, history, ownership and restart read-back require the new deployment and two authorized test accounts. Physical GPS and Android workflow were NOT RUN. |
| Flutter | PASS — flutter analyze --no-pub reported no issues. flutter test --no-pub --reporter expanded passed all 27 tests. The Rider test checks rating submission plus persisted rating read-back with a mock HTTP server. |
| Backend | PASS — 61 passed, 0 failed, 14 skipped. |
| Dedicated SQL writes | BLOCKED — The 14 write tests were skipped pending disposable database identity confirmation and write authorization. |

Rider completed-trip feedback now uses the existing rating API and confirms what was saved through its status endpoint. The live trip summary displays the persisted final fare. The audit found local-only Driver preference editing and no verified catalog mapping for its two controls. Driver rating UI, authenticated verification and vehicle document workflows, and emergency-contact read-back remain unverified. Saved Rider routes have no connected server flow. Notifications remain deferred.

Run this from an Administrator PowerShell to deploy the staged release. The script verifies the bound path and pool, backs up the runtime files it changes and IIS configuration, preserves Production settings and uploads, and restores changed runtime files if the startup smoke checks fail.

```powershell
& 'D:/fyp_Humrah/docs/testing/Deploy-HumRahIis.ps1'
```

After successful deployment, run the two-account authenticated walkthrough and read back each mutation. Use the separate SQL integration database only after explicit write-test authorization.

## Live IIS deployment confirmation — 2026-11-22

**PASS** — The Administrator deployment reported that the new routes require authentication and invalid login returns HTTP 401. Live directory: `D:/HumRahPublished`. Deployment backup: `D:/HumRahDeploymentBackups/HumRah-20261122-171801-303`. This supersedes the earlier deployment blocker. Authenticated reads and writes require separate verification.

- **PASS — Live authentication smoke checks.** Anonymous GETs returned HTTP 401 for both history lists, Rider booking details, Driver ride requests, booking ETA, Profile, emergency contacts, vehicle list/details, Driver preferences, verification status, document list/download, and booking rating status. These checks establish route availability and anonymous access denial.
- **PASS — Automated suites.** Flutter analyze reported no issues and all 27 Flutter tests passed. Backend reported 61 passed, 0 failed, and 14 skipped.
- **BLOCKED — Authenticated workflow.** Booking/history payloads, GPS/ETA, seat allocation and locked fare, both users' lifecycle states, persistence, cancellation, duplicate requests, seat limits, cross-account ownership, and app restart were not exercised against IIS. This requires two dedicated authorized accounts, a secure sign-in method, and permission to create and update test records.
- **BLOCKED — Dedicated SQL integration.** The 14 SQL cases remained skipped. They require confirmed disposable database identity and write authorization. No SQL or live application records were changed.
- **Source audit.** Profile, emergency contacts, verification submission and vehicle reads are wired. Driver preferences remain local-only. Driver rating and saved Rider routes lack complete Flutter integration. Verification and vehicle document read-back remain unverified.
- **NOT RUN — Physical-device end-to-end walkthrough and real GPS.**

## Existing-account IIS walkthrough preparation

The local read-only runner is Test-HumRahIisReadOnly.ps1. It prompts for each existing account in PowerShell with masked password input. It reports status codes and selected field comparisons. No credentials or bearer tokens are recorded in the checkpoint.

| Step | Request and read-back |
|---|---|
| Sign in and select vehicle | Both accounts POST /api/auth/login. Driver GET /api/driver/vehicles, select a verified vehicle owned by that account. |
| Prepare and publish | Driver POST /api/routing/preview, then POST /api/driver/rides with the selected route and vehicle. Confirm the new ride via GET /api/driver/rides/{rideId}. |
| Discover and request | Rider POST /api/rider/rides/search for the matching route, POST /api/rides/{rideId}/requests, then verify the assigned request ID in Rider history and the Driver inbox. |
| Approve and accept | Rider POST the fare-quote route under the request and its /approve action using the returned route/version/amount. Driver POST the request /accept action. Read the new booking from both accounts and compare ride and booking IDs, assigned seat numbers, locked fare and status. |
| Journey lifecycle | Driver POST the ride /start, then /bookings/{bookingId}/arrive, /board, and /dropoff under /api/driver/rides/{rideId}. Check both histories after each step. After individual drop-off, verify the ride is still InProgress, then POST /complete and verify Completed in both histories. |
| GPS, ETA and restart | During the authorized active ride, confirm GPS through the existing driver location endpoint, read Rider booking tracking and ETA, and re-open both apps from a fresh session to check persisted values. |
| Isolated edge cases | Use only ride and request IDs created for this test. Verify duplicate requests, seat limits and confirmed pre-departure cancellation separately. Check unauthorized access with the second account and verify no unintended seat, fare or booking changes. |

Live test mutations are BLOCKED pending explicit write approval. The physical app test and dedicated SQL write suite have not been run in this attempt.

**PASS** — Flutter analyze reported no issues, all 27 Flutter tests passed, and backend tests returned 61 passed, 0 failed, 14 skipped.

**PASS — Authenticated IIS reads.** Both existing test accounts returned HTTP 200 on Login with a JWT and user ID. Both returned 200 for Profile, Emergency Contacts, their respective Preferences API, and Ride History. The Driver also returned 200 for Vehicles, Verification Status, and Documents.

**NOT RUN — Record-specific authenticated checks.** Driver history had no existing ride for request read-back, and Rider history had no existing booking for booking detail, cross-account denial, or ETA. No accounts or application records were created or updated.

**BLOCKED — Test mutations and persistence.** Awaiting explicit approval before publishing, requesting, approving, accepting, recording lifecycle/GPS events, or testing cancellation. The 14 dedicated SQL tests remain skipped.

## Authorized demo vehicle setup

- **PASS** — Both existing test accounts authenticated against IIS. The Driver vehicle list returned 200 with no eligible verified vehicle.
- **FAIL** — The authorized demo submission sent eight synthetic, visibly labeled images through the existing multipart verification endpoint. IIS returned 500. The .NET Runtime event reported SQL Server error 547 for CK_DriverDocument_DocumentType.
- **PASS** — Read-only inspection of the live check constraint confirmed that it accepts CNIC_FRONT, CNIC_BACK, IDENTITY_PHOTO, LICENSE and VEHICLE_REGISTRATION. The backend also inserts VEHICLE_FRONT, VEHICLE_REAR and VEHICLE_SIDE, which the constraint rejects. The service uses a transaction and deletes staged uploads on failure. Rollback read-back was not independently exercised.
- **BLOCKED** — Ride publishing and the remaining walkthrough require an eligible vehicle. The smallest proposed change is to extend the existing check constraint to accept those three existing backend document types. No schema changes were made. Dedicated SQL write tests remain outside this approval.

## Driver preferences, Driver ratings and Saved Routes

- Driver profile now loads the server's Music and Pets preference catalog, saves selected options through the existing PUT endpoint and reloads the displayed values. Detour and luggage remain ride-level controls.
- Drivers can rate completed Rider bookings from the completion screen and history details. The dialog checks server eligibility and reads back the saved rating.
- Saved Routes create, list, edit and delete are wired in Flutter and in the backend source. The owner-scoped API reuses RiderTripPlan for addresses, coordinates and record ownership. The optional name requires a nullable RiderTripPlan.SavedRouteName column (nvarchar(60)). No DDL or IIS deployment was performed. Existing IIS does not have the new endpoint.
- PASS — Flutter analyze clean. Flutter tests: 28 passed, including a mock saved-route CRUD and read-back test. Backend tests: 61 passed, 0 failed, 14 skipped.
- NOT RUN — Authenticated Driver preference and rating writes on IIS. BLOCKED — live Saved Routes until the column is approved and the backend deployed.

## Live driver document constraint repair

**PASS** — With explicit approval, updated CK_DriverDocument_DocumentType on dbo.DriverDocument in fyp_Humrah via the HumRahShared LocalDB alias. SQL Server confirmed the constraint is enabled and trusted and allows all five existing types plus VEHICLE_FRONT, VEHICLE_REAR, and VEHICLE_SIDE. The transaction changed no columns or application rows. IIS files and settings were unchanged.

**NOT RUN** — Authenticated Flutter resubmission and vehicle/photo read-back after the repair.

## Offer Ride verification and additional vehicles

- Offer Ride reads persisted driver verification from the IIS status endpoint before resolving pickup or destination. An unverified driver sees the existing Verification Required dialog. The app rechecks the database-backed status after the verification form returns.
- Profile → My Vehicles → Add Vehicle opens initial verification for an unverified account. A verified driver can submit an additional vehicle through the new multipart POST /api/driver/vehicles. Its registration document and three labeled vehicle photos are required. The EF Core transaction saves the vehicle and photo records together. Duplicate plates are checked across registered vehicles after ignoring case, spaces and hyphens. The ride vehicle picker reloads after returning from My Vehicles.
- PASS — Flutter analysis clean, 28 Flutter tests passed, 61 backend tests passed, 14 SQL tests skipped. Live metadata confirmed all eight document types are allowed.
- NOT RUN — Authenticated device verification of the dialog, additional vehicle creation and duplicate rejection. The new backend endpoint has not been published to IIS. No database records or schema changed during this implementation.

## Optional secondary contact at signup

- Flutter validates the primary signup contact and marks the secondary field optional in profile setup. Blank contact fields are omitted from the signup JSON. If supplied, either contact must meet its format and length rules. Emergency contact requirements are unchanged.
- ASP.NET Core signup requires one valid contact. Identity's unconditional email requirement was disabled. Existing signup and profile checks and SQL unique indexes continue to enforce uniqueness.
- Live read-only SQL inspection verified nullable Email, NormalizedEmail and PhoneNumber, filtered unique indexes for non-null contacts, and CK_User_EmailOrPhone requiring one nonblank contact. No schema change was needed.
- PASS — Flutter analysis clean, 30 Flutter tests passed. Backend 69 passed, 0 failed, 14 SQL tests skipped. NOT RUN — New-account signup on live IIS. Source changes were not deployed and no accounts were created.

## Latest IIS deployment confirmation

- PASS — Administrator deployment and smoke checks reported success. Backup: `D:/HumRahDeploymentBackups/HumRah-20261122-194047-345`.
- PASS — Independent anonymous POST to `/api/driver/vehicles` returned HTTP 401. No vehicle records were created.
- NOT RUN — Authenticated additional vehicle creation, duplicate rejection, and phone-only or email-only account creation against the new IIS deployment. Saved route persistence still requires the pending name column.

## Saved driver documents and route preview repair

- PASS — Authenticated IIS document list returned all eight uploaded document types. Flutter now loads the saved checklist, license expiry, registration and vehicle images and opens private downloads with the current session. Vehicle photos use registration metadata, with a legacy match for the initial verification uploads.
- FAIL (before deployment) — Authenticated IIS route previews returned 503 with and without a stopover. The same .NET provider request returned 403 without a User-Agent and 200 with HumRah-FYP/1.0. The staged backend now sends that header. Flutter surfaces the API error and offers retry on the route and stopover screens.
- PASS — 31 Flutter tests passed. Backend 69 passed, 14 SQL tests skipped. Release publish to HumRahIisStage succeeded.
- NOT RUN — Post-deployment authenticated route previews and rebuilt Android file previews. No database writes or IIS changes were performed.

## OSRM User-Agent fix deployment — 2026-11-22

- PASS — IIS deployment smoke check succeeded. Backup: D:/HumRahDeploymentBackups/HumRah-20261122-201321-350.
- PASS — Deployed POST /api/routing/preview returned HTTP 401 without authentication. GET returned 405, consistent with the POST-only route. Documents and vehicles returned HTTP 401.
- NOT RUN — Authenticated route previews with and without stopovers after deployment, or Android end-to-end ride publishing. These need to be retested in the rebuilt Flutter app.

## Flutter snackbar diagnostics

All 55 snackbar call sites across 36 screen files now use HumrahSnackBar. Debug builds show a source file/line and API failures include the method, endpoint and HTTP status. Timeout, connection and secure-storage failures have distinct messages. API validation details are shown for all forms. Headers, tokens and request bodies are excluded from the added diagnostics. Technical labels are limited to debug builds. PASS — Flutter analysis clean and 31 Flutter tests passed. NOT RUN — Manual Android snackbar walkthrough after rebuild.

## Flutter switched to source backend — 2026-11-22

- Flutter's shared client defaults to http://localhost:5275, matching the existing HTTP launch profile in the source project. The source backend was started with dotnet run --project fyp_Humrah/fyp_Humrah.csproj --launch-profile http.
- Android port 5275 forwards to the host source backend. The former port 8081 relay was removed. The rebuilt debug APK was installed and launched on the physical phone with HUMRAH_API_URL=http://localhost:5275.
- PASS — Source backend reports listening on port 5275. Profile, Vehicles and Documents reject anonymous access with 401. Invalid login returned 401 through the database-backed login flow. The phone received HTTP 401 from the source Profile API.
- PASS — Source and published connection configurations point to the same database, confirmed through a read-only database identity comparison. Sixteen missing existing upload files were copied into the source private storage without overwriting existing files. PrivateUploads remains ignored by Git.
- PASS — Flutter analysis clean, 31 Flutter tests passed. Existing compiled backend test suite returned 69 passed, 0 failed, 14 skipped.
- BLOCKED — Valid logins and authenticated read-back await masked credential entry in Test-HumRahSourceReadOnly.ps1. No account or application records were created or updated.
- The source backend must remain running during app use. To start it again, run the command above from D:/fyp_Humrah.

## Source HTTP 307 repair and authenticated verification

- Reproduced GET http://localhost:5275/api/profile/me returning 307 with Location https://localhost:7150/api/profile/me under the HTTPS source launch profile.
- Corrected Program.cs so Development accepts HTTP directly. Rebuilt and started the source backend with both HTTP and HTTPS listeners to verify the original failure condition.
- PASS — Profile, Vehicles and Documents now return 401 to anonymous HTTP requests with no Location header. Invalid database-backed Login returns 401 without redirect. The connected phone receives HTTP 400 for an empty signup payload, proving that HTTP reaches API validation without creating an account.
- PASS — Existing Driver test-account login returned 200 and JWT. Authenticated Profile, Vehicles, Driver History and Documents returned 200. An authenticated private document download returned nonempty bytes. Route preview returned 200 both without a stopover and with one stopover, with the expected leg counts.
- PASS — Flutter analyze clean, 31 Flutter tests passed. Backend 69 passed, 0 failed, 14 dedicated SQL tests skipped.
- NOT RUN — Complete Driver–Rider journey through Android screens during this repair. No user or ride records were changed.
- Source backend remains running at http://localhost:5275.

## Dialog controller lifetime repair

Fixed premature disposal during route closing animations in the custom journey price, license details and both local pickup message-draft dialogs. Inputs now use field-owned state. License date selection checks that the dialog is still mounted after the picker returns. PASS — Flutter analysis clean, all 31 existing tests passed. A new focused widget test also passed for invalid amount validation, save, cancel, reopening and screen removal while the price dialog is open. Physical Android retest remains NOT RUN.

## Published ride join verification

PASS — Driver signed in by email and Rider by phone through the source API on port 5275. The Rider submitted request 1 for the selected published ride 1. Read-back confirmed Pending in Rider booking history and the same request in the owning Driver inbox. Fare approval and Driver acceptance were not performed in this check.

## Request card fare approval corrections

Driver requests now map the persisted approvedFare, distinguish pending approval from approved and locked amounts, disable acceptance before Rider approval in both screen and live service, and poll for refreshed approval state while the screen is mounted. Removed the user-visible IIS label and misleading fare-after-acceptance and demo-match copy. Rider fare review is accessible in the footer, and live bookings no longer display an offline-demo notice. Common fare, seat and request conflicts now show actionable messages with existing debug diagnostics. PASS — Flutter analysis clean and 34 tests passed, including fare approval and zero-fare cases. NOT RUN — Updated two-device/manual acceptance walkthrough after rebuild.

## Request 2 fare approval and endpoint itinerary fix

Initial quote returned 422 because booking pickup/drop-off repeated the Driver endpoints in the routing request. BookingItineraryService now collapses adjacent duplicate routing coordinates while retaining logical stops, zero-distance legs and arrival times for fare and lifecycle calculations. PASS — Backend tests 70 passed, 0 failed, 14 skipped, including the new endpoint regression. Source backend restarted on port 5275. PASS — Rider approved Request 2 on Ride 1 for PKR 100.00. Authenticated booking read-back confirmed the same approved amount. Driver acceptance has not been performed.

## Test ride completion

PASS — Driver authenticated by email. Booking 1 on Ride 1 was Onboard. Drop-off API succeeded and read-back confirmed Completed with actual pickup/drop-off timestamps. Overall completion API succeeded and Driver history confirmed Ride 1 Completed. Synthetic GPS updates at drop-off and destination were rejected with HTTP 422, so simulated location relocation was not achieved. Settlement verification failed because FinalAmount remains null. Read-only SQL confirmed the accepted and locked amounts remain PKR 100.00, CalculationStatus Locked, and both ride and booking Completed. Fare finalization requires the existing separate settlement action and was not performed in this run.
