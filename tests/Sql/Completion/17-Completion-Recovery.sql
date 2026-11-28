SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;
DECLARE @Approved bit = 0;
IF @Approved <> 1 OR DB_NAME() <> N'fyp_Humrah_Test'
    THROW 50000, 'Explicit approval for the isolated test catalog is required.', 1;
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
