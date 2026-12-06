# Individual rider endpoint flexibility

## API contract

Authenticated POST /api/rider/trip-plans and PUT /api/rider/trip-plans/{id} accept an optional riderLocationFlexibilityMeters JSON number. The value must be finite and between zero and the configured maximum inclusive. An omitted or null value on create uses the configured default. An omitted or null value on update preserves the current selection. Zero is a deliberate selection. Trip-plan responses expose the saved selection, with null representing the server default. GET /api/routing/limits adds individualRiderFlexibilityEnabled. An explicit in-range choice returns 503 while the feature is disabled. Invalid values return 400. Other DTOs and routes are unchanged.

Example additional trip plan field: { "riderLocationFlexibilityMeters": 0 }

Matching uses the smallest of the selected or default value, the server maximum, and the existing endpoint cap. The default values for these are 500 m, 2000 m, and 1500 m. Both pickup and drop-off must pass independently. A zero limit permits only a negligible numerical projection tolerance of one micrometre. Driver detour rules still apply. Public quote/create/accept paths share the matching implementation. Group matching snapshots recheck mapped trip-plan fields, including the new field when enabled. Existing trip-plan state and request guards retain their protections. No confirmed locations or bookings are rewritten.

## Required isolated schema step

Read-only SQL metadata confirmed dbo.RiderTripPlan exists and RiderLocationFlexibilityMeters is absent in fyp_Humrah_Test. The proposed script adds one nullable float(53) column and a trusted nonnegative CHECK constraint. The upper bound belongs to configurable application policy. No default constraint or data backfill is needed. The disabled feature retains the old SQL mapping. The existing model cache key distinguishes the two models.

After an approved isolated backup and migration, enable Matching__IndividualRiderFlexibilityEnabled=true on the Testing API only, then run IndividualRiderFlexibilityAcceptance.ps1. The guarded HTTP script verifies persisted zero, round-trip read, omission on edit and updates to the maximum when enabled. To deactivate the feature, stop the affected Testing API and clear the flag before considering any rollback of the column. This proposal does not target the main catalog.

## Files

- Models/RiderTripPlan.cs
- DTOs/RiderTripPlan/CreateTripPlanDto.cs and TripPlanResponseDto.cs
- DTOs/Matching/MatchingOptions.cs
- Data/customDbContext.cs and MessageModelCacheKeyFactory.cs
- Services/RideManagement/RiderTripPlan/RiderTripPlanService.cs
- Services/Matching/RouteMatching/RouteMatchingService.cs
- BusinessLogic/Matching/PointToRouteCalculator.cs
- Controllers/RoutingController.cs
- tests/HumRah.Tests/Completion/IndividualRiderFlexibilityTests.cs
- tests/Api/IndividualRiderFlexibilityAcceptance.ps1
- tests/Sql/15-ProposedIndividualRiderFlexibility.sql

The disabled-schema run passed four HTTP checks against the isolated catalog: omitted field, negative value, above maximum, and explicit zero returning 503 until activation. Enabled persistence and end-to-end booking are blocked on DDL approval. No database schema or Flutter change was made.

The final focused xUnit run passed 17/17 covering conditional EF mapping, default and cap behavior, both endpoints, zero, planned stops and delayed route replay. The initial zero failure identified a legacy geometry guard that rejected zero before calculating the projection. The guard was corrected and rerun.
