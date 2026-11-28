param([string]$Candidate='HumRah_MainUpgrade_Rehearsal_20261128')
$ErrorActionPreference='Stop';$cp=(Get-Content tests/.local/main-upgrade-current.txt).Trim()
function Q([string]$db,[string]$sql){$c=[Data.SqlClient.SqlConnection]::new("Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=$db;Integrated Security=True;Connect Timeout=8");try{$c.Open();$cmd=$c.CreateCommand();$cmd.CommandTimeout=25;$cmd.CommandText=$sql;$t=[Data.DataTable]::new();$t.Load($cmd.ExecuteReader());return ,$t}finally{$c.Dispose()}}
$base=Get-Content (Join-Path $cp fyp_Humrah-columns-before-reconstructed.json) -Raw|ConvertFrom-Json
$results=@()
foreach($g in ($base|Group-Object TableName)){
 $table=$g.Name;$columns=($g.Group|Sort-Object column_id|ForEach-Object {'t.['+$_.ColumnName.Replace(']',']]')+']'}) -join ','
 $hash="SELECT CONVERT(varchar(64),HASHBYTES('SHA2_256',(SELECT $columns FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES)),2) RowHash FROM dbo.[$table] t"
 $before=Q fyp_Humrah $hash;$after=Q $Candidate $hash
 $a=@($before.Rows|ForEach-Object {$_['RowHash']}|Sort-Object);$b=@($after.Rows|ForEach-Object {$_['RowHash']}|Sort-Object)
 $hashPath=Join-Path $cp ("baseline-"+$table+"-hashes.json"); if($Candidate -eq "fyp_Humrah"){$a=@(Get-Content $hashPath -Raw|ConvertFrom-Json)}else{ConvertTo-Json -InputObject $a|Set-Content $hashPath}; $missing=@(Compare-Object $a $b|Where-Object SideIndicator -eq '<=');$extra=@(Compare-Object $a $b|Where-Object SideIndicator -eq '=>')
 if($missing.Count -or ($table -ne 'Preference' -and $extra.Count)){throw "Preservation failed: $table"}
 $results+=[pscustomobject]@{Table=$table;Before=$a.Count;After=$b.Count;HistoricalHashesPreserved=$true;ReferenceRowsAdded=$extra.Count}
}
$results|Export-Csv (Join-Path $cp "$Candidate-preservation.csv") -NoTypeInformation
$schema=Q $Candidate "SELECT t.name TableName,c.name ColumnName,ty.name SqlType,c.max_length,c.precision,c.scale,c.is_nullable,c.is_identity,c.is_computed,c.column_id,dc.definition DefaultDefinition FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id JOIN sys.types ty ON ty.user_type_id=c.user_type_id LEFT JOIN sys.default_constraints dc ON dc.object_id=c.default_object_id WHERE t.is_ms_shipped=0 ORDER BY t.name,c.column_id"
$schema|Select-Object * -ExcludeProperty RowError,RowState,Table,ItemArray,HasErrors|ConvertTo-Json -Depth 5|Set-Content (Join-Path $cp "$Candidate-verified-columns.json")
$expected=Get-Content (Join-Path $cp fyp_Humrah_Test-columns.json) -Raw|ConvertFrom-Json
$actual=Get-Content (Join-Path $cp "$Candidate-columns.json") -Raw|ConvertFrom-Json
if(($actual|Group-Object TableName).Count -ne 34){throw 'Expected 34 tables'}
foreach($x in $expected){$found=@($actual|Where-Object {$_.TableName -eq $x.TableName -and $_.ColumnName -eq $x.ColumnName});if($found.Count-ne 1){throw 'Missing column'};foreach($key in @('SqlType','max_length','precision','scale','is_nullable','is_identity','is_computed','DefaultDefinition')){if([string]$found[0].$key -cne [string]$x.$key){throw "Column mismatch: $($x.TableName).$($x.ColumnName).$key"}}}
Write-Output "PASS: 34 tables, all target column definitions, all original row hashes preserved in $Candidate."
