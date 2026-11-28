-- Read-only verification; unknown isolation results fail closed.
IF DB_NAME() <> N'fyp_Humrah_Test' OR ORIGINAL_LOGIN() <> N'humrah_test_user'
 OR HAS_DBACCESS(N'fyp_Humrah') IS NULL OR HAS_DBACCESS(N'fyp_Humrah') <> 0
 OR IS_SRVROLEMEMBER('sysadmin') IS NULL OR IS_SRVROLEMEMBER('sysadmin') <> 0
 THROW 50000, 'Restricted test isolation not established.', 1;
IF OBJECT_ID(N'dbo.SavedLocation',N'U') IS NULL THROW 50001, 'Missing SavedLocation table.', 1;
IF OBJECT_ID(N'dbo.SavedRoute',N'U') IS NULL THROW 50001, 'Missing SavedRoute table.', 1;
IF OBJECT_ID(N'dbo.PK_SavedLocation') IS NULL THROW 50002, 'Missing constraint PK_SavedLocation.', 1;
IF OBJECT_ID(N'dbo.CK_SavedLocation_Coordinates') IS NULL THROW 50002, 'Missing constraint CK_SavedLocation_Coordinates.', 1;
IF OBJECT_ID(N'dbo.PK_SavedRoute') IS NULL THROW 50002, 'Missing constraint PK_SavedRoute.', 1;
IF OBJECT_ID(N'dbo.CK_SavedRoute_Coordinates') IS NULL THROW 50002, 'Missing constraint CK_SavedRoute_Coordinates.', 1;
IF OBJECT_ID(N'dbo.CK_SavedRoute_Stopovers') IS NULL THROW 50002, 'Missing constraint CK_SavedRoute_Stopovers.', 1;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.SavedLocation') AND name=N'IX_SavedLocation_User' AND is_disabled=0 AND is_hypothetical=0) THROW 50003, 'Missing or disabled index IX_SavedLocation_User.', 1;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.SavedRoute') AND name=N'IX_SavedRoute_User' AND is_disabled=0 AND is_hypothetical=0) THROW 50003, 'Missing or disabled index IX_SavedRoute_User.', 1;
IF EXISTS(SELECT 1 FROM sys.foreign_keys WHERE is_disabled=1 OR is_not_trusted=1) OR EXISTS(SELECT 1 FROM sys.check_constraints WHERE is_disabled=1 OR is_not_trusted=1) THROW 50004, 'Disabled or untrusted database constraint.', 1;
SELECT t.name TableName,c.name ColumnName,TYPE_NAME(c.user_type_id) SqlType,c.max_length,c.precision,c.scale,c.is_nullable,c.is_identity,c.is_computed,dc.definition DefaultDefinition FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id LEFT JOIN sys.default_constraints dc ON dc.object_id=c.default_object_id ORDER BY t.name,c.column_id;
SELECT OBJECT_NAME(parent_object_id) TableName,name,definition FROM sys.check_constraints; SELECT OBJECT_NAME(object_id) TableName,name,is_unique,has_filter,filter_definition FROM sys.indexes WHERE index_id>0;
