-- PROPOSAL ONLY: main database migration. DO NOT EXECUTE without separate explicit approval,
-- verified source/config/private-upload and main backup, final acceptance review and exact main metadata preflight.
-- Each stage remains approval-disabled. Run reviewed stages separately with sqlcmd -b; GO resets variables.
-- No synthetic data, test credentials, user/login provisioning or test-only grants are included.
-- Existing main was inspected READ ONLY: 29 base tables; target has 34 tables.
-- Reverify current baseline, duplicates, constraints and index definitions immediately before any approved execution.

-- Source proposal stage: 08A-ProposedSavedLocationsAndRoutes.sql
IF DB_NAME()<>N'fyp_Humrah' THROW 50000,'Wrong main proposal target.',1;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;
DECLARE @Approved bit = 0;
IF @Approved <> 1 OR DB_NAME() <> N'fyp_Humrah'
    THROW 50000, 'Explicit separate approval for main migration is required.', 1;
BEGIN TRANSACTION;
CREATE TABLE dbo.SavedLocation (
    SavedLocationId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_SavedLocation PRIMARY KEY,
    UserId int NOT NULL CONSTRAINT FK_SavedLocation_User REFERENCES dbo.[User](UserId),
    Label nvarchar(100) NOT NULL,
    Address nvarchar(300) NOT NULL,
    Latitude decimal(9,6) NOT NULL,
    Longitude decimal(9,6) NOT NULL,
    CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_SavedLocation_Created DEFAULT SYSUTCDATETIME(),
    UpdatedAt datetime2(7) NULL,
    CONSTRAINT CK_SavedLocation_Coordinates CHECK (Latitude BETWEEN -90 AND 90 AND Longitude BETWEEN -180 AND 180)
);
CREATE INDEX IX_SavedLocation_User ON dbo.SavedLocation(UserId, SavedLocationId);

CREATE TABLE dbo.SavedRoute (
    SavedRouteId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_SavedRoute PRIMARY KEY,
    UserId int NOT NULL CONSTRAINT FK_SavedRoute_User REFERENCES dbo.[User](UserId),
    RouteName nvarchar(100) NOT NULL,
    Origin nvarchar(200) NOT NULL,
    Destination nvarchar(200) NOT NULL,
    OriginLatitude decimal(9,6) NOT NULL,
    OriginLongitude decimal(9,6) NOT NULL,
    DestinationLatitude decimal(9,6) NOT NULL,
    DestinationLongitude decimal(9,6) NOT NULL,
    StopoversJson nvarchar(max) NOT NULL CONSTRAINT DF_SavedRoute_Stopovers DEFAULT N'[]',
    CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_SavedRoute_Created DEFAULT SYSUTCDATETIME(),
    UpdatedAt datetime2(7) NULL,
    CONSTRAINT CK_SavedRoute_Coordinates CHECK (
        OriginLatitude BETWEEN -90 AND 90 AND DestinationLatitude BETWEEN -90 AND 90 AND
        OriginLongitude BETWEEN -180 AND 180 AND DestinationLongitude BETWEEN -180 AND 180),
    CONSTRAINT CK_SavedRoute_Stopovers CHECK (ISJSON(StopoversJson, ARRAY) = 1 AND DATALENGTH(StopoversJson) <= 16384)
);
CREATE INDEX IX_SavedRoute_User ON dbo.SavedRoute(UserId, SavedRouteId);

COMMIT TRANSACTION;

GO

-- Source proposal stage: 11B-ProposedPreferenceCodeIndex.sql
IF DB_NAME()<>N'fyp_Humrah' THROW 50000,'Wrong main proposal target.',1;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;
DECLARE @Approved bit = 0;
IF @Approved <> 1 OR DB_NAME() <> N'fyp_Humrah'
    THROW 50000, 'Explicit separate approval for main migration is required.', 1;
