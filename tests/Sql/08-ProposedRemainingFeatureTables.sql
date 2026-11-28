-- SUPERSEDED: use independently reviewed A/B/C stages. Retained for audit only.
THROW 50000, 'Superseded combined script. Use split proposals.', 1;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
-- Approved execution only, restricted to the dedicated test catalog.
SET XACT_ABORT ON;
DECLARE @Approved bit = 0;
IF @Approved <> 1 OR DB_NAME() <> N'fyp_Humrah_Test'
    THROW 50000, 'Review and approve this script for the test catalog first.', 1;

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
    CONSTRAINT CK_AuthRefreshToken_Expiry CHECK (ExpiresAt > CreatedAt)
);
CREATE INDEX IX_AuthRefreshToken_Session ON dbo.AuthRefreshToken(SessionId);
CREATE UNIQUE INDEX UX_AuthRefreshToken_Rotation ON dbo.AuthRefreshToken(RotatedFromTokenId)
    WHERE RotatedFromTokenId IS NOT NULL;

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

CREATE TABLE dbo.SavedLocation (
    SavedLocationId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_SavedLocation PRIMARY KEY,
    UserId int NOT NULL CONSTRAINT FK_SavedLocation_User REFERENCES dbo.[User](UserId),
    Label nvarchar(100) NOT NULL,
    Address nvarchar(300) NOT NULL,
    Latitude decimal(9,6) NOT NULL,
    Longitude decimal(9,6) NOT NULL,
    CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_SavedLocation_Created DEFAULT SYSUTCDATETIME(),
    UpdatedAt datetime2(7) NULL,
    CONSTRAINT CK_SavedLocation_Coordinates CHECK (Latitude BETWEEN -90 AND 90 AND Longitude BETWEEN -180 AND 180)
);
CREATE INDEX IX_SavedLocation_User ON dbo.SavedLocation(UserId, SavedLocationId);

CREATE TABLE dbo.SavedRoute (
    SavedRouteId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_SavedRoute PRIMARY KEY,
    UserId int NOT NULL CONSTRAINT FK_SavedRoute_User REFERENCES dbo.[User](UserId),
    RouteName nvarchar(100) NOT NULL,
    Origin nvarchar(200) NOT NULL,
    Destination nvarchar(200) NOT NULL,
    OriginLatitude decimal(9,6) NOT NULL,
    OriginLongitude decimal(9,6) NOT NULL,
    DestinationLatitude decimal(9,6) NOT NULL,
    DestinationLongitude decimal(9,6) NOT NULL,
    StopoversJson nvarchar(max) NOT NULL CONSTRAINT DF_SavedRoute_Stopovers DEFAULT N'[]',
    CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_SavedRoute_Created DEFAULT SYSUTCDATETIME(),
    UpdatedAt datetime2(7) NULL,
    CONSTRAINT CK_SavedRoute_Coordinates CHECK (
        OriginLatitude BETWEEN -90 AND 90 AND DestinationLatitude BETWEEN -90 AND 90 AND
        OriginLongitude BETWEEN -180 AND 180 AND DestinationLongitude BETWEEN -180 AND 180),
    CONSTRAINT CK_SavedRoute_Stopovers CHECK (ISJSON(StopoversJson, ARRAY) = 1 AND DATALENGTH(StopoversJson) <= 16384)
);
CREATE INDEX IX_SavedRoute_User ON dbo.SavedRoute(UserId, SavedRouteId);
COMMIT TRANSACTION;


