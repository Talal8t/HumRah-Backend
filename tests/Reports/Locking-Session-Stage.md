# Locking validation and session migration

The local testing API used the restricted test connection and temporary SavedPlaces settings. The correct fixture requires SavedPlaces:Enabled and limits of two for both collections. The enabled run with default limits produced 37 passes and four limit-case failures. The corrected fixture run passed all 41 cases, including ownership, final-slot contention, database row counts and authentication smoke checks.

AuthSessionService now shares a user lock across session issuance, refresh, revocation, password changes and recovery. Refresh and recovery discover the user outside the transaction, then recheck credential ownership and validity under lock. The filtered provider suite passed 8 of 8, including legacy compatibility, rollback and session regression coverage.

The isolated AUTO_CLOSE test ran 16 nonpooled open-plus-read probes per setting. ON p50 118.71 ms and p95 261.58 ms. OFF p50 14.66 ms and p95 25.94 ms. Both had zero SQL failures. The test setting was restored to ON. This sequential microbenchmark used synthetic SQL reads and does not estimate production API latency or explain 15-second incidents.

The worker issued read-only candidate checks and live claim/delivery-state writes in Testing. Controlled notification retry, ACK and expiry tests remain open. Signup, profile, vehicles, rides, booking, groups, tracking, messaging and safety still depend on the temporary legacy gate. OSRM relocation, controlled HTTP 503, and application transaction timing under load remain pending.
