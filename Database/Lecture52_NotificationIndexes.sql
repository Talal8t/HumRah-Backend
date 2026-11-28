-- Read-only preflight: existing duplicate keys identify karna.
SELECT UserId, DedupKey, COUNT(*) AS DuplicateCount
FROM dbo.Notification
WHERE DedupKey IS NOT NULL
GROUP BY UserId, DedupKey
HAVING COUNT(*) > 1;

-- PREPARE ONLY. Execute after explicit approval and schema review.
-- Unique key duplicate business event insert hone se rokta hai.
CREATE UNIQUE INDEX UX_Notification_User_Dedup
ON dbo.Notification(UserId, DedupKey)
WHERE DedupKey IS NOT NULL;

-- Worker ki due queue query fast karne ke liye index.
CREATE INDEX IX_Notification_DeliveryDue
ON dbo.Notification(DeliveryStatus, NextAttemptAt, NotificationId)
INCLUDE (UserId, AttemptCount, AcknowledgedAt);

-- User inbox paging aur unread count ke liye index.
CREATE INDEX IX_Notification_User_Inbox
ON dbo.Notification(UserId, NotificationId DESC)
INCLUDE (IsRead);
