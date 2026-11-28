IF DB_NAME() <> N'fyp_Humrah_Test'
    THROW 50000, 'Run this review in the test catalog.', 1;

SELECT t.name AS TableName, c.name AS ColumnName, ty.name AS SqlType, c.max_length, c.is_nullable
FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id
JOIN sys.types ty ON ty.user_type_id=c.user_type_id
WHERE t.name IN ('AuthSession','AuthRefreshToken','PasswordRecovery','SavedLocation','SavedRoute','Vehicle','DriverDocument','RideMessage')
ORDER BY t.name,c.column_id;

SELECT 'SeatNumber' AS BusinessKey, COUNT(*) AS DuplicateGroups FROM (
    SELECT RideShareId,SeatNumber FROM dbo.RideSeat WHERE RideShareId IS NOT NULL AND SeatNumber IS NOT NULL GROUP BY RideShareId,SeatNumber HAVING COUNT(*)>1
) q
UNION ALL SELECT 'BookingRequest',COUNT(*) FROM (
    SELECT RequestId FROM dbo.RideBooking WHERE RequestId IS NOT NULL GROUP BY RequestId HAVING COUNT(*)>1
) q
UNION ALL SELECT 'ActiveRequest',COUNT(*) FROM (
    SELECT RideShareId,RiderUserId FROM dbo.RideRequest WHERE RequestStatus IN ('Pending','Accepted') GROUP BY RideShareId,RiderUserId HAVING COUNT(*)>1
) q
UNION ALL SELECT 'GroupMember',COUNT(*) FROM (
    SELECT GroupId,UserId FROM dbo.GroupMembers WHERE GroupId IS NOT NULL AND UserId IS NOT NULL GROUP BY GroupId,UserId HAVING COUNT(*)>1
) q
UNION ALL SELECT 'PendingInvitation',COUNT(*) FROM (
    SELECT GroupId,ReceiverUserId FROM dbo.GroupInvitation WHERE InvitationStatus='Pending' GROUP BY GroupId,ReceiverUserId HAVING COUNT(*)>1
) q
UNION ALL SELECT 'GroupStopOrder',COUNT(*) FROM (
    SELECT GroupRouteId,StopOrder FROM dbo.GroupRouteStop WHERE GroupRouteId IS NOT NULL AND StopOrder IS NOT NULL GROUP BY GroupRouteId,StopOrder HAVING COUNT(*)>1
) q
UNION ALL SELECT 'PreferenceCode',COUNT(*) FROM (
    SELECT PreferenceCode FROM dbo.Preference WHERE PreferenceCode IS NOT NULL GROUP BY PreferenceCode HAVING COUNT(*)>1
) q
UNION ALL SELECT 'UserPreference',COUNT(*) FROM (
    SELECT UserId,PreferenceId FROM dbo.UserPreference GROUP BY UserId,PreferenceId HAVING COUNT(*)>1
) q
UNION ALL SELECT 'NotificationDedup',COUNT(*) FROM (
    SELECT UserId,DedupKey FROM dbo.Notification WHERE DedupKey IS NOT NULL GROUP BY UserId,DedupKey HAVING COUNT(*)>1
) q;

-- Sirf aggregate report; legacy contact details output nahi karni.
;WITH Contacts AS (
    SELECT UserId, REPLACE(REPLACE(TRIM(PhoneNumber),' ',''),'-','') COLLATE Latin1_General_100_BIN2 AS Phone
    FROM dbo.EmergencyContact WHERE IsActive=1
), Normalized AS (
    SELECT UserId, CASE
        WHEN LEN(Phone)=11 AND LEFT(Phone,2)='03' AND Phone NOT LIKE '%[^0-9]%' THEN '+92'+SUBSTRING(Phone,2,10)
        WHEN LEN(Phone)=13 AND LEFT(Phone,4)='+923' AND SUBSTRING(Phone,2,12) NOT LIKE '%[^0-9]%' THEN Phone
        END AS Canonical
    FROM Contacts
)
SELECT COUNT(*) AS ActiveContacts,COUNT(*)-COUNT(Canonical) AS MalformedActiveContacts,
    (SELECT COUNT(*) FROM (SELECT UserId,Canonical FROM Normalized WHERE Canonical IS NOT NULL GROUP BY UserId,Canonical HAVING COUNT(*)>1) d) AS DuplicateNormalizedGroups
FROM Normalized;

SELECT COUNT(*) AS UsersOverContactLimit FROM (
    SELECT UserId FROM dbo.EmergencyContact WHERE IsActive=1 GROUP BY UserId HAVING COUNT(*)>3
) q;

SELECT p.PreferenceCode,p.ValueType FROM dbo.Preference p
WHERE PreferenceCode IN ('DRIVER_MUSIC_ALLOWED','DRIVER_PETS_ALLOWED');
