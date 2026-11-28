# Driver preferences and integrity batch

Work on main with isolated test fixtures. No DDL or seed was executed. The original catalog was untouched.

## Saved-record follow-up

Eleven checks passed: address length 300 retained in SQL, 301 rejected; origin/destination 200 accepted and 201 rejected; trip planning succeeds independently, plan survives saved-record deletion; saved-record operations generate no seats for the account. Publication-without-saved-records is covered by the separate targeted mode/start fixture. A final API-created published ride survived deletion of both saved-record types with HTTP 200 and Scheduled state.

## Reference semantics and actual catalog

The code allowlists DRIVER_MUSIC_ALLOWED and DRIVER_PETS_ALLOWED. Both proposed definitions use Boolean. True is allowed, false is not allowed, absent selection stays nullable/unspecified. Profile preferences do not silently become strict JourneyPreference values. Strict/flexible behavior still depends on explicit per-journey AllowCompromise and smoking/luggage policy. No matching behavior changed.

Live test collation is SQL_Latin1_General_CP1_CI_AS. Only PK_Preference exists on Preference; no equivalent code unique index exists. The three current codes are RIDER_QUIET_RIDE (Boolean), RIDER_MAX_LUGGAGE (Number), JOURNEY_SMOKING_ALLOWED (Boolean), with zero duplicate code groups. Case-insensitive code uniqueness follows the database collation. Existing whitespace/malformed code normalization must be reviewed before inserting imported definitions. No existing code is rewritten.

## Exact proposals for individual approval

All guards default to denied and all mutation targets are fyp_Humrah_Test. Required filtered-index SET options are explicit.

| Script | SHA256 |
| --- | --- |
| 05-ProposedDriverPreferenceSeed.sql | C34119719F72C4E866956A6403501D3638D2EA6B37D9EE3A395A6B6389B4F9FF |
| 06-ProposedBookingUniqueness.sql | EF6053A26978CCF36DDF62EDCCC8201619416C1AA2FFAAF182760832D1991DC8 |
| 07-ProposedGroupUniqueness.sql | 1145048902A511229B5FB4FDEACDDA8AE13E283BA0983ABC466D484C47A408FC |
| 11B-ProposedPreferenceCodeIndex.sql | A7B05C76BBCA738CCA3B063ECA214F265891E88D896B2137FB1C8E3FF1D66439 |

05 now rejects NULL/conflicting names or types and serializes existence checks. 06, 07 and 11B compare equivalent ordered unique filtered key definitions, reuse an equivalent existing key and reject an incompatible named key. Dedicated Verify-DriverPreferenceBatchIndexes.sql asserts the target definitions after future approval. The query normalizes brackets, parentheses and spaces; differently expressed logically equivalent filters require manual review. Existing disabled equivalent keys do not satisfy the check.

Booking cancellation sets accepted request Cancelled, so the Pending/Accepted filter permits resubmission with new historical request IDs. Seat release clears BookingId while retaining ride/seat identity. Repeated acceptance returns the existing booking. Group rejoin reactivates the existing membership row; expired pending invitations become Expired before a new invite. Stops use sequential per-route order. Existing UserPreference composite PK and notification dedup index remain.

SQL Server 17 supports filtered IN literals for Pending/Accepted. Actual CREATE INDEX execution and EF indexed-write tests remain pending approval. No unapproved syntax-validation DDL was run. Duplicate handling in BookingController and GroupsController maps EF unique violations to 409; review raw SQL exception variants if writers change. Test rebooking, expired resubmission, reassigning released seats, member leave/rejoin/removal, expired reinvitation, repeated acceptance and ordered stop writes after DDL. Preserve all historical rows.

## Provider and concurrency

Confirmed actual EF session settings remain ANSI_NULLS/ANSI_PADDING/ANSI_WARNINGS/CONCAT_NULL_YIELDS_NULL/QUOTED_IDENTIFIER ON, ARITHABORT OFF, NUMERIC_ROUNDABORT OFF at compatibility 170. No interceptor or server setting was changed. Prepare EF write/rollback fixtures for the exact new indexes after approval; runtime write support is not established by a read-only probe.

Existing User-before-Ride reads in mode switching and Ride-before-User locks in start remain a possible deadlock. Proposed correction is a transaction-owned participant gate acquired consistently before ride access, group gate first where required, sorted accounts, then ride and booking locks. Discover participants, acquire gates, reread and retry if the set changes. Include vehicle/document operations only after this protocol is validated. Do not reverse a single service or enable RCSI.

A targeted synchronized HTTP stress runner was executed for three trials, then one additional saved-deletion trial. The first three produced 200/204, and the fourth produced 200/409. All persisted mode/ride invariants and subsequent active-participation rejections passed. No deadlock/500 response was observed in these four trials. SQL deadlock graph collection was not available, so absence of an observed failure is not proof of deadlock freedom. The runner is at tests/Api/DriverPreferenceBatch-ModeStress.ps1 with API-created verification fixtures and SQL state assertions. No production locking changes were made. Passing trials cannot prove deadlock freedom.

## Remaining gates

Driver seed and all three index proposals require separate approval. Actual EF indexed writes and post-DDL regression remain BLOCKED until approved. Existing lock correction is a design proposal. Full repeated historical matrices were not run. An initial read-only preference metadata query timed out; its bounded retry succeeded.

