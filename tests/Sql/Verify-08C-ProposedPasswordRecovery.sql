-- Read-only verification; unknown isolation results fail closed.
IF DB_NAME() <> N'fyp_Humrah_Test' OR ORIGINAL_LOGIN() <> N'humrah_test_user'
 OR HAS_DBACCESS(N'fyp_Humrah') IS NULL OR HAS_DBACCESS(N'fyp_Humrah') <> 0
 OR IS_SRVROLEMEMBER('sysadmin') IS NULL OR IS_SRVROLEMEMBER('sysadmin') <> 0
 THROW 50000, 'Restricted test isolation not established.', 1;
IF OBJECT_ID(N'dbo.PasswordRecovery',N'U') IS NULL THROW 50001, 'Missing PasswordRecovery table.', 1;
IF OBJECT_ID(N'dbo.PK_PasswordRecovery') IS NULL THROW 50002, 'Missing constraint PK_PasswordRecovery.', 1;
IF OBJECT_ID(N'dbo.UQ_PasswordRecovery_Hash') IS NULL THROW 50002, 'Missing constraint UQ_PasswordRecovery_Hash.', 1;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.PasswordRecovery') AND name=N'UX_PasswordRecovery_ActiveUser' AND is_disabled=0 AND is_hypothetical=0) THROW 50003, 'Missing or disabled index UX_PasswordRecovery_ActiveUser.', 1;
IF EXISTS(SELECT 1 FROM sys.foreign_keys WHERE is_disabled=1 OR is_not_trusted=1) OR EXISTS(SELECT 1 FROM sys.check_constraints WHERE is_disabled=1 OR is_not_trusted=1) THROW 50004, 'Disabled or untrusted database constraint.', 1;
SELECT t.name TableName,c.name ColumnName,TYPE_NAME(c.user_type_id) SqlType,c.max_length,c.precision,c.scale,c.is_nullable,c.is_identity,c.is_computed,dc.definition DefaultDefinition FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id LEFT JOIN sys.default_constraints dc ON dc.object_id=c.default_object_id ORDER BY t.name,c.column_id;
SELECT OBJECT_NAME(parent_object_id) TableName,name,definition FROM sys.check_constraints; SELECT OBJECT_NAME(object_id) TableName,name,is_unique,has_filter,filter_definition FROM sys.indexes WHERE index_id>0;