BEGIN TRANSACTION;
IF EXISTS(SELECT 1 FROM dbo.Preference WHERE PreferenceCode IS NOT NULL GROUP BY PreferenceCode HAVING COUNT(*)>1) THROW 50001,'Duplicate preference codes require review.',1;
IF EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Preference') AND name=N'UX_Preference_Code') AND NOT EXISTS(SELECT 1 FROM sys.indexes i
CROSS APPLY (SELECT STRING_AGG(CONVERT(nvarchar(max),c.name),',') WITHIN GROUP(ORDER BY k.key_ordinal) AS KeyList
FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 AND k.is_descending_key=0) keyspec
WHERE i.object_id=OBJECT_ID(N'dbo.Preference') AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0
AND i.has_filter=1 AND keyspec.KeyList=N'PreferenceCode'
AND LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(i.filter_definition,'[',''),']',''),' ',''),'(',''),')',''))=N'preferencecodeisnotnull') THROW 50002,'Named index metadata conflicts with the approved key.',1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes i
CROSS APPLY (SELECT STRING_AGG(CONVERT(nvarchar(max),c.name),',') WITHIN GROUP(ORDER BY k.key_ordinal) AS KeyList
FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 AND k.is_descending_key=0) keyspec
WHERE i.object_id=OBJECT_ID(N'dbo.Preference') AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0
AND i.has_filter=1 AND keyspec.KeyList=N'PreferenceCode'
AND LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(i.filter_definition,'[',''),']',''),' ',''),'(',''),')',''))=N'preferencecodeisnotnull')
    CREATE UNIQUE INDEX UX_Preference_Code ON dbo.Preference(PreferenceCode)
    WHERE PreferenceCode IS NOT NULL;

COMMIT TRANSACTION;


GO

-- Source proposal stage: 05-ProposedDriverPreferenceSeed.sql
IF DB_NAME()<>N'fyp_Humrah' THROW 50000,'Wrong main proposal target.',1;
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
IF DB_NAME() <> N'fyp_Humrah'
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




GO

-- Source proposal stage: 06-ProposedBookingUniqueness.sql
IF DB_NAME()<>N'fyp_Humrah' THROW 50000,'Wrong main proposal target.',1;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
-- Review first. Dedicated test catalog only. Do not alter the original database.
SET XACT_ABORT ON;
DECLARE @Approved bit = 0;
IF @Approved <> 1 OR DB_NAME() <> N'fyp_Humrah'
    THROW 50000, 'Explicit approval and the isolated test catalog are required.', 1;

BEGIN TRANSACTION;

IF EXISTS (
    SELECT 1 FROM dbo.RideSeat WHERE RideShareId IS NOT NULL AND SeatNumber IS NOT NULL
    GROUP BY RideShareId, SeatNumber HAVING COUNT(*) > 1
) OR EXISTS (
    SELECT 1 FROM dbo.RideBooking WHERE RequestId IS NOT NULL
    GROUP BY RequestId HAVING COUNT(*) > 1
) OR EXISTS (
    SELECT 1 FROM dbo.RideRequest WHERE RideShareId IS NOT NULL AND RiderUserId IS NOT NULL
        AND RequestStatus IN ('Pending', 'Accepted')
    GROUP BY RideShareId, RiderUserId HAVING COUNT(*) > 1
)
    THROW 50001, 'Conflicting rows exist. Review them without automatic cleanup.', 1;

IF EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.RideSeat') AND name=N'UX_RideSeat_Ride_SeatNumber') AND NOT EXISTS(SELECT 1 FROM sys.indexes i
CROSS APPLY (SELECT STRING_AGG(CONVERT(nvarchar(max),c.name),',') WITHIN GROUP(ORDER BY k.key_ordinal) AS KeyList
FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 AND k.is_descending_key=0) keyspec
WHERE i.object_id=OBJECT_ID(N'dbo.RideSeat') AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0
AND i.has_filter=1 AND keyspec.KeyList=N'RideShareId,SeatNumber'
AND LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(i.filter_definition,'[',''),']',''),' ',''),'(',''),')',''))=N'rideshareidisnotnullandseatnumberisnotnull') THROW 50002,'Named index metadata conflicts with the approved key.',1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes i
CROSS APPLY (SELECT STRING_AGG(CONVERT(nvarchar(max),c.name),',') WITHIN GROUP(ORDER BY k.key_ordinal) AS KeyList
FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 AND k.is_descending_key=0) keyspec
WHERE i.object_id=OBJECT_ID(N'dbo.RideSeat') AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0
AND i.has_filter=1 AND keyspec.KeyList=N'RideShareId,SeatNumber'
AND LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(i.filter_definition,'[',''),']',''),' ',''),'(',''),')',''))=N'rideshareidisnotnullandseatnumberisnotnull')
    CREATE UNIQUE INDEX UX_RideSeat_Ride_SeatNumber ON dbo.RideSeat(RideShareId, SeatNumber)
        WHERE RideShareId IS NOT NULL AND SeatNumber IS NOT NULL;
