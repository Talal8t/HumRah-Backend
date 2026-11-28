-- Read-only. Missing permissions or unknown original access fail closed.
IF DB_NAME()<>N'fyp_Humrah_Test' OR ORIGINAL_LOGIN()<>N'humrah_test_user'
 OR HAS_DBACCESS(N'fyp_Humrah') IS NULL OR HAS_DBACCESS(N'fyp_Humrah')<>0
 OR IS_SRVROLEMEMBER('sysadmin') IS NULL OR IS_SRVROLEMEMBER('sysadmin')<>0
 THROW 50000, 'Restricted Testing isolation not established.', 1;
IF NOT EXISTS (SELECT 1 FROM sys.columns c WHERE c.object_id=OBJECT_ID(N'dbo.RideMessage')
 AND c.name=N'ClientMessageId' AND c.system_type_id=36 AND c.user_type_id=36
 AND c.max_length=16 AND c.is_nullable=1 AND c.is_identity=0 AND c.is_computed=0 AND c.default_object_id=0)
 THROW 50001, 'ClientMessageId must be nullable uniqueidentifier without default/identity/computation.', 1;
SELECT c.name,TYPE_NAME(c.system_type_id) SqlType,c.max_length,c.is_nullable,c.default_object_id,c.is_computed,c.is_identity FROM sys.columns c WHERE c.object_id=OBJECT_ID(N'dbo.RideMessage') AND c.name=N'ClientMessageId';
