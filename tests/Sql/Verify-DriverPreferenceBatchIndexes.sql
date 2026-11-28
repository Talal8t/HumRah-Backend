IF DB_NAME() <> N'fyp_Humrah_Test' THROW 50000,'Wrong catalog.',1;
IF NOT EXISTS(SELECT 1 FROM sys.indexes i
CROSS APPLY (SELECT STRING_AGG(CONVERT(nvarchar(max),c.name),',') WITHIN GROUP(ORDER BY k.key_ordinal) AS KeyList
FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 AND k.is_descending_key=0) keyspec
WHERE i.object_id=OBJECT_ID(N'dbo.RideSeat') AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0
AND i.has_filter=1 AND keyspec.KeyList=N'RideShareId,SeatNumber'
AND LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(i.filter_definition,'[',''),']',''),' ',''),'(',''),')',''))=N'rideshareidisnotnullandseatnumberisnotnull') THROW 50003,'Missing or incorrect unique key UX_RideSeat_Ride_SeatNumber.',1;
IF NOT EXISTS(SELECT 1 FROM sys.indexes i
CROSS APPLY (SELECT STRING_AGG(CONVERT(nvarchar(max),c.name),',') WITHIN GROUP(ORDER BY k.key_ordinal) AS KeyList
FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 AND k.is_descending_key=0) keyspec
WHERE i.object_id=OBJECT_ID(N'dbo.RideBooking') AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0
AND i.has_filter=1 AND keyspec.KeyList=N'RequestId'
AND LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(i.filter_definition,'[',''),']',''),' ',''),'(',''),')',''))=N'requestidisnotnull') THROW 50003,'Missing or incorrect unique key UX_RideBooking_Request.',1;
IF NOT EXISTS(SELECT 1 FROM sys.indexes i
CROSS APPLY (SELECT STRING_AGG(CONVERT(nvarchar(max),c.name),',') WITHIN GROUP(ORDER BY k.key_ordinal) AS KeyList
FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 AND k.is_descending_key=0) keyspec
WHERE i.object_id=OBJECT_ID(N'dbo.RideRequest') AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0
AND i.has_filter=1 AND keyspec.KeyList=N'RideShareId,RiderUserId'
AND LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(i.filter_definition,'[',''),']',''),' ',''),'(',''),')',''))=N'rideshareidisnotnullandrideruseridisnotnullandrequeststatusin''pending'',''accepted''') THROW 50003,'Missing or incorrect unique key UX_RideRequest_Active_Ride_Rider.',1;
IF NOT EXISTS(SELECT 1 FROM sys.indexes i
CROSS APPLY (SELECT STRING_AGG(CONVERT(nvarchar(max),c.name),',') WITHIN GROUP(ORDER BY k.key_ordinal) AS KeyList
FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 AND k.is_descending_key=0) keyspec
WHERE i.object_id=OBJECT_ID(N'dbo.GroupMembers') AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0
AND i.has_filter=1 AND keyspec.KeyList=N'GroupId,UserId'
AND LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(i.filter_definition,'[',''),']',''),' ',''),'(',''),')',''))=N'groupidisnotnullanduseridisnotnull') THROW 50003,'Missing or incorrect unique key UX_GroupMembers_Group_User.',1;
IF NOT EXISTS(SELECT 1 FROM sys.indexes i
CROSS APPLY (SELECT STRING_AGG(CONVERT(nvarchar(max),c.name),',') WITHIN GROUP(ORDER BY k.key_ordinal) AS KeyList
FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 AND k.is_descending_key=0) keyspec
WHERE i.object_id=OBJECT_ID(N'dbo.GroupInvitation') AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0
AND i.has_filter=1 AND keyspec.KeyList=N'GroupId,ReceiverUserId'
AND LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(i.filter_definition,'[',''),']',''),' ',''),'(',''),')',''))=N'groupidisnotnullandreceiveruseridisnotnullandinvitationstatus=''pending''') THROW 50003,'Missing or incorrect unique key UX_GroupInvitation_Pending.',1;
IF NOT EXISTS(SELECT 1 FROM sys.indexes i
CROSS APPLY (SELECT STRING_AGG(CONVERT(nvarchar(max),c.name),',') WITHIN GROUP(ORDER BY k.key_ordinal) AS KeyList
FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 AND k.is_descending_key=0) keyspec
WHERE i.object_id=OBJECT_ID(N'dbo.GroupRouteStop') AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0
AND i.has_filter=1 AND keyspec.KeyList=N'GroupRouteId,StopOrder'
AND LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(i.filter_definition,'[',''),']',''),' ',''),'(',''),')',''))=N'grouprouteidisnotnullandstoporderisnotnull') THROW 50003,'Missing or incorrect unique key UX_GroupRouteStop_Route_Order.',1;
IF NOT EXISTS(SELECT 1 FROM sys.indexes i
CROSS APPLY (SELECT STRING_AGG(CONVERT(nvarchar(max),c.name),',') WITHIN GROUP(ORDER BY k.key_ordinal) AS KeyList
FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 AND k.is_descending_key=0) keyspec
WHERE i.object_id=OBJECT_ID(N'dbo.Preference') AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0
AND i.has_filter=1 AND keyspec.KeyList=N'PreferenceCode'
AND LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(i.filter_definition,'[',''),']',''),' ',''),'(',''),')',''))=N'preferencecodeisnotnull') THROW 50003,'Missing or incorrect unique key UX_Preference_Code.',1;
