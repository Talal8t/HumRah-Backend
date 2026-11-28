# Authentication sessions and recovery

Status: BLOCKED on approved AuthSession, AuthRefreshToken and PasswordRecovery DDL. No new authentication routes or session-backed JWT claims were enabled. Existing Identity and JWT behavior remains the reference contract. Rotation, replay, recovery, password-change revocation and SignalR revocation tests were not run because their implementation depends on the missing tables.

[Exact proposed tables](../Sql/08-ProposedRemainingFeatureTables.sql) · [API notes](../../docs/HUMRAH-API-CHANGE-LOG.md)