IF EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.RideBooking') AND name=N'UX_RideBooking_Request') AND NOT EXISTS(SELECT 1 FROM sys.indexes i
CROSS APPLY (SELECT STRING_AGG(CONVERT(nvarchar(max),c.name),',') WITHIN GROUP(ORDER BY k.key_ordinal) AS KeyList
FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 AND k.is_descending_key=0) keyspec
WHERE i.object_id=OBJECT_ID(N'dbo.RideBooking') AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0
AND i.has_filter=1 AND keyspec.KeyList=N'RequestId'
AND LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(i.filter_definition,'[',''),']',''),' ',''),'(',''),')',''))=N'requestidisnotnull') THROW 50002,'Named index metadata conflicts with the approved key.',1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes i
CROSS APPLY (SELECT STRING_AGG(CONVERT(nvarchar(max),c.name),',') WITHIN GROUP(ORDER BY k.key_ordinal) AS KeyList
FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 AND k.is_descending_key=0) keyspec
WHERE i.object_id=OBJECT_ID(N'dbo.RideBooking') AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0
AND i.has_filter=1 AND keyspec.KeyList=N'RequestId'
AND LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(i.filter_definition,'[',''),']',''),' ',''),'(',''),')',''))=N'requestidisnotnull')
    CREATE UNIQUE INDEX UX_RideBooking_Request ON dbo.RideBooking(RequestId)
        WHERE RequestId IS NOT NULL;
IF EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.RideRequest') AND name=N'UX_RideRequest_Active_Ride_Rider') AND NOT EXISTS(SELECT 1 FROM sys.indexes i
CROSS APPLY (SELECT STRING_AGG(CONVERT(nvarchar(max),c.name),',') WITHIN GROUP(ORDER BY k.key_ordinal) AS KeyList
FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 AND k.is_descending_key=0) keyspec
WHERE i.object_id=OBJECT_ID(N'dbo.RideRequest') AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0
AND i.has_filter=1 AND keyspec.KeyList=N'RideShareId,RiderUserId'
AND LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(i.filter_definition,'[',''),']',''),' ',''),'(',''),')',''))=N'rideshareidisnotnullandrideruseridisnotnullandrequeststatusin''pending'',''accepted''') THROW 50002,'Named index metadata conflicts with the approved key.',1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes i
CROSS APPLY (SELECT STRING_AGG(CONVERT(nvarchar(max),c.name),',') WITHIN GROUP(ORDER BY k.key_ordinal) AS KeyList
FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 AND k.is_descending_key=0) keyspec
WHERE i.object_id=OBJECT_ID(N'dbo.RideRequest') AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0
AND i.has_filter=1 AND keyspec.KeyList=N'RideShareId,RiderUserId'
AND LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(i.filter_definition,'[',''),']',''),' ',''),'(',''),')',''))=N'rideshareidisnotnullandrideruseridisnotnullandrequeststatusin''pending'',''accepted''')
    CREATE UNIQUE INDEX UX_RideRequest_Active_Ride_Rider ON dbo.RideRequest(RideShareId, RiderUserId)
        WHERE RideShareId IS NOT NULL AND RiderUserId IS NOT NULL AND RequestStatus IN ('Pending', 'Accepted');
COMMIT TRANSACTION;





GO

-- Source proposal stage: 07-ProposedGroupUniqueness.sql
IF DB_NAME()<>N'fyp_Humrah' THROW 50000,'Wrong main proposal target.',1;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
-- Review only. Do not apply without explicit approval.
SET XACT_ABORT ON;
DECLARE @Approved bit = 0;
IF @Approved <> 1 OR DB_NAME() <> N'fyp_Humrah'
    THROW 50000, 'Explicit approval and the isolated test catalog are required.', 1;

