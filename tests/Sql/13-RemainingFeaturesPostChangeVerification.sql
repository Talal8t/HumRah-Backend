-- Read only. Run after approved changes with the restricted test login.
IF DB_NAME() <> N'fyp_Humrah_Test' OR ISNULL(HAS_DBACCESS(N'fyp_Humrah'),0) <> 0
    THROW 50000, 'Restricted test catalog required.', 1;
IF OBJECT_ID(N'dbo.AuthSession',N'U') IS NULL OR OBJECT_ID(N'dbo.AuthRefreshToken',N'U') IS NULL
    OR OBJECT_ID(N'dbo.PasswordRecovery',N'U') IS NULL OR OBJECT_ID(N'dbo.SavedLocation',N'U') IS NULL
    OR OBJECT_ID(N'dbo.SavedRoute',N'U') IS NULL
    THROW 50001, 'Expected proposed tables are missing.', 1;
IF COL_LENGTH(N'dbo.Vehicle',N'RowVersion') IS NULL OR COL_LENGTH(N'dbo.DriverDocument',N'VehicleId') IS NULL
    OR COL_LENGTH(N'dbo.RideMessage',N'ClientMessageId') IS NULL
    THROW 50002, 'Expected proposed columns are missing.', 1;
SELECT name,is_disabled,is_not_trusted FROM sys.foreign_keys
WHERE name IN ('FK_DriverDocument_VehicleOwner','FK_AuthRefreshToken_PreviousSameSession');
SELECT i.name,i.is_unique,i.has_filter FROM sys.indexes i
WHERE name IN ('UX_RideMessage_Sender_ClientId','UX_Preference_Code','UX_Notification_User_Dedup');
SELECT COUNT(*) AS UnlinkedLegacyVehicleDocuments
FROM dbo.DriverDocument WHERE VehicleId IS NULL AND DocumentType IN
    ('VEHICLE_REGISTRATION','VEHICLE_FRONT','VEHICLE_REAR','VEHICLE_SIDE');
