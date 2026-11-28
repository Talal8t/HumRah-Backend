# HumRah demo quick guide

## 1. Start services in this order

1. SQL Server LocalDB: PowerShell command `sqllocaldb start MSSQLLocalDB`. The configured main catalog is `fyp_Humrah`. Do not use Testing credentials or switch catalogs to hide a connection error.
2. Start the installed Docker Desktop application. Existing installation: `%LOCALAPPDATA%\Programs\DockerDesktop\Docker Desktop.exe` (check the actual shortcut if different).
3. Start the existing container: `& "$env:LOCALAPPDATA\Programs\DockerDesktop\resources\bin\docker.exe" start humrah-osrm`. It is already configured for local port 5000; do not recreate it or download new data for the demo.
4. Confirm the local files exist: `D:\HumRah.Infrastructure\data\tiles\pakistan.mbtiles` and `D:\HumRah.Infrastructure\data\locations\locations.db`.
5. Open `D:\fyp_Humrah` in Visual Studio. Select the existing `usb-http` launch profile. Or run `dotnet run --project D:\fyp_Humrah\fyp_Humrah\fyp_Humrah.csproj --launch-profile usb-http` in PowerShell. This uses Development at `http://127.0.0.1:5275`.
6. Open `http://127.0.0.1:5275/openapi/v1.json`. This project exposes the OpenAPI document; a built-in Swagger UI at `/swagger` is not configured. Import the handover OpenAPI file into the team's API client for a readable reference.
7. Start Flutter with the configured API base URL. Use its existing shared client; change the host centrally, not inside each screen.

## 2. Feature and database safety

All five approved flags are enabled in `appsettings.Development.json`: SavedPlaces, MessageIdempotency, VehicleManagement, AuthCompletion and JourneyShare. `MainDatabaseUpgrade:Approved` is an explicit Development-only gate. Startup also compares the main schema fingerprint with the rehearsed target and runs existing feature guards. It never creates tables or runs upgrade SQL.
Testing remains separate at `127.0.0.1:5285`, with its original restricted principal and loopback/isolation guard. Do not point automated mutation tests at main. Do not rerun the upgrade script on the upgraded catalog.
The smoke run disabled `Notifications:WorkerEnabled` to avoid reminder/delivery writes. Normal startup defaults to enabled, so reminders/notifications may perform their intended business writes during demonstration.

## 3. Read-only service checks

- Database: `sqlcmd -S '(localdb)\MSSQLLocalDB' -E -d fyp_Humrah -Q "SELECT DB_NAME(); SELECT COUNT(*) AS Tables FROM sys.tables WHERE is_ms_shipped=0;"` - expect the main name and 34 tables.
- API: `curl.exe -i http://127.0.0.1:5275/api/Auth/me` - expect 401 without a JWT. That proves the authentication boundary is reachable; it does not prove an authenticated workflow.
- OpenAPI: open `/openapi/v1.json` - expect 200.
- OSRM: open `http://127.0.0.1:5000/route/v1/driving/73.0479,33.5651;73.0479,33.6844?overview=false` - expect JSON code `Ok`.
- Tiles: `curl.exe -I http://127.0.0.1:5275/api/tiles/0/0/0.pbf` uses HEAD, which this controller does not explicitly expose. Use a normal GET in the browser/API client instead; expect a binary tile, not JSON.
- SignalR: an anonymous POST to `/hubs/humrah/negotiate?negotiateVersion=1` returns 401. Real authenticated live delivery is checked with an authorized session, not by this anonymous check.
- Private files: files remain in `fyp_Humrah\PrivateUploads`; do not expose that directory as static/public content. Fetch through authorized document/photo endpoints only. The upgrade preserved hashes of 16 existing files.

## 4. Connect another PC or phone

`127.0.0.1` means the current device. A frontend on another PC cannot use the owner's loopback URL directly. For a desktop SSH tunnel, the owner first provisions authorized SSH access. The developer then runs `ssh -N -L 15275:127.0.0.1:5275 <ssh-user>@<owner-PC-address>` and uses `http://127.0.0.1:15275` on that developer PC. Keep the tunnel open. No SSH service was installed/configured in this batch.
For phones/LAN access, use a trusted HTTPS gateway/certificate or an explicitly configured HTTPS listener on the owner's PC. Resolve the host from the device and permit only the intended network/port. Current HTTP middleware redirects non-loopback requests to HTTPS: merely changing the host to a LAN IP on port 5275 will not complete setup. Do not disable TLS checks. Browser Flutter Web additionally needs a same-origin gateway or an explicitly approved CORS origin; the current Development CORS origin is `http://localhost:8085`.
Only the owner runs SQL/OSRM. The frontend talks to the API and `/hubs/humrah`, not SQL Server directly. Remote/LAN, firewall, certificates and physical-device tests were not configured or verified by this upgrade.

## 5. Common problems

- Database unavailable: start LocalDB, confirm configured instance/catalog and the current Windows identity. Never paste connection secrets into logs. Check read-only SQL before restarting everything.
- Schema fingerprint mismatch: stop and compare metadata against the approved upgrade. Do not turn off the guard or run automatic schema repair.
- Address in use: stop only your identified older backend process/Visual Studio session; do not kill unknown processes.
- OSRM unavailable: check Docker Desktop and `docker ps`; start the existing `humrah-osrm` container. Check port 5000 and local road resources; do not replace failures with straight-line routes.
- Map unavailable: check the two configured local files and tile response. A missing tile can return 404; Flutter still needs a compatible local style, glyphs and sprites.
- JWT 401: login again or use coordinated refresh rotation. Old pre-session tokens may be rejected once AuthCompletion is enabled. Never log tokens or repeat an old refresh token blindly.
- SignalR: confirm the same API origin, current JWT, `/hubs/humrah`, WebSocket forwarding and REST resync after reconnect. A disconnected socket does not cancel a ride.

## 6. Viva: short answers

- Why Database First? SQL Server defines the schema; EF models map the existing tables. We did not use EF migrations or overwrite all scaffolded models.
- What is a foreign key? A database rule that links valid parent records, such as a document to its owned vehicle. A composite FK checks more than one column together.
- Why a transaction? Related writes commit together or roll back, so a booking does not survive without its required related changes.
- What is rowversion? A SQL-generated concurrency value. A stale client must refresh rather than overwrite newer changes.
- Why token hashes? The database does not need to store reusable raw refresh/recovery/share credentials.
- JWT versus SignalR? JWT authenticates API and hub access; SignalR gives realtime refresh hints. REST remains the source of the latest authorized state.
- What does OSRM do? It calculates road routes from local road data. It does not provide guaranteed live traffic information.
- How does matching work? Candidate rides are checked against route geometry, timing/capacity and preferences, then eligible candidates and server-calculated quotes are returned.
- Why is the seat not reused on another segment? V1 reserves an accepted seat for the entire ride. The fare can still be segment-based.
- Does SOS call emergency services? No. It records the event and returns emergency-contact information; no automatic external dispatch is claimed.