BEGIN TRANSACTION;
IF EXISTS (
    SELECT 1 FROM dbo.GroupMembers WHERE GroupId IS NOT NULL AND UserId IS NOT NULL
    GROUP BY GroupId, UserId HAVING COUNT(*) > 1
) OR EXISTS (
    SELECT 1 FROM dbo.GroupInvitation WHERE GroupId IS NOT NULL AND ReceiverUserId IS NOT NULL AND InvitationStatus = 'Pending'
    GROUP BY GroupId, ReceiverUserId HAVING COUNT(*) > 1
) OR EXISTS (
    SELECT 1 FROM dbo.GroupRouteStop WHERE GroupRouteId IS NOT NULL AND StopOrder IS NOT NULL
    GROUP BY GroupRouteId, StopOrder HAVING COUNT(*) > 1
)
    THROW 50001, 'Duplicate group data requires review before creating an index.', 1;

IF EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.GroupMembers') AND name=N'UX_GroupMembers_Group_User') AND NOT EXISTS(SELECT 1 FROM sys.indexes i
CROSS APPLY (SELECT STRING_AGG(CONVERT(nvarchar(max),c.name),',') WITHIN GROUP(ORDER BY k.key_ordinal) AS KeyList
FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 AND k.is_descending_key=0) keyspec
WHERE i.object_id=OBJECT_ID(N'dbo.GroupMembers') AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0
AND i.has_filter=1 AND keyspec.KeyList=N'GroupId,UserId'
AND LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(i.filter_definition,'[',''),']',''),' ',''),'(',''),')',''))=N'groupidisnotnullanduseridisnotnull') THROW 50002,'Named index metadata conflicts with the approved key.',1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes i
CROSS APPLY (SELECT STRING_AGG(CONVERT(nvarchar(max),c.name),',') WITHIN GROUP(ORDER BY k.key_ordinal) AS KeyList
FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 AND k.is_descending_key=0) keyspec
WHERE i.object_id=OBJECT_ID(N'dbo.GroupMembers') AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0
AND i.has_filter=1 AND keyspec.KeyList=N'GroupId,UserId'
AND LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(i.filter_definition,'[',''),']',''),' ',''),'(',''),')',''))=N'groupidisnotnullanduseridisnotnull')
    CREATE UNIQUE INDEX UX_GroupMembers_Group_User ON dbo.GroupMembers(GroupId, UserId)
        WHERE GroupId IS NOT NULL AND UserId IS NOT NULL;
IF EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.GroupInvitation') AND name=N'UX_GroupInvitation_Pending') AND NOT EXISTS(SELECT 1 FROM sys.indexes i
CROSS APPLY (SELECT STRING_AGG(CONVERT(nvarchar(max),c.name),',') WITHIN GROUP(ORDER BY k.key_ordinal) AS KeyList
FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 AND k.is_descending_key=0) keyspec
WHERE i.object_id=OBJECT_ID(N'dbo.GroupInvitation') AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0
AND i.has_filter=1 AND keyspec.KeyList=N'GroupId,ReceiverUserId'
AND LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(i.filter_definition,'[',''),']',''),' ',''),'(',''),')',''))=N'groupidisnotnullandreceiveruseridisnotnullandinvitationstatus=''pending''') THROW 50002,'Named index metadata conflicts with the approved key.',1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes i
CROSS APPLY (SELECT STRING_AGG(CONVERT(nvarchar(max),c.name),',') WITHIN GROUP(ORDER BY k.key_ordinal) AS KeyList
FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 AND k.is_descending_key=0) keyspec
WHERE i.object_id=OBJECT_ID(N'dbo.GroupInvitation') AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0
AND i.has_filter=1 AND keyspec.KeyList=N'GroupId,ReceiverUserId'
AND LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(i.filter_definition,'[',''),']',''),' ',''),'(',''),')',''))=N'groupidisnotnullandreceiveruseridisnotnullandinvitationstatus=''pending''')
    CREATE UNIQUE INDEX UX_GroupInvitation_Pending ON dbo.GroupInvitation(GroupId, ReceiverUserId)
        WHERE GroupId IS NOT NULL AND ReceiverUserId IS NOT NULL AND InvitationStatus = 'Pending';
