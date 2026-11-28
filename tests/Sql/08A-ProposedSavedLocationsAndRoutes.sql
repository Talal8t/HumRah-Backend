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
BEGIN TRANSACTION;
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
