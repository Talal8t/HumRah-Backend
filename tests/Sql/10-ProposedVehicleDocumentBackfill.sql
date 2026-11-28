SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
-- Link registration documents only where the number uniquely identifies one owned vehicle.
-- Photos without a durable association remain NULL for manual review.
SET XACT_ABORT ON;
DECLARE @Approved bit = 0;
IF @Approved <> 1 OR DB_NAME() <> N'fyp_Humrah_Test'
    THROW 50000, 'Review and approve this script for the test catalog first.', 1;
BEGIN TRANSACTION;

;WITH Candidates AS (
    SELECT d.DocumentId, MIN(v.VehicleId) AS VehicleId
    FROM dbo.DriverDocument d
    JOIN dbo.Vehicle v ON v.UserId = d.UserId
        AND v.NormalizedRegistrationNumber = UPPER(REPLACE(REPLACE(TRIM(d.DocumentNumber),'-',''),' ',''))
    WHERE d.DocumentType = 'VEHICLE_REGISTRATION' AND d.VehicleId IS NULL
        AND NULLIF(REPLACE(REPLACE(TRIM(d.DocumentNumber),'-',''),' ',''),'') IS NOT NULL
    GROUP BY d.DocumentId
    HAVING COUNT(*) = 1
)
UPDATE d SET VehicleId = c.VehicleId
FROM dbo.DriverDocument d JOIN Candidates c ON c.DocumentId = d.DocumentId
WHERE d.VehicleId IS NULL;
COMMIT TRANSACTION;

