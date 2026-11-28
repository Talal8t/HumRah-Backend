$ErrorActionPreference='Stop'
$Checkpoint=Join-Path 'D:\fyp_Humrah\tests\.local' ('main-upgrade-'+(Get-Date -Format yyyyMMdd-HHmmss))
New-Item -ItemType Directory -Path $Checkpoint -Force|Out-Null
Set-Content 'D:\fyp_Humrah\tests/.local/main-upgrade-current.txt' $Checkpoint
function Read-Sql([string]$Catalog,[string]$Sql){
 $cn=[System.Data.SqlClient.SqlConnection]::new("Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=$Catalog;Integrated Security=True;Connect Timeout=8;Application Name=HumRahUpgradeReview")
 try{$cn.Open();$cmd=$cn.CreateCommand();$cmd.CommandTimeout=30;$cmd.CommandText=$Sql;$t=[Data.DataTable]::new();$r=$cmd.ExecuteReader();$t.Load($r);return ,$t}finally{$cn.Dispose()}
}
$q="SELECT t.name TableName,c.name ColumnName,ty.name SqlType,c.max_length,c.precision,c.scale,c.is_nullable,c.is_identity,c.is_computed,c.column_id,dc.definition DefaultDefinition FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id JOIN sys.types ty ON ty.user_type_id=c.user_type_id LEFT JOIN sys.default_constraints dc ON dc.object_id=c.default_object_id WHERE t.is_ms_shipped=0 ORDER BY t.name,c.column_id"
foreach($catalog in @('fyp_Humrah','fyp_Humrah_Test')){
 $t=Read-Sql $catalog $q;$t|Select-Object * -ExcludeProperty RowError,RowState,Table,ItemArray,HasErrors|ConvertTo-Json -Depth 5|Set-Content (Join-Path $Checkpoint "$catalog-columns.json")
 $idx=Read-Sql $catalog "SELECT t.name TableName,i.name IndexName,i.type,i.is_unique,i.is_primary_key,i.has_filter,i.filter_definition,i.is_disabled,i.is_hypothetical,k.key_ordinal,k.is_included_column,k.is_descending_key,c.name ColumnName FROM sys.tables t JOIN sys.indexes i ON i.object_id=t.object_id JOIN sys.index_columns k ON k.object_id=i.object_id AND k.index_id=i.index_id JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id WHERE t.is_ms_shipped=0 ORDER BY t.name,i.name,k.key_ordinal,k.index_column_id"
 $idx|Select-Object * -ExcludeProperty RowError,RowState,Table,ItemArray,HasErrors|ConvertTo-Json -Depth 5|Set-Content (Join-Path $Checkpoint "$catalog-indexes.json")
 Write-Output "$catalog : $(@($t.TableName|Select-Object -Unique).Count) tables; $($idx.Rows.Count) index-column rows"
}
$writers=Read-Sql master "SELECT s.session_id,s.program_name,s.host_name,DB_NAME(COALESCE(r.database_id,s.database_id)) Catalog,r.status,r.command FROM sys.dm_exec_sessions s LEFT JOIN sys.dm_exec_requests r ON r.session_id=s.session_id WHERE s.is_user_process=1 AND s.session_id<>@@SPID AND (s.database_id=DB_ID('fyp_Humrah') OR r.database_id=DB_ID('fyp_Humrah'))"
$writers|Select-Object session_id,program_name,host_name,Catalog,status,command|ConvertTo-Json|Set-Content (Join-Path $Checkpoint 'main-sessions.json')
$writers|Select-Object session_id,program_name,Catalog,status,command|Format-Table|Out-String|Write-Output
$version=Read-Sql fyp_Humrah "SELECT CAST(SERVERPROPERTY('ProductMajorVersion') AS int) MajorVersion,compatibility_level FROM sys.databases WHERE name=DB_NAME()";$version|Select-Object MajorVersion,compatibility_level|Format-Table|Out-String|Write-Output
Write-Output "Checkpoint: $Checkpoint"
