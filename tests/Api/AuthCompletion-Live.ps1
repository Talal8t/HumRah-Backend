param([switch]$IsolationVerified,[ValidateSet('Run','AfterRestart','WireUtc')][string]$Phase='Run')
$ErrorActionPreference='Stop'
. "$PSScriptRoot/Common.ps1";. "$PSScriptRoot/Registration.Db.ps1";. "$PSScriptRoot/Registration.Cases.ps1"
if(!$IsolationVerified -or (git -C "$PSScriptRoot/../.." branch --show-current) -ne 'main'){throw 'Isolated main required'};Assert-RegistrationIsolation
$out="$PSScriptRoot/../Reports/AuthFinal-$Phase-$([DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')).csv"
$fixture="$PSScriptRoot/../.local/auth-final-fixture.dpapi"
function SaveFixture { $script:f|ConvertTo-Json -Depth 15 -Compress|ConvertTo-SecureString -AsPlainText -Force|ConvertFrom-SecureString|Set-Content $fixture }
function Api($m,$p,$b=$null,$t='') { Invoke-TestApi -Method $m -Path $p -Body $b -Token $t }
function Check($name,$expected,$actual,[bool]$proof=$true){[pscustomobject]@{Scenario=$name;Expected=$expected;Actual=$actual;Status=$(if("$expected" -eq "$actual" -and $proof){'PASS'}else{'FAIL'})}|Export-Csv $out -Append -NoTypeInformation}
$script:windowStart=$null;$script:sensitiveCalls=0
function ReserveSensitive([int]$n=1){
 if($null -eq $script:windowStart){$script:windowStart=[DateTime]::UtcNow}
 if($script:sensitiveCalls+$n -gt 8){
  Write-Output 'Waiting for the unchanged authentication rate-limit window.'|Out-Host
  while([DateTime]::UtcNow -lt $script:windowStart.AddSeconds(62)){Start-Sleep -Seconds 5}
  $script:windowStart=[DateTime]::UtcNow;$script:sensitiveCalls=0
 }
 $script:sensitiveCalls+=$n
}
function Sensitive($path,$body,$token=''){ReserveSensitive;if($Phase -eq 'AfterRestart'){Invoke-AuthWireApi -Method POST -Path $path -Body $body -Token $token}else{Api POST $path $body $token}}
function Login($account,$label='Synthetic device'){Api POST '/api/auth/login' @{identifier=$account.body.emailAddress;password=$account.body.password;deviceLabel=$label}}
if(Test-Path $fixture){$sec=ConvertTo-SecureString ((Get-Content -Raw $fixture).Trim());$script:f=([PSCredential]::new('fixture',$sec).GetNetworkCredential().Password)|ConvertFrom-Json}else{
 $a=New-RegistrationBody;$b=New-RegistrationBody;$ar=Api POST '/api/auth/signup' $a;$br=Api POST '/api/auth/signup' $b
 Check 'Signup issues persistent session A' 200 $ar.Status ($ar.Data.sessionId -and $ar.Data.refreshToken)
 Check 'Signup issues persistent session B' 200 $br.Status ($br.Data.sessionId -and $br.Data.refreshToken)
 if(!$ar.Data.refreshToken -or !$br.Data.refreshToken){throw 'Enabled session issuance required'}
 $script:f=@{a=@{body=$a;initial=$ar.Data};b=@{body=$b;initial=$br.Data};restart=$null};SaveFixture
}
# PowerShell 7.5 converts ISO timestamps to DateTime automatically; inspect raw JSON strings for wire-format tests.
$wireTokens=$null;$wireErrors=$null;$wireAst=[Management.Automation.Language.Parser]::ParseFile("$PSScriptRoot/Common.ps1",[ref]$wireTokens,[ref]$wireErrors)
$wireFn=$wireAst.Find({param($n)$n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq 'Invoke-TestApi'},$false)
. ([scriptblock]::Create($wireFn.Extent.Text.Replace('function Invoke-TestApi','function Invoke-AuthWireApi').Replace('ConvertFrom-Json','ConvertFrom-Json -DateKind String')))
if($Phase -eq 'WireUtc'){
 $wire=Invoke-AuthWireApi -Method GET -Path '/api/auth/sessions' -Token $f.restart.accessToken
 $row=@($wire.Data|Where-Object sessionId -eq $f.restart.sessionId)[0]
 Check 'Actual wire timestamps retain UTC offset' 200 $wire.Status ($row.expiresAt.EndsWith('Z') -and $row.createdAt.EndsWith('Z'))
}elseif($Phase -eq 'AfterRestart'){
 Check 'Persisted JWT survives actual API restart' 200 (Api GET '/api/auth/me' $null $f.restart.accessToken).Status
 $next=Sensitive '/api/auth/refresh' @{refreshToken=$f.restart.refreshToken}
 Check 'Persisted refresh credential rotates after restart' 200 $next.Status ($next.Data.sessionId -eq $f.restart.sessionId)
 Check 'Rotated JWT after restart is authorized' 200 (Api GET '/api/auth/me' $null $next.Data.accessToken).Status
 Check 'SQL session expiration retains UTC offset' $true ([string]$next.Data.sessionExpiresAt -match 'Z$')
 $f.restart=$next.Data;SaveFixture
}else{
 $a=$f.a;$b=$f.b
 Check 'Authenticated identity matches signup account' 200 ($me=Api GET '/api/auth/me' $null $a.initial.accessToken).Status ($me.Data.userId -eq $a.initial.userId)
 $login=Login $a;Check 'Login issues another independent device session' 200 $login.Status ($login.Data.sessionId -ne $a.initial.sessionId -and $login.Data.refreshToken)
 $tokens=$login.Data
 $state=Read-RegistrationSql 'SELECT COUNT(*) N FROM dbo.AuthSession WHERE UserId=@u AND RevokedAt IS NULL' @{u=$a.initial.userId}
 Check 'Two independent sessions persisted' $true ($state.N -ge 2)
 $list=Api GET '/api/auth/sessions' $null $tokens.accessToken
 Check 'Session metadata excludes credentials' 200 $list.Status (@($list.Data|Where-Object {$_.PSObject.Properties.Name -contains 'tokenHash' -or $_.PSObject.Properties.Name -contains 'refreshToken'}).Count -eq 0)
 Check 'Invalid opaque refresh credential' 401 (Sensitive '/api/auth/refresh' @{refreshToken=('A'*43)}).Status
 $rotated=Sensitive '/api/auth/refresh' @{refreshToken=$tokens.refreshToken}
 Check 'Refresh rotates within same device session' 200 $rotated.Status ($rotated.Data.sessionId -eq $tokens.sessionId -and $rotated.Data.refreshToken -ne $tokens.refreshToken)
 $dbstate=Read-RegistrationSql 'SELECT COUNT(*) N,SUM(CASE WHEN ConsumedAt IS NOT NULL THEN 1 ELSE 0 END) Consumed,MIN(DATALENGTH(TokenHash)) HashBytes FROM dbo.AuthRefreshToken WHERE SessionId=@id' @{id=[Guid]$tokens.sessionId}
 Check 'Rotation hashes and predecessor persisted' 2 $dbstate.N ($dbstate.Consumed -eq 1 -and $dbstate.HashBytes -eq 32)
 Check 'Rotated JWT accepted' 200 (Api GET '/api/auth/me' $null $rotated.Data.accessToken).Status
 Check 'Reused refresh revokes session' 401 (Sensitive '/api/auth/refresh' @{refreshToken=$tokens.refreshToken}).Status
 Check 'Revoked access JWT rejected' 401 (Api GET '/api/auth/me' $null $rotated.Data.accessToken).Status
 Check 'Another account unaffected by replay' 200 (Api GET '/api/auth/me' $null $b.initial.accessToken).Status
 $one=(Login $a 'Synthetic one').Data;$two=(Login $a 'Synthetic two').Data
 Check 'Cannot revoke another account session' 404 (Api DELETE "/api/auth/sessions/$($b.initial.sessionId)" $null $one.accessToken).Status
 Check 'Individual owned session revocation' 204 (Api DELETE "/api/auth/sessions/$($two.sessionId)" $null $one.accessToken).Status
 Check 'Individually revoked session rejected' 401 (Api GET '/api/auth/me' $null $two.accessToken).Status
 Check 'Other owned device remains valid' 200 (Api GET '/api/auth/me' $null $one.accessToken).Status
 Check 'Current-device logout' 204 (Api POST '/api/auth/logout' $null $one.accessToken).Status
 Check 'Logged-out JWT rejected' 401 (Api GET '/api/auth/me' $null $one.accessToken).Status
 Check 'Original device survives individual logout' 200 (Api GET '/api/auth/me' $null $a.initial.accessToken).Status
 $three=(Login $a).Data
 Check 'Logout all devices' 204 (Api POST '/api/auth/logout-all' $null $three.accessToken).Status
 Check 'All earlier owned sessions rejected' 401 (Api GET '/api/auth/me' $null $a.initial.accessToken).Status
 Check 'Logout all does not revoke other user' 200 (Api GET '/api/auth/me' $null $b.initial.accessToken).Status
 $tokens=(Login $a).Data
 $errors=$null;$astTokens=$null;$ast=[Management.Automation.Language.Parser]::ParseFile("$PSScriptRoot/Batch01-AccountManagement.ps1",[ref]$astTokens,[ref]$errors)
 $fn=$ast.Find({param($n)$n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq 'BatchHttp'},$false)
 $jsonFn=$fn.Extent.Text.Replace('function BatchHttp','function BatchJson').Replace('[int]$r.StatusCode','[pscustomobject]@{Status=[int]$r.StatusCode;Data=($r.Content.ReadAsStringAsync().GetAwaiter().GetResult()|ConvertFrom-Json)}');. ([scriptblock]::Create($jsonFn))
 ReserveSensitive 2;$job=@{Method='POST';Path='/api/auth/refresh';Body=(@{refreshToken=$tokens.refreshToken}|ConvertTo-Json -Compress)}
 $race=@(BatchJson @($job,$job));Check 'Concurrent refresh has one rotation and one replay rejection' '200,401' (($race.Status|Sort-Object)-join ',')
 $winner=@($race|Where-Object Status -eq 200)[0]
 Check 'Replay revokes even the rotated winner credential' 401 (Api GET '/api/auth/me' $null $winner.Data.accessToken).Status
 $state=Read-RegistrationSql 'SELECT COUNT(*) N FROM dbo.AuthRefreshToken WHERE SessionId=@s AND RevokedAt IS NULL' @{s=[Guid]$tokens.sessionId}
 Check 'Replay leaves no usable refresh row' 0 $state.N
 $tokens=(Login $a).Data
 Check 'Incorrect password cannot issue recovery code' 400 (Sensitive '/api/auth/recovery-code' @{currentPassword='invalid synthetic credential'} $tokens.accessToken).Status
 $first=Sensitive '/api/auth/recovery-code' @{currentPassword=$a.body.password} $tokens.accessToken
 Check 'Recovery credential issued once' 200 $first.Status ($first.Data.recoveryCode.Length -eq 43)
 $second=Sensitive '/api/auth/recovery-code' @{currentPassword=$a.body.password} $tokens.accessToken
 Check 'Replacement recovery credential differs' 200 $second.Status ($first.Data.recoveryCode -ne $second.Data.recoveryCode)
 $codes=Read-RegistrationSql 'SELECT COUNT(*) N,SUM(CASE WHEN RevokedAt IS NULL AND ConsumedAt IS NULL THEN 1 ELSE 0 END) Active,MIN(DATALENGTH(CodeHash)) HashBytes FROM dbo.PasswordRecovery WHERE UserId=@u' @{u=$a.initial.userId}
 Check 'Only hashes and one active recovery row persisted' $true ($codes.N -ge 2 -and $codes.Active -eq 1 -and $codes.HashBytes -eq 32)
 Check 'Replaced recovery credential is invalid' 400 (Sensitive '/api/auth/recovery/reset' @{recoveryCode=$first.Data.recoveryCode;newPassword=$a.body.password}).Status
 Check 'Unknown recovery credential invalid' 400 (Sensitive '/api/auth/recovery/reset' @{recoveryCode=('B'*43);newPassword=$a.body.password}).Status
 Check 'Weak password rejected without recovery consumption' 400 (Sensitive '/api/auth/recovery/reset' @{recoveryCode=$second.Data.recoveryCode;newPassword='abc'}).Status
 $active=Read-RegistrationSql 'SELECT COUNT(*) N FROM dbo.PasswordRecovery WHERE UserId=@u AND ConsumedAt IS NULL AND RevokedAt IS NULL' @{u=$a.initial.userId}
 Check 'Failed recovery retains active code' 1 $active.N
 $newPassword='Aa9!'+[Guid]::NewGuid().ToString('N')
 Check 'Successful offline recovery' 204 (Sensitive '/api/auth/recovery/reset' @{recoveryCode=$second.Data.recoveryCode;newPassword=$newPassword}).Status
 Check 'Recovery revokes old access token' 401 (Api GET '/api/auth/me' $null $tokens.accessToken).Status
 Check 'Old password no longer logs in' 401 (Login $a).Status
 $a.body.password=$newPassword;$a.body.confirmPassword=$newPassword;SaveFixture
 $newLogin=Login $a;Check 'New password logs in' 200 $newLogin.Status
 Check 'Consumed recovery cannot be reused' 400 (Sensitive '/api/auth/recovery/reset' @{recoveryCode=$second.Data.recoveryCode;newPassword=$newPassword}).Status
 $code=Sensitive '/api/auth/recovery-code' @{currentPassword=$newPassword} $newLogin.Data.accessToken
 ReserveSensitive 2;$finalPassword='Aa9!'+[Guid]::NewGuid().ToString('N')
 $job=@{Method='POST';Path='/api/auth/recovery/reset';Body=(@{recoveryCode=$code.Data.recoveryCode;newPassword=$finalPassword}|ConvertTo-Json -Compress)}
 $race=@(BatchJson @($job,$job));Check 'Concurrent recovery consumes code once' '204,400' (($race.Status|Sort-Object)-join ',')
 $a.body.password=$finalPassword;$a.body.confirmPassword=$finalPassword;SaveFixture
 Check 'Concurrent recovery revokes previous session' 401 (Api GET '/api/auth/me' $null $newLogin.Data.accessToken).Status
 Check 'Other account survives password recovery' 200 (Api GET '/api/auth/me' $null $b.initial.accessToken).Status
 $f.restart=(Login $a 'Restart fixture').Data;SaveFixture
}
$rows=Import-Csv $out;$rows|Group-Object Status|Select-Object Name,Count;$rows|Where-Object Status -eq 'FAIL'|Format-Table
if($rows.Status -contains 'FAIL'){exit 1}


