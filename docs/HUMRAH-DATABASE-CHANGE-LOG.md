# HumRah database change review

No DDL or reference data was applied. Each proposed write script defaults to denied and targets only fyp_Humrah_Test.

| Review artifact | Impact |
| --- | --- |
| [12 — Preflight](../tests/Sql/12-RemainingFeaturesReadOnlyPreflight.sql) | Metadata, duplicates and aggregate legacy contacts |
| [08 — New tables](../tests/Sql/08-ProposedRemainingFeatureTables.sql) | AuthSession, AuthRefreshToken, PasswordRecovery, SavedLocation, SavedRoute |
| [09 — Columns](../tests/Sql/09-ProposedRemainingFeatureColumns.sql) | Vehicle availability/type and rowversion, owner-safe DriverDocument association, RideMessage client UUID |
| [10 — Legacy backfill](../tests/Sql/10-ProposedVehicleDocumentBackfill.sql) | Link only unambiguous owned registration documents |
| [05 — Driver preference seed](../tests/Sql/05-ProposedDriverPreferenceSeed.sql) | Existing allowlisted music and pets codes, proposed Boolean definitions |
| [06 — Booking](../tests/Sql/06-ProposedBookingUniqueness.sql), [07 — Groups](../tests/Sql/07-ProposedGroupUniqueness.sql), [11 — Messages and preferences](../tests/Sql/11-ProposedRemainingFeatureIndexes.sql) | Business uniqueness keys |
| [13 — Post-change verification](../tests/Sql/13-RemainingFeaturesPostChangeVerification.sql) | Verify approved artifacts under restricted principal |
| [14 — Restoration](../tests/Sql/14-RemainingFeaturesRestoration.md) | Backup and restore boundaries |

The live test catalog lacks the five tables and proposed columns. Legacy vehicle type is nullable. Photos without durable proof remain unlinked. The composite foreign key verifies the owner for linked documents. The app must require VehicleId on new vehicle-document writes. Existing vehicle history and verification are retained. The existing UserPreference primary key is composite and notification deduplication already has a filtered unique index. SHA-256-sized storage is proposed for high-entropy token and recovery-code hashes. No raw credential fields exist in the design.

Review and approve exact scripts before using an authorized test provisioning account. Changes to the original database require separate approval.
