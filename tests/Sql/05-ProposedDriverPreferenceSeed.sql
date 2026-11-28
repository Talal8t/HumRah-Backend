SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
-- Proposed reference-only seed. Confirm labels and Boolean types before enabling.
SET XACT_ABORT ON;
DECLARE @Approved bit = 0;
IF @Approved = 0
    THROW 50000, 'Driver preference seed requires explicit approval.', 1;
IF DB_NAME() <> N'fyp_Humrah_Test'
    THROW 50001, 'Run only in the dedicated Testing database.', 1;

BEGIN TRANSACTION;
IF EXISTS (SELECT 1 FROM dbo.Preference WITH (UPDLOCK,HOLDLOCK)
    WHERE PreferenceCode IN ('DRIVER_MUSIC_ALLOWED','DRIVER_PETS_ALLOWED')
    AND (ValueType IS NULL OR ValueType <> 'Boolean' OR PreferenceName IS NULL OR
        PreferenceName <> CASE PreferenceCode WHEN 'DRIVER_MUSIC_ALLOWED' THEN N'Music allowed' ELSE N'Pets allowed' END))
    THROW 50002, 'Existing driver preference metadata conflicts with reviewed definitions.', 1;
INSERT dbo.Preference (PreferenceCode, PreferenceName, ValueType, CreatedByUserId)
SELECT ref.Code, ref.DisplayName, 'Boolean', NULL
FROM (VALUES
    ('DRIVER_MUSIC_ALLOWED', N'Music allowed'),
    ('DRIVER_PETS_ALLOWED', N'Pets allowed')
) AS ref(Code, DisplayName)
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.Preference WITH (UPDLOCK,HOLDLOCK) WHERE PreferenceCode = ref.Code
);
COMMIT TRANSACTION;



