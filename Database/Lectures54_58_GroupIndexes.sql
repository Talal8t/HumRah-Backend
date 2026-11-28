USE [fyp_Humrah];
SET XACT_ABORT ON;

-- Read-only preflight: duplicates aur existing FK / CHECK rules dekhna.
SELECT GroupId, UserId, COUNT(*) AS DuplicateCount
FROM dbo.GroupMembers
WHERE GroupId IS NOT NULL AND UserId IS NOT NULL
GROUP BY GroupId, UserId HAVING COUNT(*) > 1;

SELECT GroupId, ReceiverUserId, COUNT(*) AS DuplicateCount
FROM dbo.GroupInvitation
WHERE InvitationStatus = 'Pending' AND GroupId IS NOT NULL
  AND ReceiverUserId IS NOT NULL
GROUP BY GroupId, ReceiverUserId HAVING COUNT(*) > 1;

SELECT GroupRouteId, StopOrder, COUNT(*) AS DuplicateCount
FROM dbo.GroupRouteStop
WHERE GroupRouteId IS NOT NULL AND StopOrder IS NOT NULL
GROUP BY GroupRouteId, StopOrder HAVING COUNT(*) > 1;

SELECT OBJECT_NAME(parent_object_id) AS TableName, name, definition
FROM sys.check_constraints
WHERE OBJECT_NAME(parent_object_id) IN
    ('RideGroup', 'GroupMembers', 'GroupInvitation', 'GroupRoute',
     'GroupRouteStop', 'GroupSchedule', 'RideShare', 'Notification');

SELECT OBJECT_NAME(parent_object_id) AS TableName, name, is_disabled, is_not_trusted
FROM sys.foreign_keys
WHERE OBJECT_NAME(parent_object_id) IN ('GroupSchedule', 'RideShare');

-- Prepared only. Approval aur duplicate review ke baad run karna.
/*
BEGIN TRANSACTION;

IF NOT EXISTS (SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.GroupMembers')
      AND name = N'UX_GroupMembers_Group_User')
    CREATE UNIQUE INDEX UX_GroupMembers_Group_User
    ON dbo.GroupMembers(GroupId, UserId)
    WHERE GroupId IS NOT NULL AND UserId IS NOT NULL;

IF NOT EXISTS (SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.GroupInvitation')
      AND name = N'UX_GroupInvitation_Pending_Group_Receiver')
    CREATE UNIQUE INDEX UX_GroupInvitation_Pending_Group_Receiver
    ON dbo.GroupInvitation(GroupId, ReceiverUserId)
    WHERE InvitationStatus = 'Pending' AND GroupId IS NOT NULL
      AND ReceiverUserId IS NOT NULL;

IF NOT EXISTS (SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.GroupRouteStop')
      AND name = N'UX_GroupRouteStop_Route_Order')
    CREATE UNIQUE INDEX UX_GroupRouteStop_Route_Order
    ON dbo.GroupRouteStop(GroupRouteId, StopOrder)
    WHERE GroupRouteId IS NOT NULL AND StopOrder IS NOT NULL;

COMMIT TRANSACTION;
*/
