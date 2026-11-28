-- SUPERSEDED: use independently reviewed A/B/C stages. Retained for audit only.
THROW 50000, 'Superseded combined script. Use split proposals.', 1;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
-- Dependencies: review 06 and 07 separately. Run only after 09 and duplicate preflight.
SET XACT_ABORT ON;
DECLARE @Approved bit = 0;
IF @Approved <> 1 OR DB_NAME() <> N'fyp_Humrah_Test'
    THROW 50000, 'Review and approve this script for the test catalog first.', 1;
BEGIN TRANSACTION;

IF EXISTS (
    SELECT 1 FROM dbo.RideMessage WHERE SenderUserId IS NOT NULL AND ClientMessageId IS NOT NULL
    GROUP BY SenderUserId, ClientMessageId HAVING COUNT(*) > 1
) OR EXISTS (
    SELECT 1 FROM dbo.Preference WHERE PreferenceCode IS NOT NULL
    GROUP BY PreferenceCode HAVING COUNT(*) > 1
)
    THROW 50001, 'Duplicate data requires a decision before applying indexes.', 1;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.RideMessage') AND name=N'UX_RideMessage_Sender_ClientId')
    CREATE UNIQUE INDEX UX_RideMessage_Sender_ClientId ON dbo.RideMessage(SenderUserId, ClientMessageId)
    WHERE SenderUserId IS NOT NULL AND ClientMessageId IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Preference') AND name=N'UX_Preference_Code')
    CREATE UNIQUE INDEX UX_Preference_Code ON dbo.Preference(PreferenceCode)
    WHERE PreferenceCode IS NOT NULL;
-- UserPreference PK already protects (UserId, PreferenceId).
-- UX_Notification_User_Dedup already protects non-null notification dedup keys.
COMMIT TRANSACTION;


