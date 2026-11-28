# Batch 08 — Advanced communication regression

The group runs verified concurrent private Driver/Rider sends. SQL showed both message rows and both NewMessage notifications. An unrelated account and a rider on another booking were denied access to the conversation. The same text sent concurrently was treated as separate messages, consistent with the existing API. Concurrent sends and cross-booking access passed within the shared group runs. The message DTO has no idempotency key for ambiguous retries.

The first targeted delivery run proved persistence for a disconnected invitation recipient, progression to a second delivery attempt and a persisted acknowledgement. A test-harness path resolution error interrupted the planned Testing API restart after these three PASS rows. The launcher path was corrected for the independent rerun. No production notification timing or application code changed.

Timer-driven scheduled reminder deduplication, final retry exhaustion, a forced message/notification rollback and per-resource GPS/booking/lifecycle/ETA/navigation hints require separate coverage. Previous Batch 07 real socket evidence covered private message hints and reconnect sync. No original catalog or schema writes were performed.

[Initial retry and ACK evidence](Batch08-Communication-20261128-041716.csv) · [Concurrent sends](Batch08-Groups-20261128-041244.csv) · [Cross-booking access](Batch08-Groups-20261128-041518.csv)

## Final targeted restart and expiry run

**7 PASS, 0 FAIL, 0 ERROR, 0 BLOCKED, 0 N/A.** A disconnected recipient reached the second delivery attempt and acknowledgement persisted. A verified Testing-only restart rotated the test signing key. The old JWT returned 401, a fresh login retrieved the same persisted notification with its acknowledgement, expired JWT negotiation returned 401, and a connected socket closed at authentication expiry. The opt-in SkipBuild flag avoided an unnecessary build or restore. [Final communication CSV](Batch08-Communication-20261128-042117.csv).
