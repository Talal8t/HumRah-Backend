-- 02: Sirf parhnay wali verification; koi data change nahin hota.
SET NOCOUNT ON;
SELECT DB_NAME() AS DatabaseName,COUNT(*) AS TableCount FROM sys.tables WHERE is_ms_shipped=0;
SELECT t.name AS TableName,c.column_id,c.name AS ColumnName,ty.name AS SqlType,c.max_length,c.precision,c.scale,c.is_nullable,c.is_identity,c.is_computed
FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id JOIN sys.types ty ON ty.user_type_id=c.user_type_id WHERE t.is_ms_shipped=0 ORDER BY t.name,c.column_id;
SELECT OBJECT_NAME(parent_object_id) AS TableName,name,type_desc FROM sys.key_constraints ORDER BY TableName,name;
SELECT OBJECT_NAME(parent_object_id) AS TableName,name,is_disabled,is_not_trusted FROM sys.foreign_keys ORDER BY TableName,name;
SELECT OBJECT_NAME(parent_object_id) AS TableName,name,definition,is_disabled,is_not_trusted FROM sys.check_constraints ORDER BY TableName,name;
SELECT OBJECT_NAME(i.object_id) AS TableName,i.name AS IndexName,i.is_unique,i.filter_definition,c.name AS ColumnName,k.key_ordinal,k.is_descending_key,k.is_included_column,i.is_disabled
FROM sys.indexes i JOIN sys.index_columns k ON k.object_id=i.object_id AND k.index_id=i.index_id JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id JOIN sys.tables t ON t.object_id=i.object_id WHERE t.is_ms_shipped=0 ORDER BY TableName,IndexName,k.key_ordinal;
SELECT PreferenceCode,PreferenceName,ValueType FROM dbo.Preference WHERE PreferenceCode IN('DRIVER_MUSIC_ALLOWED','DRIVER_PETS_ALLOWED');
IF EXISTS(SELECT 1 FROM sys.foreign_keys WHERE is_disabled=1 OR is_not_trusted=1) THROW 50000,'Disabled or untrusted foreign key found.',1;
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE is_disabled=1 OR is_not_trusted=1) THROW 50000,'Disabled or untrusted CHECK found.',1;
PRINT 'Verification queries complete; compare detailed metadata with approved target.';
