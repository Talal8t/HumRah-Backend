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
IF @Approved <> 1 OR DB_NAME() <> N'fyp_Humrah_Test'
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




