# Manual routing runbook

1. Start the API using the project's configured development credentials and note its listening URL. Configure Routing__OsrmBaseUrl for a managed provider when available. The built-in demo endpoint is intended for development.
2. Sign in with a test identity and supply the JWT to route-preview.http through an untracked local environment. Run the unauthorized and invalid-coordinate requests.
3. Run the ordered-stop request. Confirm the selected route is the fastest valid returned candidate, leg count matches the ordered stops, and every geometry point uses latitude/longitude fields. One route is a valid success.
4. Repeat with the provider unavailable. Expect 503, or 504 if the request times out. Preview has no SQL persistence.
5. Record live provider and SQL evidence separately. The two-account walkthrough is pending the publish, search, booking and lifecycle milestones.
