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
IF EXISTS(SELECT 1 FROM dbo.Preference WHERE PreferenceCode IS NOT NULL GROUP BY PreferenceCode HAVING COUNT(*)>1) THROW 50001,'Duplicate preference codes require review.',1;
IF EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Preference') AND name=N'UX_Preference_Code') AND NOT EXISTS(SELECT 1 FROM sys.indexes i
CROSS APPLY (SELECT STRING_AGG(CONVERT(nvarchar(max),c.name),',') WITHIN GROUP(ORDER BY k.key_ordinal) AS KeyList
FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 AND k.is_descending_key=0) keyspec
WHERE i.object_id=OBJECT_ID(N'dbo.Preference') AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0
AND i.has_filter=1 AND keyspec.KeyList=N'PreferenceCode'
AND LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(i.filter_definition,'[',''),']',''),' ',''),'(',''),')',''))=N'preferencecodeisnotnull') THROW 50002,'Named index metadata conflicts with the approved key.',1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes i
CROSS APPLY (SELECT STRING_AGG(CONVERT(nvarchar(max),c.name),',') WITHIN GROUP(ORDER BY k.key_ordinal) AS KeyList
FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 AND k.is_descending_key=0) keyspec
WHERE i.object_id=OBJECT_ID(N'dbo.Preference') AND i.is_unique=1 AND i.is_disabled=0 AND i.is_hypothetical=0
AND i.has_filter=1 AND keyspec.KeyList=N'PreferenceCode'
AND LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(i.filter_definition,'[',''),']',''),' ',''),'(',''),')',''))=N'preferencecodeisnotnull')
    CREATE UNIQUE INDEX UX_Preference_Code ON dbo.Preference(PreferenceCode)
    WHERE PreferenceCode IS NOT NULL;

COMMIT TRANSACTION;

