> Update 28 Nov 2026: the subsequently authorized main upgrade is recorded in [HUMRAH-MAIN-UPGRADE-RESULTS.md](HUMRAH-MAIN-UPGRADE-RESULTS.md). Earlier main-not-executed statements below describe the previous checkpoint.

# Main database migration proposal — NOT AUTHORIZED FOR EXECUTION

This is a consolidated migration proposal, not an executable deployment approval. No main database was modified. **Execution is blocked until final all-feature Testing acceptance succeeds, a matching source/private-upload and main-database backup is verified, and explicit main-catalog approval is given.**

Authoritative physical target: [schema-only export](HUMRAH-FINAL-SCHEMA.sql) and [metadata inventory](HUMRAH-FINAL-SCHEMA.json). The export is a clean-schema reference with a disabled Testing guard, not an upgrade script for existing application data.

The main upgrade must be generated against the actual read-only main metadata at the approved deployment checkpoint; do not assume main and Testing already have identical baselines. Apply only missing compatible stages after exact preflight. Current source stage inventory:

1. SavedLocation/SavedRoute (approved 08A source), retaining current records and ownership FKs.
2. Preference definitions and exact preference/booking/group integrity indexes (05/06/07/11B), only after duplicate/conflicting-metadata preflight. Existing canonical reference definitions must be verified, not overwritten.
3. Nullable RideMessage.ClientMessageId and exact filtered sender/UUID index (09B/11A), coordinated client cutover; legacy UUIDs remain NULL.
4. Vehicle lifecycle/document-owner extension (Completion/15), preserving verification/history, NULL legacy types and unassigned documents. Replace only the exact old Pending document index, not unrelated indexes.
5. AuthSession/AuthRefreshToken (Completion/16), PasswordRecovery (17), with hash-only credentials and fresh signing/session cutover.
6. Extend existing ShareRide (Completion/18), preserving ShareRideId and existing hash/expiry fields; no JourneyShare table.

A production upgrade must retain all application records, constraints and identity mappings, exclude every synthetic fixture and private Testing DPAPI/JWT credential, and remove all test-only permission grants (including humrah_test_user VIEW DEFINITION). Do not copy Testing data or login/principals.

The current startup guards deliberately reject completion activation outside Testing. A separately reviewed production release must replace these Testing-only gates with equivalent approved main-catalog schema/ownership checks, use dedicated application credentials and enable flags only after coordinated Flutter support. Do not simply remove validation or turn flags on against an unreviewed schema.

Rollback plan: pre-change verified DB backup plus matching source/configuration/private uploads, maintenance window and approved restore procedure. Preserve post-change backup after successful deployment. Restoration is not to be trialed on the original catalog during acceptance testing.

Final main upgrade SQL is intentionally not enabled or executable while final acceptance is incomplete. No IIS deployment or main migration has been performed.

Generated separately disabled SQL proposal: [HUMRAH-MAIN-UPGRADE-PROPOSED.sql](HUMRAH-MAIN-UPGRADE-PROPOSED.sql). Current Testing acceptance and exact limitations: [Final report](HUMRAH-FINAL-ACCEPTANCE.md). No main execution approval is implied.