IF EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.GroupRouteStop') AND name=N'UX_GroupRouteStop_Route_Order') AND NOT EXISTS(SELECT 1 FROM sys.indexes i
CROSS APPLY (SELECT STRING_AGG(CONVERT(nvarchar(max),c.name),',') WITHIN GROUP(ORDER BY k.key_ordinal) AS KeyList
FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 AND k.is_descending_key=0) keyspec
WHERE i.object_id=OBJECT_ID(N'dbo.GroupRouteStop') AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0
AND i.has_filter=1 AND keyspec.KeyList=N'GroupRouteId,StopOrder'
AND LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(i.filter_definition,'[',''),']',''),' ',''),'(',''),')',''))=N'grouprouteidisnotnullandstoporderisnotnull') THROW 50002,'Named index metadata conflicts with the approved key.',1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes i
CROSS APPLY (SELECT STRING_AGG(CONVERT(nvarchar(max),c.name),',') WITHIN GROUP(ORDER BY k.key_ordinal) AS KeyList
FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 AND k.is_descending_key=0) keyspec
WHERE i.object_id=OBJECT_ID(N'dbo.GroupRouteStop') AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0
AND i.has_filter=1 AND keyspec.KeyList=N'GroupRouteId,StopOrder'
AND LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(i.filter_definition,'[',''),']',''),' ',''),'(',''),')',''))=N'grouprouteidisnotnullandstoporderisnotnull')
    CREATE UNIQUE INDEX UX_GroupRouteStop_Route_Order ON dbo.GroupRouteStop(GroupRouteId, StopOrder)
        WHERE GroupRouteId IS NOT NULL AND StopOrder IS NOT NULL;
COMMIT TRANSACTION;





GO

-- Source proposal stage: 09B-ProposedMessageClientId.sql
IF DB_NAME()<>N'fyp_Humrah' THROW 50000,'Wrong main proposal target.',1;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;
-- Preparation only. No legacy backfill and no default UUID generation.
DECLARE @Approved bit = 0;
IF @Approved <> 1 OR DB_NAME() <> N'fyp_Humrah'
    THROW 50000, 'Explicit separate approval for main migration is required.', 1;
BEGIN TRY
 BEGIN TRANSACTION;
 IF OBJECT_ID(N'dbo.RideMessage',N'U') IS NULL THROW 50001, 'RideMessage is missing.', 1;
 IF COL_LENGTH(N'dbo.RideMessage',N'ClientMessageId') IS NULL
  ALTER TABLE dbo.RideMessage ADD ClientMessageId uniqueidentifier NULL;
IF NOT EXISTS (SELECT 1 FROM sys.columns c WHERE c.object_id=OBJECT_ID(N'dbo.RideMessage')
 AND c.name=N'ClientMessageId' AND c.system_type_id=36 AND c.user_type_id=36
 AND c.max_length=16 AND c.is_nullable=1 AND c.is_identity=0 AND c.is_computed=0 AND c.default_object_id=0)
 THROW 50001, 'ClientMessageId must be nullable uniqueidentifier without default/identity/computation.', 1;
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;

GO

-- Source proposal stage: 11A-ProposedMessageIdempotencyIndex.sql
IF DB_NAME()<>N'fyp_Humrah' THROW 50000,'Wrong main proposal target.',1;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;
-- Requires separately approved 09B.
DECLARE @Approved bit = 0;
IF @Approved <> 1 OR DB_NAME() <> N'fyp_Humrah'
    THROW 50000, 'Explicit separate approval for main migration is required.', 1;
BEGIN TRY
 BEGIN TRANSACTION;
 IF OBJECT_ID(N'dbo.RideMessage',N'U') IS NULL THROW 50001, 'RideMessage is missing.', 1;
IF NOT EXISTS (SELECT 1 FROM sys.columns c WHERE c.object_id=OBJECT_ID(N'dbo.RideMessage')
 AND c.name=N'ClientMessageId' AND c.system_type_id=36 AND c.user_type_id=36
 AND c.max_length=16 AND c.is_nullable=1 AND c.is_identity=0 AND c.is_computed=0 AND c.default_object_id=0)
 THROW 50001, 'ClientMessageId must be nullable uniqueidentifier without default/identity/computation.', 1;
