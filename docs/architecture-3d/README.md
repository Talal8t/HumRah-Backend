# HumRah Backend Execution Explorer

From the explorer directory, start the local app with PowerShell.

```powershell
cd D:\fyp_Humrah\docs\architecture-3d
npm run dev
```

Open the address Vite prints. To serve the production build, run `npm run build` and then `npm run preview`. The browser loads assets from this local server. The explorer uses synthetic records and runs independently of SQL Server, the backend, Flutter and internet services.

## Ride walkthroughs

Choose the numbered **Ride walkthroughs** in the Scenario menu. The first eight stories follow matching direction, equal-leg cost sharing, fare consent, whole-ride seat reservation, individual drop-offs, booking recovery, message retries and independent map dependencies. Walkthroughs 09–13 cover the start window, boarding order, no-show waiting time, pre-departure cancellation and ride ownership/version checks. On the last step, **Next walkthrough** opens the following story. Walkthrough 03 follows the current backend contract. Missing rider consent returns 400 on creation and acceptance above the agreed maximum returns 409.

## Follow a request

1. Select a scenario below the scene and press **Play**. The moving packet follows the arrow from the named sender to the receiver. Its label shows the operation and a payload preview. The strip below the scene explains why it is sent.
2. Click the packet or its label to freeze it. The inspector shows the calling source line, method, input, output on arrival, validation and next step. Press **Play** to resume at the same position. Drag to orbit, right-drag to pan, and scroll to zoom.
3. Open **Transaction** to inspect tracked changes, SQL writes awaiting commit and committed records. Expand a row change for its previous and updated values. Click a table name to see the affected columns in Database Explorer.
4. **Next**, **Previous** and the timeline select the state after a step arrives. **Restart** restores the initial fixture. Switching scenarios resets playback.

| Scenario | What to look for |
| --- | --- |
| Login | Hamid signs in. A session and a refresh-token hash become durable together. |
| Booking acceptance | Talal accepts Hamid’s request. Follow the temporary booking key, the assigned seat, the locked fare and the two participant notifications. |
| Refresh rotation | Hamid’s old token is consumed, the session is updated and the replacement refers to the old token. Distinct hashes use safe synthetic labels. |
| Offline vector tile | An XYZ request becomes a TMS row in read-only SQLite. Zoom 3, x 5, y 2 reads row 5. |
| Booking rollback | An illustrative exception at the last notification save undoes the earlier uncommitted booking, fare, seat and stops. |
| Final-seat competition | Hamid’s request wins. Tayyab’s first acceptance sees a stale ride version. A fresh retry reaches the capacity check and returns HTTP 409. |

The synthetic clock, account IDs and selected database columns are fixed for reproducible playback. The booking example follows a public, rider-initiated request. Account 101 is Talal, account 201 is Hamid, and account 202 is Tayyab. The source catalog lists declarations and routes. The original scenarios independently reference the source of the operations they illustrate.

## Offline maps and OSRM

Select **Offline Maps and OSRM** in Visualization mode. Open **Infrastructure** and choose **Play the connected journey** to follow one Pakistan extract through preparation, local storage, application startup, place selection and a simulated road-route response. Use the timeline to jump directly to either search, a SQLite read or the final route choice.

| View | Try it |
| --- | --- |
| Infrastructure | Expand the resource tree and select a file for its measured size, producer, consumer and role. Open the historical commands to see the actual preparation arguments. |
| OSM objects | Select a restriction or building, then animate four nodes joining into one road. |
| Vector tiles & SQLite | Compare zoom 0, 1 and 2. Select a measured archive row and follow its byte count and hexadecimal prefix into the HTTP response. |
| Directed roads | Compare the 4 km town route with the faster 8 km bypass. Change direction to see the effect of the one-way road and private gate. |
| OSRM queries | Compare two returned geometries. Add five stops, request visual steps, or select a failure to inspect the resulting HTTP status. |
| Place lookup | Search Saddar or Islamabad, try punctuation, or switch to reverse lookup to inspect the five-kilometre candidate search. |

The four stores serve different purposes. SQL Server holds application records, MBTiles holds vector geometry, the separate location SQLite index supports name and proximity queries, and local OSRM reads its prepared road graph. The explorer bundles measured resource metadata and bounded samples. Its teaching roads, places, timings and route choices are synthetic. Offline reload requires the explorer's local web server. The backend and Docker can be stopped during the demonstration.

## Verification

```powershell
npm test
npm run build
npm run test:browser
```

The Playwright runner starts and closes a loopback production preview. It uses the local Edge installation on this PC. Set `HUMRAH_BROWSER` for another installed Chromium executable or `HUMRAH_TEST_URL` for an existing local preview. Results and limitations are in [VERIFICATION.md](VERIFICATION.md). The older build is available in `legacy-dist/`.
