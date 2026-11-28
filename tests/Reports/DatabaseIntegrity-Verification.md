# Database integrity verification

Read-only preflight completed on fyp_Humrah_Test on main after an initial command timeout. The live catalog lacks the proposed session, refresh, recovery and saved-item tables, vehicle lifecycle columns, DriverDocument.VehicleId and RideMessage.ClientMessageId. The two Driver preference definitions are absent.

All nine current-key checks returned zero duplicate groups: seat numbers, booking requests, active ride requests, memberships, pending invitations, group stop order, preference code, user preferences and notification deduplication. UserPreference already has its composite primary key and Notification already has its filtered unique deduplication key. Booking and group uniqueness proposals remain unapproved. The absent ClientMessageId could not be checked against live data.

| Verification | Result |
| --- | --- |
| Metadata and bounded read-only duplicate preflight | PASS |
| Initial preflight attempt | ERROR, recovered by bounded retry |
| Mutation and post-change verification | BLOCKED pending exact script approval |
| New ClientMessageId duplicates | N/A until the column exists |

No DDL, backfill, reference data insert or restoration was executed. The test catalog only was queried. [Database change review](../../docs/HUMRAH-DATABASE-CHANGE-LOG.md)
