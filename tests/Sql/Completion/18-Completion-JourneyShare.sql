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
-- Extend the existing ERD ShareRide table. Never create a duplicate JourneyShare table.
BEGIN TRY
BEGIN TRANSACTION;
IF OBJECT_ID('dbo.ShareRide','U') IS NULL THROW 50001,'Existing ShareRide table required.',1;
IF COL_LENGTH('dbo.ShareRide','BookingId') IS NOT NULL OR COL_LENGTH('dbo.ShareRide','IncludeOwnLocation') IS NOT NULL
 THROW 50001,'Partial/existing share extension requires independent verification.',1;
IF NOT EXISTS(SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('dbo.ShareRide') AND name='ShareRideId' AND system_type_id=56 AND is_identity=1 AND is_nullable=0)
 OR NOT EXISTS(SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('dbo.ShareRide') AND name='ShareTokenHash' AND system_type_id=173 AND max_length=32)
 THROW 50001,'ShareRide identity/hash storage differs from reviewed metadata.',1;
IF NOT EXISTS(SELECT 1 FROM sys.indexes i JOIN sys.index_columns k ON k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0
 JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
 WHERE i.object_id=OBJECT_ID('dbo.RideBooking') AND i.name='UQ_RideBooking_BookingId_RideShareId' AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0 AND i.has_filter=0
 GROUP BY i.index_id HAVING COUNT(*)=2 AND SUM(CASE WHEN k.key_ordinal=1 AND c.name='BookingId' AND k.is_descending_key=0 OR k.key_ordinal=2 AND c.name='RideShareId' AND k.is_descending_key=0 THEN 1 ELSE 0 END)=2)
 THROW 50001,'Exact existing booking/ride key required.',1;
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys f JOIN sys.foreign_key_columns k ON k.constraint_object_id=f.object_id
 JOIN sys.columns c ON c.object_id=k.parent_object_id AND c.column_id=k.parent_column_id JOIN sys.columns r ON r.object_id=k.referenced_object_id AND r.column_id=k.referenced_column_id
 WHERE f.parent_object_id=OBJECT_ID('dbo.ShareRide') AND f.referenced_object_id=OBJECT_ID('dbo.User') AND f.name='FK_ShareRide_SharedByUserId_User' AND f.is_disabled=0 AND f.is_not_trusted=0
 GROUP BY f.object_id HAVING COUNT(*)=1 AND SUM(CASE WHEN c.name='SharedByUserId' AND r.name='UserId' AND k.constraint_column_id=1 THEN 1 ELSE 0 END)=1)
 OR NOT EXISTS(SELECT 1 FROM sys.foreign_keys f JOIN sys.foreign_key_columns k ON k.constraint_object_id=f.object_id
 JOIN sys.columns c ON c.object_id=k.parent_object_id AND c.column_id=k.parent_column_id JOIN sys.columns r ON r.object_id=k.referenced_object_id AND r.column_id=k.referenced_column_id
 WHERE f.parent_object_id=OBJECT_ID('dbo.ShareRide') AND f.referenced_object_id=OBJECT_ID('dbo.RideShare') AND f.name='FK_ShareRide_RideShareId_RideShare' AND f.is_disabled=0 AND f.is_not_trusted=0
 GROUP BY f.object_id HAVING COUNT(*)=1 AND SUM(CASE WHEN c.name='RideShareId' AND r.name='RideShareId' AND k.constraint_column_id=1 THEN 1 ELSE 0 END)=1)
 THROW 50001,'Exact existing ShareRide ownership FKs required.',1;
IF EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID('dbo.ShareRide') AND (is_disabled=1 OR is_not_trusted=1))
 THROW 50001,'ShareRide has disabled/untrusted ownership FK.',1;
IF EXISTS(SELECT ShareTokenHash FROM dbo.ShareRide WHERE ShareTokenHash IS NOT NULL GROUP BY ShareTokenHash HAVING COUNT(*)>1)
 THROW 50001,'Duplicate historical token hashes require review; no cleanup/backfill allowed.',1;
DECLARE @RowsBefore bigint=(SELECT COUNT_BIG(*) FROM dbo.ShareRide);
-- Legacy identities/hash/expiry values are untouched. No booking association is inferred.
ALTER TABLE dbo.ShareRide ADD BookingId int NULL,IncludeOwnLocation bit NOT NULL CONSTRAINT DF_ShareRide_OwnLocation DEFAULT(0);
EXEC sys.sp_executesql N'
ALTER TABLE dbo.ShareRide WITH CHECK ADD CONSTRAINT FK_ShareRide_BookingRide FOREIGN KEY(BookingId,RideShareId) REFERENCES dbo.RideBooking(BookingId,RideShareId);
ALTER TABLE dbo.ShareRide WITH CHECK ADD CONSTRAINT CK_ShareRide_BoundBooking CHECK(BookingId IS NULL OR (RideShareId IS NOT NULL AND SharedByUserId IS NOT NULL AND ShareTokenHash IS NOT NULL AND CreatedAt IS NOT NULL AND ExpiresAt IS NOT NULL AND ExpiresAt>CreatedAt));
';
-- Verify named protection independently; compatible existing aliases are reused rather than duplicated.
IF EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.ShareRide') AND name='UX_ShareRide_TokenHash')
 AND NOT EXISTS(SELECT 1 FROM sys.indexes i JOIN sys.index_columns k ON k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
 WHERE i.object_id=OBJECT_ID('dbo.ShareRide') AND i.name='UX_ShareRide_TokenHash' AND i.type=2 AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0
 AND (i.has_filter=0 OR REPLACE(i.filter_definition,' ','')='([ShareTokenHash]ISNOTNULL)')
 GROUP BY i.index_id HAVING COUNT(*)=1 AND SUM(CASE WHEN k.key_ordinal=1 AND c.name='ShareTokenHash' AND k.is_descending_key=0 THEN 1 ELSE 0 END)=1)
 THROW 50001,'Named share hash index conflicts with reviewed protection.',1;
IF NOT EXISTS(SELECT 1 FROM sys.indexes i JOIN sys.index_columns k ON k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
 WHERE i.object_id=OBJECT_ID('dbo.ShareRide') AND i.type=2 AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0
 AND (i.has_filter=0 OR REPLACE(i.filter_definition,' ','')='([ShareTokenHash]ISNOTNULL)')
 GROUP BY i.index_id HAVING COUNT(*)=1 AND SUM(CASE WHEN k.key_ordinal=1 AND c.name='ShareTokenHash' AND k.is_descending_key=0 THEN 1 ELSE 0 END)=1)
 CREATE UNIQUE NONCLUSTERED INDEX UX_ShareRide_TokenHash ON dbo.ShareRide(ShareTokenHash ASC) WHERE ShareTokenHash IS NOT NULL;
IF EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.ShareRide') AND name='IX_ShareRide_Owner') THROW 50001,'Conflicting owner index requires review.',1;
CREATE INDEX IX_ShareRide_Owner ON dbo.ShareRide(SharedByUserId,RideShareId,ExpiresAt);
GRANT VIEW DEFINITION ON OBJECT::dbo.ShareRide TO humrah_test_user;
IF @RowsBefore<>(SELECT COUNT_BIG(*) FROM dbo.ShareRide) THROW 50001,'Historical share count changed.',1;
COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;
