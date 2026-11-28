# Flutter backend integration — final API contract

Use the existing shared client and Figma UI. Endpoint inventory: [all compiled routes](HUMRAH-API-ENDPOINTS.md). New DTOs and examples: [completion contract](HUMRAH-COMPLETION.md). Final acceptance status must be checked before release.

Use the backend's reachable LAN host address; 127.0.0.1 on a phone is the phone itself. No USB/ADB setup is required. All local map/vector tiles, routing/geocoding data and SignalR remain on local infrastructure; tile availability depends on the installed MBTiles extent.

Sessions: signup/login returns accessToken, refreshToken, sessionId, sessionExpiresAt. Securely store tokens, single-flight refresh and atomically replace the rotated refresh credential. Reusing a consumed token revokes its device session. 401 requires reauthentication; never log tokens/passwords. Logout revokes current sid; logout-all and password reset/change revoke all owned sessions and abort their active SignalR connections. Recovery codes are shown once and must be stored offline by the user, never silently retained as plaintext in app logs.

Vehicle lists/details return VehicleType, IsActive, DeletedAt, IsVerified and base64 RowVersion. Send current RowVersion for edits, state changes and removed-vehicle re-registration; refresh on 409. Additional registration is allowed while driver verification is false. Car capacity 1–20, motorcycle one passenger. Linked documents use vehicle-specific multipart upload routes; personal CNIC/licence remain independent. Display unassigned legacy records without inventing vehicle links. Never infer eligibility locally: publication still enforces server rules.

Messages require one stable UUID per logical outgoing message. Retain exact UUID/payload across uncertain delivery; reuse it on retry and reconcile returned MessageId. Legacy history may have null ClientMessageId. Show generic UUID conflict separately from transient contention codes.

Shares reuse ShareRide. Create returns integer shareRideId, expiresAt and a relative URL with secret in the fragment. Build the absolute LAN URL with the configured API host, keep secret out of telemetry/referrers and support revoke/list owner routes. Old rider shares remain bound to the exact original booking. Viewer only exposes link-owner own fresh coordinates when consent remains enabled; stale/missing/withdrawn coordinates are hidden, terminal/revoked shares return 410.

SOS persists an alert and participant notifications and returns the caller's own active contacts. It does not dial, send SMS/email or contact emergency services. The UI must state that limitation and provide deliberate contact actions. A lost LAN connection means the server may be unreachable; do not claim delivery without a successful server response.

Respect 400/401/404/409/410/429, loading/empty states and unavailable services. Resource access remains ownership-based regardless of selected CurrentMode. Backend regression evidence is not physical-device/frontend integration proof.
