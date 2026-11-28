# HumRah backend implementation status

Reviewed 24 November 2026. The active `main` commit (`ed98e0d`) has seven API controllers. The verified GitHub backup `ai-mixup-code` (`b249d91`) has nineteen. Running the source from `main` exposes the baseline APIs. The core ride workflow is preserved on the backup branch. The currently deployed API was outside this review.

## Available on `main`

| Module | Implemented APIs |
| --- | --- |
| Authentication | Signup and login with JWT authentication |
| Profile | Profile retrieval and updates, email and phone management, password and photo updates, emergency contacts, Rider and Driver preferences |
| Driver verification | Verification submission and status |
| Driver documents and vehicles | Document and vehicle management |
| Activity and ratings | Profile activity and ride ratings |

## Implemented on `ai-mixup-code`

| Module | What the backup contains |
| --- | --- |
| Routing and publishing | OSRM route preview, stopover handling, driver ride publication and owner lookup |
| Rider search | Directional corridor matching, ride discovery and saved Rider routes |
| Requests and bookings | Join requests, Driver inbox, itinerary preview, rejection, withdrawal, acceptance, booking details and pre-departure cancellation |
| Seats | EF Core transaction protects acceptance against concurrent allocation of the last seat. Pending requests leave seats available. Accepted seats are reserved for the whole ride. |
| Fares | Segment-based quote, Rider approval, locked fare and final settlement capped at the accepted quote |
| Lifecycle | Start, pickup arrival, boarding, per-Rider drop-off and Driver completion with audit events |
| Tracking and history | Authenticated HTTP GPS updates, route progress, ETA and Driver/Rider history |

## Missing or awaiting verification

- **Core ride APIs on `main`.** Publishing through completion, tracking and booking history are available on the backup only. A deliberate branch or release decision is needed before deploying those APIs from `main`.
- **Deferred features.** Group management, chat, notifications, SignalR, dedicated safety enhancements and payment processing are outside the implemented core workflow. Fare settlement here is cost calculation, approval and recording.
- **Advanced routing.** Live road-accessibility checks for candidate pickup and drop-off points, near-duplicate corridor detection, internal-loop detection and smart rerouting still need work or verification. Existing itinerary logic checks stop order and detour limits.
- **Two-account release verification.** Confirm the complete flow on the intended API build and Flutter devices. Cover real OSRM responses, GPS/ETA, seat allocation, fare persistence, history, cancellation and recovery after restart. Earlier manual verification was blocked by the test Driver's vehicle eligibility. That condition was not rechecked for this report.
- **AI/ML.** No distinct AI/ML implementation was identified in the reviewed backend. The implemented matching, routing and fare functions use route geometry, a routing provider and business rules.

## Test evidence

- **PASS, historical.** The backup test log records 75 backend tests passing at the fare-settlement milestone, including a two-account ASP.NET TestServer workflow against the dedicated `fyp_Humrah_BookingIntegration` SQL catalog. The tests used synthetic accounts and deterministic routing. Separate SQL coverage verified the last-seat race, rollback, cancellation, lifecycle and tracking.
- **NOT RUN for this report.** Fresh backend tests, live OSRM, deployed API checks and the Flutter walkthrough. The historical 75-test result does not establish the current branch's test count or deployed behavior.

Sources are the controller trees at `main` and `ai-mixup-code`, plus the backup's `docs/04-feature-status-matrix.md`, `docs/testing/FEATURE-TEST-RESULTS.md` and `docs/future/DEFERRED-MODULES.md`.