DECLARE @oid int=OBJECT_ID(N'dbo.RideMessage');
IF @oid IS NULL THROW 50001, 'RideMessage is missing or not visible.', 1;
-- ALL key columns enter the count; descending or extra keys must not disappear.
IF EXISTS (SELECT 1 FROM sys.indexes i WHERE i.object_id=@oid AND i.name=N'UX_RideMessage_Sender_ClientId')
BEGIN
 IF NOT EXISTS (
  SELECT 1 FROM sys.indexes i
  JOIN sys.index_columns k ON k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0
  JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
  WHERE i.object_id=@oid AND i.name=N'UX_RideMessage_Sender_ClientId'
   AND i.type=2 AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0 AND i.has_filter=1
   AND REPLACE(REPLACE(REPLACE(REPLACE(i.filter_definition,' ',''),CHAR(9),''),CHAR(10),''),CHAR(13),'') COLLATE Latin1_General_100_BIN2
       IN (N'([SenderUserId]ISNOTNULLAND[ClientMessageId]ISNOTNULL)',N'([ClientMessageId]ISNOTNULLAND[SenderUserId]ISNOTNULL)')
  GROUP BY i.index_id
  HAVING COUNT(*)=2 AND SUM(CASE WHEN (k.key_ordinal=1 AND c.name=N'SenderUserId' OR k.key_ordinal=2 AND c.name=N'ClientMessageId') AND k.is_descending_key=0 THEN 1 ELSE 0 END)=2
 ) THROW 50002, 'Named message index has conflicting metadata.', 1;
END;
-- Different names are inspected independently; never hide a bad named index behind a good alias.
IF EXISTS (
 SELECT 1 FROM sys.indexes i
 JOIN sys.index_columns k ON k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0
 JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
 WHERE i.object_id=@oid AND i.name<>N'UX_RideMessage_Sender_ClientId'
 GROUP BY i.index_id
 HAVING COUNT(*)=2 AND SUM(CASE WHEN k.key_ordinal=1 AND c.name=N'SenderUserId' OR k.key_ordinal=2 AND c.name=N'ClientMessageId' THEN 1 ELSE 0 END)=2
) THROW 50003, 'Another same-key message index requires independent review; do not create a redundant index.', 1;
 IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=@oid AND name=N'UX_RideMessage_Sender_ClientId')
 BEGIN
  EXEC(N'IF EXISTS (SELECT 1 FROM dbo.RideMessage WHERE SenderUserId IS NOT NULL AND ClientMessageId IS NOT NULL GROUP BY SenderUserId,ClientMessageId HAVING COUNT(*)>1) THROW 50004, ''Duplicate message identifiers require review.'', 1;');
  EXEC(N'CREATE UNIQUE NONCLUSTERED INDEX UX_RideMessage_Sender_ClientId ON dbo.RideMessage(SenderUserId ASC,ClientMessageId ASC) WHERE SenderUserId IS NOT NULL AND ClientMessageId IS NOT NULL;');
 END;
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;

GO

-- Source proposal stage: Completion/15-Completion-Vehicles.sql
IF DB_NAME()<>N'fyp_Humrah' THROW 50000,'Wrong main proposal target.',1;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;
DECLARE @Approved bit = 0;
IF @Approved <> 1 OR DB_NAME() <> N'fyp_Humrah'
    THROW 50000, 'Explicit separate approval for main migration is required.', 1;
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
IF @VehicleRowsBefore<>(SELECT COUNT_BIG(*) FROM dbo.Vehicle) OR @DocumentRowsBefore<>(SELECT COUNT_BIG(*) FROM dbo.DriverDocument)
 THROW 50001,'Historical row count changed unexpectedly.',1;
COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;

GO

-- Source proposal stage: Completion/16-Completion-Sessions.sql
IF DB_NAME()<>N'fyp_Humrah' THROW 50000,'Wrong main proposal target.',1;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;
DECLARE @Approved bit = 0;
IF @Approved <> 1 OR DB_NAME() <> N'fyp_Humrah'
    THROW 50000, 'Explicit separate approval for main migration is required.', 1;
