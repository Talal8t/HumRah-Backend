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
IF @Approved <> 1 OR DB_NAME() <> N'fyp_Humrah_Test'
    THROW 50000, 'Explicit approval for the isolated test catalog is required.', 1;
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
