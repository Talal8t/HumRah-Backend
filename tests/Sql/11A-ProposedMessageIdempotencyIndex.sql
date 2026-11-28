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
IF @Approved <> 1 OR DB_NAME() <> N'fyp_Humrah_Test'
    THROW 50000, 'Explicit approval for the isolated test catalog is required.', 1;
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
