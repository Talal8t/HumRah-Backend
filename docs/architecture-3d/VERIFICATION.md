# HumRah 3D Explorer verification

## Ride walkthroughs 09–13 · 29 November 2026

Five lifecycle stories add 17 transfers. All 46 automated tests and 30 headless Edge browser checks passed. The tests cover state at rejected attempts, rewind and sequential navigation through all 13 stories. The production build passed with the existing chunk warning (731.60 kB main JavaScript, 197.38 kB gzip). Verification used synthetic explorer data.

## Eight ride walkthroughs · 29 November 2026

All eight numbered walkthroughs were selected in order in headless Edge. Each final step could be rewound and replayed with identical state. The Next walkthrough button advanced through all eight. The final suite passed 40 unit tests and 25 browser checks. The production build passed with a 727.03 kB main JavaScript chunk (195.87 kB gzip), above the existing 500 kB warning threshold. All scenarios used local fixtures.

## Batch 2 · 29 November 2026

The explorer now contains **53 scenarios and 670 animated transfers**. This adds 47 scenarios and 500 transfers to Batch 1. The existing tile scenario grew from seven to twelve transfers. The 82-step **HumRah — From Raw Map Data to Road Route** joins historical preparation, startup, two place searches, caller selection and a simulated OSRM response. Totals count repeated operations in different scenarios.

| Implemented paths | Evidence and boundaries |
| --- | --- |
| OSM, Planetiler and location-index preparation | The local command history records Planetiler 0.10.2, an auxiliary download, the offline build, and the Release index builder. The builder reads named nodes and ways, creates indexes and checks the output. Individual Planetiler processing stages are educational reconstructions. No elapsed-time evidence confirmed the reported 35 minutes. |
| OSRM preparation and startup | Historical extract, partition, customize and routed commands, car profile, prepared MLD files and an inspected read-only container mount. The observed service was bound to loopback port 5000. Program registers typed HttpClient, IMapTileService, ILocationService and static map assets. |
| Tiles and assets | TilesController.GetTile and MapTileService.IsValidTile/GetTile implement bounds, XYZ-to-TMS conversion, read-only SQLite, nullable tile data and conditional gzip. The measured 331,714,560-byte archive contains the tiles view. Its sampled world tile is 7,546 bytes. The original zoom-3 teaching example uses synthetic bytes. Style, glyph and sprite requests use static middleware. |
| Name and reverse lookup | LocationsController and LocationService validate, tokenize, prefix-match, rank or compute the nearest named point within 5 km. The original location index has 221,532 records. Interactive rows are a nine-place synthetic corpus with measured SQLite FTS5 scores. |
| Route and comparisons | RoutingController.GetRoutes, OsrmRoutingService.GetRoutesAsync and OsrmStepReader.Read validate and map ordered coordinates, legs, steps and waypoints. With stopovers the backend disables alternatives. Failure playback returns an error without road geometry. The small directed graph illustrates distance versus time independently of OSRM's MLD algorithm. |

The infrastructure tree contains 37 selected files. Sizes, limited byte prefixes, schema definitions, style sources and command evidence are bundled in src/mapping/evidence.json. The displayed locations, OSM objects and route geometry are educational fixtures. The selected route is chosen by the API Request Simulator after the response. No backend tests, database writes, asset regeneration or container changes were required.

**Changed files.** The mapping views, fixtures, packet flows and diagrams are in src/mapping/. The integration uses src/main.js, src/scenarios.js, src/packet-scene.js and src/inspectors.js. Verification changes are in tests/mapping.test.js and tests/browser.cjs. README.md contains the demonstration instructions.

| Command | Result | Final evidence |
| --- | --- | --- |
| npm test | PASS | 32 passed, 0 failed, 0 skipped. Includes all 18 prior tests. In-memory SQLite exposed incorrect prefix keys for اسلام آباد and café. Corrected the fixture and normalization and reran the full suite. |
| npm run build | PASS | Vite 8.3.8, 31 modules. Main JS 718.63 kB, 192.62 kB gzip. The catalog, schema and mapping workbench load separately. The main chunk still exceeds the 500 kB warning threshold. |
| npm run test:browser | PASS | 17 headless Edge checks, including all 10 Batch 1 checks. Fixed an ambiguous test locator and reran against the final production build. Desktop 1440 × 900 and mobile 390 × 844, zero console errors, unhandled errors or external requests. |
| Offline browser | PASS | Connected playback with browser networking disabled after load. Cold page reload and lookup from a running loopback web server with all other origins blocked. |
| Live API route, dataset rebuild, physical phone | NOT RUN | Explorer acceptance used local simulation and desktop browser viewport emulation. |

