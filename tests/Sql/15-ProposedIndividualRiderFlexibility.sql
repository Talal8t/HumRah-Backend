-- Run only after explicit approval and a verified backup of the isolated catalog.
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Approved bit = 0;
IF LOWER(DB_NAME()) <> N'fyp_humrah_test'
    THROW 51000, 'This proposal only targets the isolated testing catalog.', 1;
IF @Approved <> 1
    THROW 51001, 'Explicit approval required before executing this proposal.', 1;

BEGIN TRANSACTION;
IF OBJECT_ID(N'dbo.RiderTripPlan', N'U') IS NULL
    THROW 51002, 'RiderTripPlan table is missing.', 1;
IF COL_LENGTH(N'dbo.RiderTripPlan', N'RiderLocationFlexibilityMeters') IS NOT NULL
    THROW 51003, 'Column already exists. Verify its exact definition separately.', 1;

ALTER TABLE dbo.RiderTripPlan ADD RiderLocationFlexibilityMeters float(53) NULL;
-- SQL Server constraint ko column add hone ke baad compile karta hai.
EXEC(N'ALTER TABLE dbo.RiderTripPlan WITH CHECK ADD CONSTRAINT CK_RiderTripPlan_FlexibilityNonnegative
    CHECK (RiderLocationFlexibilityMeters IS NULL OR RiderLocationFlexibilityMeters >= 0);');

IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.RiderTripPlan')
      AND name = N'RiderLocationFlexibilityMeters' AND system_type_id = 62
      AND precision = 53 AND is_nullable = 1
)
OR NOT EXISTS (
    SELECT 1 FROM sys.check_constraints
    WHERE parent_object_id = OBJECT_ID(N'dbo.RiderTripPlan')
      AND name = N'CK_RiderTripPlan_FlexibilityNonnegative'
      AND is_disabled = 0 AND is_not_trusted = 0
)
    THROW 51004, 'Rider flexibility schema verification failed.', 1;
COMMIT TRANSACTION;
