# Stage 1 locking regression investigation

Both runs used the same encrypted test connection. Before executing tests the runner verified the isolated catalog, the restricted humrah_test_user login and HAS_DBACCESS against the main catalog equal to zero. The baseline is a source copy with only the three Stage 1 files replaced by their HEAD versions. Runs were sequential against existing isolated fixtures. API or fixture prerequisites were not changed between runs.

| Run | Passed | Failed |
| --- | ---: | ---: |
| Pre-change | 102 | 7 |
| Stage 1, including two new SQL tests | 104 | 7 |

The failed test identities match. Zero test failures were unique to Stage 1 in this comparison. Zero runner timeouts were recorded. This is not a complete HTTP or business-workflow verification.

## Classification of the original 21 failures

| Original test or test cases | Count | Classification |
| --- | ---: | --- |
| SavedPlaceProviderTests.ActualEfProviderReportsRequiredSessionSettings and WriteCoordinationProviderTests.SecondConnectionWaitsUntilTheFirstTransactionEnds | 2 | Test configuration. The earlier integrated connection supplied different catalog casing and the wrong principal. Exact-case and restricted-user assertions pass with the repository fixture. |
| ApprovedIndexTests.DuplicateWritesFailAndRollBack for Preference, GroupRouteStop, RideSeat and GroupMembers | 4 | Test configuration. All passed under the guarded runner on both versions. |
| SignupRollbackTests.ContactSaveFailure_RollsBackAlreadyInsertedUser | 1 | Test configuration. Passed on both guarded runs. |
| AuthAcceptanceProviderTests.FailedRecoverySaveRollsBackPasswordCodeAndSessionRevocation, LoginPasswordChangeRaceCannotLeaveAnObsoleteCredentialSessionUsable, ExpiredSessionAndRefreshAreRejectedWithoutSqlStatusOverrides, SignupSessionFailureIsExplicitAndAccountCanRecoverByLogin, FailedRefreshSaveRollsBackConsumptionAndAllowsRetry | 5 | Test configuration. All passed on both guarded runs. |
| FinalExpiryTests.InvitationExpiryAllowsReinvitationWithoutDeletingHistory and ExpiredShareRejectedUsingClockWithoutChangingPersistedExpiry | 2 | Test configuration. Both passed on both guarded runs. |
| MessageProviderPreparationTests.ActualProviderRejectsDuplicateApprovedIdentifierKey, ConcurrentIdenticalServiceRetriesPersistOneMessageAndNotification and NotificationFailureRollsBackMessageAndSendsNoHint | 3 | Test configuration, reproduced on the baseline. Explicit approved-run environment prerequisite missing. |
| SignupPasswordHashTests.StoredHash_VerifiesOnlyFixturePassword | 1 | Test configuration, reproduced on the baseline. Isolated registration hash fixture required. |
| FinalLuggageTests.LuggageBoundaryUsesRealCatalogAndPersistedRouteFixturesWithoutDatabaseOverrides | 1 | Test configuration, reproduced on the baseline. Eligible persisted route fixture required. |
| FinalVehicleConstraintTests.PendingDocumentsAreIndependentPerVehicleAndOwnerSafe | 1 | Test configuration, reproduced on the baseline. Fixture identifier arguments missing. |
| AuthCoordinatorHttpTests.BoundedWaitReturns409AndRollbackAllowsTheNextLogin | 1 | Test configuration, reproduced on the baseline. Dedicated authentication fixture and API run were not supplied. |

No incorrect assertion or confirmed new implementation regression was identified. The existing assertions were preserved.

## New tests and remaining gates

The EF provider tests passed against two restricted test sessions. They cover disjoint user keys, same-key waiting, release after rollback, migrated-to-legacy exclusion, the bounded legacy contention response, and release after an exception disposes its transaction. Earlier raw SQL measurements were 1,014 ms for legacy contention and 1,001 ms for same-key contention with a one-second test budget. Disjoint resource and rollback reacquisition rounded to 0 ms. These are primitive-level measurements.

Saved-place provider settings passed. Saved-place limit and ownership HTTP races and notification claim, delivery, ACK, expiry and retry still require a guarded API run with dedicated fixtures. Application p95, lock-hold duration, SQL timeout frequency and deadlock deltas are unmeasured. The next migration stage remains gated on those checks.

A fresh read-only main LocalDB snapshot found no active blocker, READ_COMMITTED_SNAPSHOT OFF and AUTO_CLOSE ON. AUTO_CLOSE is a candidate for connection reopen overhead. The snapshot alone cannot tie it to a timeout. No main catalog writes or configuration changes were made.
