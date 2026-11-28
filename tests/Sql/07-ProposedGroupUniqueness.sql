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
IF @Approved <> 1 OR DB_NAME() <> N'fyp_Humrah_Test'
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




