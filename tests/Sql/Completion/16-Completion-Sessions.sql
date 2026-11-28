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
CREATE TABLE dbo.AuthSession (
    SessionId uniqueidentifier NOT NULL CONSTRAINT PK_AuthSession PRIMARY KEY,
    UserId int NOT NULL CONSTRAINT FK_AuthSession_User REFERENCES dbo.[User](UserId),
    CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_AuthSession_Created DEFAULT SYSUTCDATETIME(),
    ExpiresAt datetime2(7) NOT NULL,
    DeviceLabel nvarchar(100) NULL,
    LastUsedAt datetime2(7) NULL,
    RevokedAt datetime2(7) NULL,
    RevocationReason varchar(32) NULL,
    CONSTRAINT CK_AuthSession_Expiry CHECK (ExpiresAt > CreatedAt)
);
CREATE INDEX IX_AuthSession_User ON dbo.AuthSession(UserId, ExpiresAt);

CREATE TABLE dbo.AuthRefreshToken (
    RefreshTokenId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_AuthRefreshToken PRIMARY KEY,
    SessionId uniqueidentifier NOT NULL CONSTRAINT FK_AuthRefreshToken_Session REFERENCES dbo.AuthSession(SessionId),
    TokenHash binary(32) NOT NULL CONSTRAINT UQ_AuthRefreshToken_Hash UNIQUE,
    CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_AuthRefreshToken_Created DEFAULT SYSUTCDATETIME(),
    ExpiresAt datetime2(7) NOT NULL,
    ConsumedAt datetime2(7) NULL,
    RevokedAt datetime2(7) NULL,
    RotatedFromTokenId bigint NULL,
    CONSTRAINT UQ_AuthRefreshToken_Id_Session UNIQUE (RefreshTokenId, SessionId),
    CONSTRAINT FK_AuthRefreshToken_PreviousSameSession FOREIGN KEY (RotatedFromTokenId, SessionId)
        REFERENCES dbo.AuthRefreshToken(RefreshTokenId, SessionId),
    CONSTRAINT CK_AuthRefreshToken_NotSelf CHECK (RotatedFromTokenId IS NULL OR RotatedFromTokenId <> RefreshTokenId),
    CONSTRAINT CK_AuthRefreshToken_Expiry CHECK (ExpiresAt > CreatedAt)
);
CREATE INDEX IX_AuthRefreshToken_Session ON dbo.AuthRefreshToken(SessionId);
CREATE UNIQUE INDEX UX_AuthRefreshToken_Rotation ON dbo.AuthRefreshToken(RotatedFromTokenId)
    WHERE RotatedFromTokenId IS NOT NULL;


COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;
