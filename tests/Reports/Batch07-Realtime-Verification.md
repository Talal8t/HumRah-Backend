# Batch 07 — Real-time communication verification

The same isolated end-to-end runner completed 99 assertions across both batches, with 99 PASS, 0 FAIL and 0 ERROR. The CSV contains exact per-scenario results and SQL assertion flags.

## Verified

- Anonymous and invalid JWT hub negotiation returned 401. Authenticated negotiation succeeded. A built-in .NET WebSocket client exercised the actual SignalR JSON protocol without new package dependencies. Three simultaneous authenticated connections proved RequestSync, private refresh delivery to two devices on one Rider account, no private message hint to an unrelated account within the observation window and sync after reconnect.
- A Driver message generated a persisted Rider message and notification. Both Rider devices received a Messages refresh hint. Source inspection showed notification persistence in the message transaction and real-time hints after commit. This run did not force a rollback.
- Persistent notifications supported authenticated reads, unread count, pagination, acknowledgement without marking read, individual read, read-all and cross-user denial. Live catalog metadata confirmed the filtered unique (UserId, DedupKey) index. The committed schema export supplies its non-null DedupKey predicate.
- Private messaging supported Driver and Rider sends, a 500-character message, conversation and history reads, cursor pagination, stored read receipts, anonymous and unrelated denial, and rejection of empty, blank and oversized messages. Completed history remained readable and new text was rejected.
- The send DTO contains only MessageText. Ambiguous retries have no client-provided idempotency key. This is an existing gap and no schema change was introduced.

## Remaining coverage

Expired JWT, live token expiry, recovery across an API restart, resource-specific events for GPS/request/booking/ETA/navigation, and deliberately rolled-back sends were not run. Timer-driven reminders, delivery retries and failure states, reconnect recovery for persisted notifications, cross-booking chat, cancellation and pre-confirmation chat, and concurrent messaging remain unverified.

Changed only test runners, visual guidance xUnit assertions, and reports. The original database and schema were untouched. The Driver preference seed and booking uniqueness proposals were not applied. No commits or pushes.

[Final scenario CSV](Batch06-07-20261128-032841.csv) · [Batch 06](Batch06-LiveJourney-Verification.md)
