param([ValidateSet('Sessions','Recovery','All')][string]$Stage='All')
$ErrorActionPreference='Stop'
if(!$db -or $db.State -ne 'Open' -or $db.Database -ne 'fyp_Humrah_Test'){throw 'Verified open Testing connection required'}
function Rows($sql){$cmd=$db.CreateCommand();$cmd.CommandText=$sql;$r=$cmd.ExecuteReader();try{$t=[Data.DataTable]::new();$t.Load($r);foreach($row in $t.Rows){$h=@{};foreach($c in $t.Columns){$h[$c.ColumnName]=if($row.IsNull($c.ColumnName)){$null}else{$row[$c.ColumnName]}};[pscustomobject]$h}}finally{$cmd.Dispose()}}
$specs=@{
AuthSession=@('SessionId:uniqueidentifier:16:0','UserId:int:4:0','CreatedAt:datetime2:8:0','ExpiresAt:datetime2:8:0','DeviceLabel:nvarchar:200:1','LastUsedAt:datetime2:8:1','RevokedAt:datetime2:8:1','RevocationReason:varchar:32:1');
AuthRefreshToken=@('RefreshTokenId:bigint:8:0:1','SessionId:uniqueidentifier:16:0','TokenHash:binary:32:0','CreatedAt:datetime2:8:0','ExpiresAt:datetime2:8:0','ConsumedAt:datetime2:8:1','RevokedAt:datetime2:8:1','RotatedFromTokenId:bigint:8:1');
PasswordRecovery=@('RecoveryId:bigint:8:0:1','UserId:int:4:0','CodeHash:binary:32:0','CreatedAt:datetime2:8:0','ConsumedAt:datetime2:8:1','RevokedAt:datetime2:8:1')}
$tables=if($Stage -eq 'Sessions'){@('AuthSession','AuthRefreshToken')}elseif($Stage -eq 'Recovery'){@('PasswordRecovery')}else{@('AuthSession','AuthRefreshToken','PasswordRecovery')}
foreach($table in $tables){
 $cols=@(Rows "SELECT c.name,TYPE_NAME(c.system_type_id) SqlType,c.max_length,c.is_nullable,c.is_identity,c.is_computed,c.scale,dc.name DefaultName,dc.definition DefaultDefinition,CONVERT(bigint,ic.seed_value) SeedValue,CONVERT(bigint,ic.increment_value) IncrementValue FROM sys.columns c LEFT JOIN sys.default_constraints dc ON dc.object_id=c.default_object_id LEFT JOIN sys.identity_columns ic ON ic.object_id=c.object_id AND ic.column_id=c.column_id WHERE c.object_id=OBJECT_ID('dbo.$table')")
 if($cols.Count -ne $specs[$table].Count){throw "Wrong exact column count: $table"}
 foreach($spec in $specs[$table]){
  $p=$spec.Split(':');$c=@($cols|Where-Object name -CEQ $p[0]);$identity=$p.Count -eq 5
  if($c.Count -ne 1 -or $c[0].SqlType -cne $p[1] -or $c[0].max_length -ne [int]$p[2] -or [int]$c[0].is_nullable -ne [int]$p[3] -or $c[0].is_identity -ne $identity -or $c[0].is_computed){throw "Column mismatch: $table.$($p[0])"}
  if($p[1] -eq 'datetime2' -and $c[0].scale -ne 7){throw 'Wrong datetime precision'}
  if($identity -and ($c[0].SeedValue -ne 1 -or $c[0].IncrementValue -ne 1)){throw 'Wrong identity seed/increment'}
  if($p[0] -eq 'CreatedAt'){if($c[0].DefaultName -cne ('DF_'+$table+'_Created')){throw 'Wrong default constraint name'};if($c[0].DefaultDefinition.ToLowerInvariant() -notin '(sysutcdatetime())','sysutcdatetime()'){throw 'Wrong UTC default'}}elseif($c[0].DefaultDefinition){throw 'Unexpected default'}
 }
}
$indexes=@(
@('AuthSession','PK_AuthSession','SessionId',1,1,''),@('AuthSession','IX_AuthSession_User','UserId,ExpiresAt',2,0,''),
@('AuthRefreshToken','PK_AuthRefreshToken','RefreshTokenId',1,1,''),@('AuthRefreshToken','UQ_AuthRefreshToken_Hash','TokenHash',2,1,''),@('AuthRefreshToken','UQ_AuthRefreshToken_Id_Session','RefreshTokenId,SessionId',2,1,''),@('AuthRefreshToken','IX_AuthRefreshToken_Session','SessionId',2,0,''),@('AuthRefreshToken','UX_AuthRefreshToken_Rotation','RotatedFromTokenId',2,1,'([RotatedFromTokenId] IS NOT NULL)'),
@('PasswordRecovery','PK_PasswordRecovery','RecoveryId',1,1,''),@('PasswordRecovery','UQ_PasswordRecovery_Hash','CodeHash',2,1,''),@('PasswordRecovery','UX_PasswordRecovery_ActiveUser','UserId',2,1,'([ConsumedAt] IS NULL AND [RevokedAt] IS NULL)'))
foreach($s in $indexes|Where-Object {$_[0] -in $tables}){
 $rows=@(Rows "SELECT i.name,i.type,i.is_primary_key,i.is_unique_constraint,i.is_unique,i.is_disabled,i.is_hypothetical,i.has_filter,i.filter_definition,c.name ColumnName,k.key_ordinal,k.is_descending_key FROM sys.indexes i JOIN sys.index_columns k ON k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id WHERE i.object_id=OBJECT_ID('dbo.$($s[0])') AND i.name='$($s[1])' ORDER BY k.key_ordinal")
 if(!$rows.Count -or ($rows.ColumnName -join ',') -cne $s[2] -or ($rows.key_ordinal -join ',') -ne ((1..$rows.Count)-join ',') -or @($rows|Where-Object is_descending_key).Count -or $rows[0].type -ne $s[3] -or [int]$rows[0].is_unique -ne $s[4] -or $rows[0].is_disabled -or $rows[0].is_hypothetical){throw "Index mismatch: $($s[1])"}
 if($s[1].StartsWith('PK_') -and !$rows[0].is_primary_key -or $s[1].StartsWith('UQ_') -and !$rows[0].is_unique_constraint){throw 'Expected PK/UQ constraint identity missing'}
 if(([regex]::Replace([string]$rows[0].filter_definition,'\s+','')) -cne ([regex]::Replace($s[5],'\s+',''))){throw "Exact filter mismatch: $($s[1])"}
}
$fks=@(@('AuthSession','FK_AuthSession_User','User','UserId=UserId'),@('AuthRefreshToken','FK_AuthRefreshToken_Session','AuthSession','SessionId=SessionId'),@('AuthRefreshToken','FK_AuthRefreshToken_PreviousSameSession','AuthRefreshToken','RotatedFromTokenId=RefreshTokenId,SessionId=SessionId'),@('PasswordRecovery','FK_PasswordRecovery_User','User','UserId=UserId'))
foreach($s in $fks|Where-Object {$_[0] -in $tables}){
 $rows=@(Rows "SELECT OBJECT_NAME(fk.referenced_object_id) Target,fk.is_disabled,fk.is_not_trusted,fk.delete_referential_action DeleteAction,fk.update_referential_action UpdateAction,c.name ChildColumn,p.name ParentColumn FROM sys.foreign_keys fk JOIN sys.foreign_key_columns k ON k.constraint_object_id=fk.object_id JOIN sys.columns c ON c.object_id=k.parent_object_id AND c.column_id=k.parent_column_id JOIN sys.columns p ON p.object_id=k.referenced_object_id AND p.column_id=k.referenced_column_id WHERE fk.parent_object_id=OBJECT_ID('dbo.$($s[0])') AND fk.name='$($s[1])' ORDER BY k.constraint_column_id")
 if(!$rows.Count -or (($rows|ForEach-Object {"$($_.ChildColumn)=$($_.ParentColumn)"})-join ',') -cne $s[3] -or @($rows|Where-Object {$_.Target -cne $s[2] -or $_.is_disabled -or $_.is_not_trusted -or $_.DeleteAction -ne 0 -or $_.UpdateAction -ne 0}).Count){throw "FK mismatch: $($s[1])"}
}
$checks=@(@('AuthSession','CK_AuthSession_Expiry','([ExpiresAt]>[CreatedAt])'),@('AuthRefreshToken','CK_AuthRefreshToken_Expiry','([ExpiresAt]>[CreatedAt])'),@('AuthRefreshToken','CK_AuthRefreshToken_NotSelf','([RotatedFromTokenId] IS NULL OR [RotatedFromTokenId]<>[RefreshTokenId])'))
foreach($s in $checks|Where-Object {$_[0] -in $tables}){
 $row=@(Rows "SELECT definition,is_disabled,is_not_trusted FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID('dbo.$($s[0])') AND name='$($s[1])'")
 if($row.Count -ne 1 -or $row[0].is_disabled -or $row[0].is_not_trusted -or [regex]::Replace($row[0].definition,'\s+','') -cne [regex]::Replace($s[2],'\s+','')){throw "CHECK definition mismatch: $($s[1])"}
}
"PASS exact $Stage columns/identity/defaults/PK/UQ/index/filter/FK/CHECK metadata"
