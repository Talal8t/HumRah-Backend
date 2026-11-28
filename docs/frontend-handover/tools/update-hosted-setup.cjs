const fs=require('fs'),p=require('path'),d='D:/fyp_Humrah/docs/frontend-handover';let f=p.join(d,'FRONTEND-INTEGRATION-GUIDE.md'),s=fs.readFileSync(f,'utf8');const setup=`## Setup: backend stays on the owner's PC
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

`;s=s.replace('## Start here',setup+'## Start here');s=s.replace('3. Set baseUrl for the environment. The isolated Testing API is http://127.0.0.1:5285 on the host PC. A phone must use the reachable host LAN address and port. localhost on a phone means the phone itself.','3. Set baseUrl using the connection method above. The API owner keeps the backend on their PC; the frontend team uses an approved tunnel or HTTPS gateway.');fs.writeFileSync(f,s);
const envfile=p.join(d,'HumRah.postman_environment.json');let env=JSON.parse(fs.readFileSync(envfile));env.name='HumRah — Owner-hosted backend (configure access)';env.values.find(x=>x.key==='baseUrl').value='';fs.writeFileSync(envfile,JSON.stringify(env,null,2));const apiFile=p.join(d,'HumRah.openapi.json');let a=JSON.parse(fs.readFileSync(apiFile));a.servers=[{url:'{apiOrigin}',description:'Owner-hosted API. Replace apiOrigin with supplied HTTPS gateway origin or desktop SSH tunnel URL; see setup guide.',variables:{apiOrigin:{default:'http://127.0.0.1:15285',description:'Desktop tunnel example ONLY: requires an active SSH tunnel. Phones use the supplied trusted HTTPS gateway.'}}}];fs.writeFileSync(apiFile,JSON.stringify(a,null,2));let h=fs.readFileSync(p.join(d,'API-HANDOVER.html'),'utf8');h=h.replace(/<details><summary>Read the complete integration guide<\/summary>[\s\S]*?<\/pre><\/details>/,'<p><a href="INTEGRATION-GUIDE.html">Read setup, owner-hosted access and the complete integration guide</a></p>');fs.writeFileSync(p.join(d,'API-HANDOVER.html'),h);console.log('Updated setup guide, OpenAPI server variables, Postman environment and endpoint-guide link.');
