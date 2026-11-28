# Messaging idempotency

Status: BLOCKED on approval of RideMessage.ClientMessageId and its filtered sender/UUID unique index. Legacy rows remain nullable. Existing private messaging is unchanged. Sequential and simultaneous replay, conflict, rollback and notification-count checks were not run.

[Column proposal](../Sql/09-ProposedRemainingFeatureColumns.sql) · [Index proposal](../Sql/11-ProposedRemainingFeatureIndexes.sql)
