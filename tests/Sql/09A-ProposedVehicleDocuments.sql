SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;
DECLARE @Approved bit = 0;
IF @Approved <> 1 OR DB_NAME() <> N'fyp_Humrah_Test'
    THROW 50000, 'Explicit approval for the isolated test catalog is required.', 1;
BEGIN TRANSACTION;
-- Reuses the existing unique VehicleId/UserId principal key. Verify metadata first.
ALTER TABLE dbo.Vehicle ADD
    VehicleType varchar(10) NULL,
    IsActive bit NOT NULL CONSTRAINT DF_Vehicle_IsActive DEFAULT (1),
    DeactivatedAt datetime2(7) NULL,
    DeletedAt datetime2(7) NULL,
    RowVersion rowversion NOT NULL;
ALTER TABLE dbo.Vehicle ADD
    CONSTRAINT CK_Vehicle_Type CHECK (VehicleType IN ('Car', 'Motorcycle')),
    CONSTRAINT CK_Vehicle_ActiveDates CHECK ((IsActive = 1 AND DeletedAt IS NULL AND DeactivatedAt IS NULL) OR (IsActive = 0 AND DeactivatedAt IS NOT NULL AND (DeletedAt IS NULL OR DeletedAt >= DeactivatedAt))),
    CONSTRAINT CK_Vehicle_Removal CHECK (DeletedAt IS NULL OR IsActive = 0);

ALTER TABLE dbo.DriverDocument ADD VehicleId int NULL;
ALTER TABLE dbo.DriverDocument WITH CHECK ADD
    CONSTRAINT FK_DriverDocument_VehicleOwner FOREIGN KEY (VehicleId, UserId) REFERENCES dbo.Vehicle(VehicleId, UserId),
    CONSTRAINT CK_DriverDocument_VehicleType CHECK (
        VehicleId IS NULL OR (UserId IS NOT NULL AND DocumentType IS NOT NULL AND
            DocumentType IN ('VEHICLE_REGISTRATION','VEHICLE_FRONT','VEHICLE_REAR','VEHICLE_SIDE')));
CREATE INDEX IX_DriverDocument_VehicleOwner ON dbo.DriverDocument(VehicleId,UserId)
    WHERE VehicleId IS NOT NULL;


COMMIT TRANSACTION;