Browser captures are in [desktop](test-results/mapping-desktop.png) and [mobile](test-results/mapping-mobile.png).

## Batch 1 · 29 November 2026

The local production build demonstrates six source-linked scenarios. The fixture clock and records are synthetic. Each packet follows the same Three.js curve as its visible connection. A click on the mesh or its projected label freezes the rendered position. Playback applies a step’s effects on arrival. Seeking restores the fixture and replays the exact prefix, including lock ownership, tracked changes, uncommitted SQL writes and committed rows.

| Scenario | Steps | Verified outcome |
| --- | ---: | --- |
| Login and session creation | 16 | Creates a session and its initial refresh-token hash in one commit. |
| Booking acceptance | 37 | Confirms request 501, assigns existing seat 1 to booking 701, locks PKR 250, orders the stops, and persists two notifications before realtime hints. |
| Refresh rotation | 13 | Consumes token 801, updates the session and inserts replacement 802 linked to its predecessor. |
| Offline vector tile | 7 | Validates XYZ, converts Y to TMS, reads local SQLite and returns a gzip-marked vector tile for the synthetic byte prefix. |
| Booking rollback | 32 | An explicitly injected error at the notification save rolls back all prior SQL writes and discards tracked notifications. Seat 1 stays free and the request stays pending. |
| Two riders, one seat | 65 | Transaction A commits. B acquires the released lock and receives HTTP 409 for its stale version. A retry with the fresh version counts zero seats and receives the capacity conflict. Request 502 remains pending. |

The 170 steps include shared portions of the booking flow. BookingService compares RowVersion before GetAvailableSeatsAsync. HumrahWriteCoordinator uses an exclusive transaction-owned application lock with a five-second wait. This example schedules the first commit inside that interval. SQL Server generates booking, stop, notification and refresh-token identities on flush. The inspector displays temporary EF keys until that point. The engine also supports tracked deletions. A focused test exercises the pickup-estimate invalidation pattern separately from the six scenarios.

## Commands and evidence

| Check | Result | Evidence |
| --- | --- | --- |
| `npm test` | PASS | 18 passed, 0 failed, 0 skipped. Includes the five original regression checks and 13 focused checks of packet geometry, source references, time, state, generated keys, lock ordering, rollback and replay. |
| `npm run build` | PASS | Vite 8.3.8 compiled 17 modules. JS 999.11 kB (195.30 kB gzip), CSS 5.73 kB (2.12 kB gzip). Vite reported its 500 kB chunk warning. |
| `npm run test:browser` | PASS | 10 checks passed in headless Edge using the production preview and software WebGL. Desktop 1440 × 900 and mobile viewport 390 × 844. No browser errors or external requests were observed. |
| Live backend, SQL Server and physical phone | NOT RUN | The acceptance target is the local explorer with synthetic fixtures. |

The browser suite sampled the packet’s rendered pixels, clicked the mesh, held the clock while paused, resumed at a different speed and clicked the attached label. It checked the committed rows on both sides of an animated commit, inspected highlighted schema columns, stepped backward, ran the failure outcomes and switched and reset playback. The reload check used a running loopback server with external requests blocked.

[Desktop capture](test-results/desktop.png) · [Mobile capture](test-results/mobile.png)

## Changed files

| Area | Files |
| --- | --- |
| Scene, playback and inspectors | `src/main.js`, `src/style.css`, `src/packet-scene.js`, `src/playback.js`, `src/inspectors.js` |
| Transaction engine and scenarios | `src/transaction.js`, `src/events.js`, `src/scenarios.js`, `src/booking-scenarios.js` |
| Checks | `tests/integrity.test.js`, `tests/execution.test.js`, `tests/browser.cjs` |
| Handoff and generated output | `README.md`, `VERIFICATION.md`, rebuilt `dist/` and refreshed `test-results/desktop.png` and `test-results/mobile.png` |

The historical catalog and earlier project-wide findings are retained below for reference. Full four-person journey coverage and an execution trace for every API remain outside this batch.

<details>
<summary>Previous checkpoint · 28 November 2026</summary>

## Actual project state

