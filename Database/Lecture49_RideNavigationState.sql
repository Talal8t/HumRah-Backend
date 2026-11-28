USE [fyp_Humrah];
SET XACT_ABORT ON;

IF OBJECT_ID(N'dbo.RideNavigationState', N'U') IS NULL
BEGIN
    EXEC sys.sp_executesql N'
        CREATE TABLE dbo.RideNavigationState
        (
            RideShareId INT NOT NULL PRIMARY KEY,
            RouteId UNIQUEIDENTIFIER NULL,
            RideVersion BINARY(8) NULL,
            RouteJson NVARCHAR(MAX) NULL,
            Status VARCHAR(32) NOT NULL,
            GeometryProgressMeters FLOAT NOT NULL DEFAULT (0),
            GeometryLengthMeters FLOAT NOT NULL DEFAULT (0),
            DistanceFromRouteMeters FLOAT NULL,
            ConsecutiveOffRoute INT NOT NULL DEFAULT (0),
            LastProcessedCapturedAt DATETIME2(7) NULL,
            LastOnRouteCapturedAt DATETIME2(7) NULL,
            LastOffRouteCapturedAt DATETIME2(7) NULL,
            LastAttemptAt DATETIME2(7) NULL,
            CalculatedAt DATETIME2(7) NULL,
            StateVersion ROWVERSION NOT NULL,
            CONSTRAINT FK_RideNavigationState_RideShare
                FOREIGN KEY (RideShareId)
                REFERENCES dbo.RideShare(RideShareId)
        );';
END;
