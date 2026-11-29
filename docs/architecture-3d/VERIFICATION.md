# HumRah 3D Explorer verification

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