Original source, package.json and tests were not found in the project, Git or source checkpoints. Existing compiled build was copied to legacy-dist before a new editable shell was created in the same project. Therefore previous 408/425 graph metrics and historical test passes were not revalidated; the old architecture graph was not ported as verified. The old build still exists for recovery and may contain outdated Flutter content; the current app exposes no Flutter/combined views or frontend catalog nodes.

## Current source-backed coverage

- 267 backend C# files, 324 extracted public/internal/protected method signatures and 133 action entries from the earlier endpoint extraction. These are declarations, not invocation edges; route/DTO/auth attributes need action-by-action revalidation. Regex may miss methods. No full source excerpts or secrets are included.
- 34 application tables, 354 columns, 74 indexes, 19 CHECKs and 65 foreign keys (84 column mappings, 17 composite) from docs/HUMRAH-FINAL-SCHEMA.json, verified Testing metadata snapshot. SSMS sysdiagrams is a separate main support table. A main schema fingerprint mismatch was observed; no live database writes or guard modifications were performed.
- 12 conceptual 3D architecture blocks, with 34 selectable table blocks and highlighted table-level FK links. Per-FK columns, full index definitions, defaults and checks are accessible in the inspector. Source catalog exposes declared classes, selected signatures, paths and imports. It does not yet provide a complete source dependency graph or full execution call edges.
- Four source-informed synthetic scenarios: login/session, booking acceptance, refresh rotation and vector tile request. These are selected summaries with redacted values, not live traces, a complete branch audit or an implementation of the requested continuous four-person journey. The synthetic state engine supports forward/backward/jump/reset; it is not a transactional database emulator and does not model rollback/failure branches.
- Seven mode selectors exist; offline infrastructure, algorithms and concurrency currently contain introductory explanations, not the requested complete 3D workflow/branch visualizations. The remaining 129 action entries are endpoint index entries, not detailed execution scenarios. No claim is made that all 133 actions were audited step-by-step.

## Checks executed

- `npm test`: PASS — 5 tests: 34/354/65 integrity, backend source references, scenario event references/directions, reverse/reset state, booking commit-before-hint ordering.
- `npm run build`: PASS — Vite production build, 945.53 kB JS / 177.66 kB gzip, 2.84 kB CSS. This is a large bundle; code splitting remains outstanding. Earlier test build displayed a >500 kB warning; final output still exceeds that threshold even where Vite omits a repeated warning.
- `npm run test:browser` against local dev and production preview: PASS — Edge/Playwright rendered canvas, searched/selects endpoint and table, inspected data, moved forward/back, used packet, speed and scenario switch, captured desktop/mobile screenshots and reloaded while external requests blocked; zero external requests and page errors. It does not exhaustively test camera orbit, all speed timings, fullscreen, all viewport breakpoints or every scenario.
- Offline distinction: with external requests blocked, reload through an available local Vite server passed; backend/SQL were not contacted. Setting browser-wide offline also blocks the local HTTP server and produced ERR_INTERNET_DISCONNECTED; standalone disk reload without a server is not supported/tested. Loaded page is locally bundled but no service worker is installed.
- Initial preview command `npm run preview` failed because no preview script exists; `npm exec vite -- preview --host 127.0.0.1 --port 4174` succeeded. No npm packages installed.

## Remaining acceptance blockers

- Full source audit of controllers/services/DI/algorithms and actual request-to-response sequences for every action, with evidence-linked branches and errors.
- Complete Hamid/Talal/Tayyab/Ehtisam connected scenario and consistent multi-user state, including rollback, final-seat race, message retries, group, vehicle and recovery branches.
- Offline map preparation and OSRM build command verification, architecture layer/dependency graph, detailed matching/fare/corridor/GPS/navigation algorithms and source excerpt/method inspectors.
- Database visualization: explicit selection highlight of individual participating columns in the scene, plus more complete purpose/service annotations. Current links are grouped visually at table level; mapping is shown in inspector.
- Accurate 3D packet travel along source/destination geometry and paused animation state, complete transaction/rollback state model, branch UI, full keyboard/accessibility/performance review, comprehensive mobile/desktop interaction checks.
- Complete branch- and runtime-grounded Roman Urdu explanations; full offline cold-start/asset audit and exportability from a live local server.
- No physical device or live backend execution was tested. No application code, frontend, database, IIS, commits or pushes were changed.

</details>