BEGIN TRY
BEGIN TRANSACTION;
CREATE TABLE dbo.AuthSession (
    SessionId uniqueidentifier NOT NULL CONSTRAINT PK_AuthSession PRIMARY KEY,
    UserId int NOT NULL CONSTRAINT FK_AuthSession_User REFERENCES dbo.[User](UserId),
    CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_AuthSession_Created DEFAULT SYSUTCDATETIME(),
    ExpiresAt datetime2(7) NOT NULL,
    DeviceLabel nvarchar(100) NULL,
    LastUsedAt datetime2(7) NULL,
    RevokedAt datetime2(7) NULL,
    RevocationReason varchar(32) NULL,
    CONSTRAINT CK_AuthSession_Expiry CHECK (ExpiresAt > CreatedAt)
);
CREATE INDEX IX_AuthSession_User ON dbo.AuthSession(UserId, ExpiresAt);

CREATE TABLE dbo.AuthRefreshToken (
    RefreshTokenId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_AuthRefreshToken PRIMARY KEY,
    SessionId uniqueidentifier NOT NULL CONSTRAINT FK_AuthRefreshToken_Session REFERENCES dbo.AuthSession(SessionId),
    TokenHash binary(32) NOT NULL CONSTRAINT UQ_AuthRefreshToken_Hash UNIQUE,
    CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_AuthRefreshToken_Created DEFAULT SYSUTCDATETIME(),
    ExpiresAt datetime2(7) NOT NULL,
    ConsumedAt datetime2(7) NULL,
    RevokedAt datetime2(7) NULL,
    RotatedFromTokenId bigint NULL,
    CONSTRAINT UQ_AuthRefreshToken_Id_Session UNIQUE (RefreshTokenId, SessionId),
    CONSTRAINT FK_AuthRefreshToken_PreviousSameSession FOREIGN KEY (RotatedFromTokenId, SessionId)
        REFERENCES dbo.AuthRefreshToken(RefreshTokenId, SessionId),
    CONSTRAINT CK_AuthRefreshToken_NotSelf CHECK (RotatedFromTokenId IS NULL OR RotatedFromTokenId <> RefreshTokenId),
    CONSTRAINT CK_AuthRefreshToken_Expiry CHECK (ExpiresAt > CreatedAt)
);
CREATE INDEX IX_AuthRefreshToken_Session ON dbo.AuthRefreshToken(SessionId);
CREATE UNIQUE INDEX UX_AuthRefreshToken_Rotation ON dbo.AuthRefreshToken(RotatedFromTokenId)
    WHERE RotatedFromTokenId IS NOT NULL;


COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;

GO

-- Source proposal stage: Completion/17-Completion-Recovery.sql
IF DB_NAME()<>N'fyp_Humrah' THROW 50000,'Wrong main proposal target.',1;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;
DECLARE @Approved bit = 0;
IF @Approved <> 1 OR DB_NAME() <> N'fyp_Humrah'
    THROW 50000, 'Explicit separate approval for main migration is required.', 1;
BEGIN TRY
BEGIN TRANSACTION;
CREATE TABLE dbo.PasswordRecovery (
    RecoveryId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_PasswordRecovery PRIMARY KEY,
    UserId int NOT NULL CONSTRAINT FK_PasswordRecovery_User REFERENCES dbo.[User](UserId),
    CodeHash binary(32) NOT NULL CONSTRAINT UQ_PasswordRecovery_Hash UNIQUE,
    CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_PasswordRecovery_Created DEFAULT SYSUTCDATETIME(),
    ConsumedAt datetime2(7) NULL,
    RevokedAt datetime2(7) NULL
);
CREATE UNIQUE INDEX UX_PasswordRecovery_ActiveUser ON dbo.PasswordRecovery(UserId)
    WHERE ConsumedAt IS NULL AND RevokedAt IS NULL;


COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;

GO

-- Source proposal stage: Completion/18-Completion-JourneyShare.sql
IF DB_NAME()<>N'fyp_Humrah' THROW 50000,'Wrong main proposal target.',1;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;
DECLARE @Approved bit = 0;
IF @Approved <> 1 OR DB_NAME() <> N'fyp_Humrah'
    THROW 50000, 'Explicit separate approval for main migration is required.', 1;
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
IF @RowsBefore<>(SELECT COUNT_BIG(*) FROM dbo.ShareRide) THROW 50001,'Historical share count changed.',1;
COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;

GO

