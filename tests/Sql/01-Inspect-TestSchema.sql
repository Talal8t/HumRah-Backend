-- Metadata hi read karna; test catalog ke bahar script foran rokni hai.
IF DB_NAME() <> N'fyp_Humrah_Test'
    THROW 50000, 'Connect to fyp_Humrah_Test before inspecting setup.', 1;

SELECT DB_NAME() AS Catalog,
       IS_SRVROLEMEMBER(N'sysadmin') AS IsSysadmin,
       IS_SRVROLEMEMBER(N'dbcreator') AS CanCreateDatabases,
       IS_MEMBER(N'db_owner') AS IsDatabaseOwner,
       ISNULL(HAS_DBACCESS(N'fyp_Humrah'), 0) AS CanAccessOriginal;

SELECT SCHEMA_NAME(t.schema_id) AS SchemaName, t.name AS TableName,
       c.name AS ColumnName, TYPE_NAME(c.user_type_id) AS TypeName,
       c.max_length, c.precision, c.scale, c.is_nullable, c.is_identity,
       dc.definition AS DefaultDefinition
FROM sys.tables t
JOIN sys.columns c ON c.object_id = t.object_id
LEFT JOIN sys.default_constraints dc ON dc.object_id = c.default_object_id
WHERE t.is_ms_shipped = 0
ORDER BY SchemaName, TableName, c.column_id;

SELECT OBJECT_SCHEMA_NAME(f.parent_object_id) AS SchemaName,
       OBJECT_NAME(f.parent_object_id) AS ChildTable, f.name AS ForeignKey,
       k.constraint_column_id AS ColumnOrder,
       COL_NAME(k.parent_object_id, k.parent_column_id) AS ChildColumn,
       OBJECT_SCHEMA_NAME(f.referenced_object_id) AS ParentSchema,
       OBJECT_NAME(f.referenced_object_id) AS ParentTable,
       COL_NAME(k.referenced_object_id, k.referenced_column_id) AS ParentColumn,
       f.delete_referential_action_desc, f.update_referential_action_desc,
       f.is_disabled, f.is_not_trusted
FROM sys.foreign_keys f
JOIN sys.foreign_key_columns k ON k.constraint_object_id = f.object_id
ORDER BY SchemaName, ChildTable, ForeignKey, ColumnOrder;

SELECT OBJECT_SCHEMA_NAME(c.parent_object_id) AS SchemaName,
       OBJECT_NAME(c.parent_object_id) AS TableName,
       c.name, c.definition, c.is_disabled, c.is_not_trusted
FROM sys.check_constraints c
ORDER BY SchemaName, TableName, c.name;

SELECT SCHEMA_NAME(t.schema_id) AS SchemaName, t.name AS TableName,
       i.name AS IndexName, i.type_desc, i.is_primary_key, i.is_unique,
       i.is_disabled, i.filter_definition, ic.key_ordinal,
       ic.is_descending_key, ic.is_included_column, c.name AS ColumnName
FROM sys.tables t
JOIN sys.indexes i ON i.object_id = t.object_id
JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
WHERE t.is_ms_shipped = 0 AND i.index_id > 0
ORDER BY SchemaName, TableName, IndexName, ic.index_column_id;

SELECT OBJECT_SCHEMA_NAME(t.parent_id) AS ParentSchema,
       OBJECT_NAME(t.parent_id) AS ParentObject,
       t.name, t.is_disabled, OBJECT_DEFINITION(t.object_id) AS Definition
FROM sys.triggers t
WHERE t.is_ms_shipped = 0;
