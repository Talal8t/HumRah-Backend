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
BEGIN TRY
BEGIN TRANSACTION;
IF EXISTS(SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('dbo.Vehicle') AND (name IN('VehicleType','IsActive','DeactivatedAt','DeletedAt','RowVersion') OR system_type_id=189))
 OR COL_LENGTH('dbo.DriverDocument','VehicleId') IS NOT NULL
 THROW 50001,'Partial/existing vehicle schema requires independent verification.',1;
IF NOT EXISTS(SELECT 1 FROM sys.indexes i JOIN sys.index_columns k ON k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0
 JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
 WHERE i.object_id=OBJECT_ID('dbo.Vehicle') AND i.name='UQ_Vehicle_VehicleId_UserId' AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0 AND i.has_filter=0
 GROUP BY i.index_id HAVING COUNT(*)=2 AND SUM(CASE WHEN k.key_ordinal=1 AND c.name='VehicleId' AND k.is_descending_key=0 OR k.key_ordinal=2 AND c.name='UserId' AND k.is_descending_key=0 THEN 1 ELSE 0 END)=2)
 THROW 50001,'Existing exact vehicle owner key required; no redundant key will be added.',1;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.DriverDocument') AND name='UX_DriverDocument_User_Type_Pending') THROW 50001,'Expected old Pending document index missing; review required.',1;
IF EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.DriverDocument') AND name='UX_DriverDocument_User_Type_Pending')
BEGIN
 IF NOT EXISTS(SELECT 1 FROM sys.indexes i JOIN sys.index_columns k ON k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0
 JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
 WHERE i.object_id=OBJECT_ID('dbo.DriverDocument') AND i.name='UX_DriverDocument_User_Type_Pending' AND i.is_unique=1 AND i.type=2 AND i.has_filter=1 AND i.is_disabled=0 AND i.is_hypothetical=0
 AND REPLACE(i.filter_definition,' ','') IN ('([VerificationStatus]=''Pending''AND[UserId]ISNOTNULLAND[DocumentType]ISNOTNULL)','([UserId]ISNOTNULLAND[DocumentType]ISNOTNULLAND[VerificationStatus]=''Pending'')')
 GROUP BY i.index_id HAVING COUNT(*)=2 AND SUM(CASE WHEN k.key_ordinal=1 AND c.name='UserId' AND k.is_descending_key=0 OR k.key_ordinal=2 AND c.name='DocumentType' AND k.is_descending_key=0 THEN 1 ELSE 0 END)=2)
 THROW 50001,'Conflicting old Pending document index; stop for review.',1;

END;
IF EXISTS(SELECT 1 FROM sys.indexes i JOIN sys.index_columns k ON k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0
 JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
 WHERE i.object_id=OBJECT_ID('dbo.DriverDocument') AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0 AND i.name<>'UX_DriverDocument_User_Type_Pending'
 GROUP BY i.index_id HAVING COUNT(*)<=5 AND SUM(CASE WHEN c.name NOT IN('UserId','DocumentType','VerificationStatus','DocumentNumber','ExpiryDate') THEN 1 ELSE 0 END)=0)
 THROW 50001,'Another unique document index could block per-vehicle documents; review required.',1;
IF OBJECT_ID('dbo.FK_DriverDocument_VehicleOwner') IS NOT NULL OR EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.DriverDocument') AND name IN('IX_DriverDocument_VehicleOwner','UX_DriverDocument_Vehicle_Type_Pending'))
 THROW 50001,'Conflicting target document metadata exists.',1;
DECLARE @VehicleRowsBefore bigint=(SELECT COUNT_BIG(*) FROM dbo.Vehicle),@DocumentRowsBefore bigint=(SELECT COUNT_BIG(*) FROM dbo.DriverDocument);
-- Reuses the existing unique VehicleId/UserId principal key. Verify metadata first.
ALTER TABLE dbo.Vehicle ADD
    VehicleType varchar(10) NULL,
    IsActive bit NOT NULL CONSTRAINT DF_Vehicle_IsActive DEFAULT (1),
    DeactivatedAt datetime2(7) NULL,
    DeletedAt datetime2(7) NULL,
    RowVersion rowversion NOT NULL;
EXEC sys.sp_executesql N'ALTER TABLE dbo.Vehicle ADD
    CONSTRAINT CK_Vehicle_Type CHECK (VehicleType IN (''Car'', ''Motorcycle'')),
    CONSTRAINT CK_Vehicle_ActiveDates CHECK ((IsActive = 1 AND DeletedAt IS NULL AND DeactivatedAt IS NULL) OR (IsActive = 0 AND DeactivatedAt IS NOT NULL AND (DeletedAt IS NULL OR DeletedAt >= DeactivatedAt))),
    CONSTRAINT CK_Vehicle_Removal CHECK (DeletedAt IS NULL OR IsActive = 0);

';
ALTER TABLE dbo.DriverDocument ADD VehicleId int NULL;
EXEC sys.sp_executesql N'ALTER TABLE dbo.DriverDocument WITH CHECK ADD
    CONSTRAINT FK_DriverDocument_VehicleOwner FOREIGN KEY (VehicleId, UserId) REFERENCES dbo.Vehicle(VehicleId, UserId),
    CONSTRAINT CK_DriverDocument_VehicleType CHECK (
        VehicleId IS NULL OR (UserId IS NOT NULL AND DocumentType IS NOT NULL AND
            DocumentType IN (''VEHICLE_REGISTRATION'',''VEHICLE_FRONT'',''VEHICLE_REAR'',''VEHICLE_SIDE'')));
CREATE INDEX IX_DriverDocument_VehicleOwner ON dbo.DriverDocument(VehicleId,UserId)
    WHERE VehicleId IS NOT NULL;


-- Existing user/type Pending key must become vehicle-aware, preserving personal/legacy NULL ownership.
DROP INDEX UX_DriverDocument_User_Type_Pending ON dbo.DriverDocument;
IF EXISTS(SELECT 1 FROM dbo.DriverDocument WHERE UserId IS NOT NULL AND DocumentType IS NOT NULL AND VerificationStatus=''Pending'' GROUP BY UserId,DocumentType,VehicleId HAVING COUNT(*)>1)
 THROW 50001,''Duplicate pending document ownership requires review; no cleanup allowed.'',1;
CREATE UNIQUE INDEX UX_DriverDocument_Vehicle_Type_Pending ON dbo.DriverDocument(UserId,DocumentType,VehicleId)
 WHERE UserId IS NOT NULL AND DocumentType IS NOT NULL AND VerificationStatus=''Pending'';
';
GRANT VIEW DEFINITION ON OBJECT::dbo.Vehicle TO humrah_test_user;
GRANT VIEW DEFINITION ON OBJECT::dbo.DriverDocument TO humrah_test_user;
IF @VehicleRowsBefore<>(SELECT COUNT_BIG(*) FROM dbo.Vehicle) OR @DocumentRowsBefore<>(SELECT COUNT_BIG(*) FROM dbo.DriverDocument)
 THROW 50001,'Historical row count changed unexpectedly.',1;
COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;
