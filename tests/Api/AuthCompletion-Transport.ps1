param([switch]$IsolationVerified)
$ErrorActionPreference='Stop';. "$PSScriptRoot/Common.ps1";. "$PSScriptRoot/Registration.Db.ps1"
if(!$IsolationVerified){throw 'Isolation required'};Assert-RegistrationIsolation
$file="$PSScriptRoot/../.local/auth-final-fixture.dpapi";$sec=ConvertTo-SecureString ((Get-Content -Raw $file).Trim());$f=([PSCredential]::new('fixture',$sec).GetNetworkCredential().Password)|ConvertFrom-Json
$out="$PSScriptRoot/../Reports/AuthTransport-$([DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')).csv"
function Save{$f|ConvertTo-Json -Depth 15 -Compress|ConvertTo-SecureString -AsPlainText -Force|ConvertFrom-SecureString|Set-Content $file}
function Api($m,$p,$b=$null,$t=''){Invoke-TestApi -Method $m -Path $p -Body $b -Token $t}
function Check($n,$e,$a,[bool]$proof=$true){[pscustomobject]@{Scenario=$n;Expected=$e;Actual=$a;Status=$(if("$e" -eq "$a" -and $proof){'PASS'}else{'FAIL'})}|Export-Csv $out -Append -NoTypeInformation}
function Login($a){(Api POST '/api/auth/login' @{identifier=$a.body.emailAddress;password=$a.body.password}).Data}
$t=Login $f.a;$other=Login $f.b
Check 'Incorrect current password rejected' 400 (Api PUT '/api/profile/password' @{currentPassword='incorrect synthetic';newPassword=$f.a.body.password;confirmPassword=$f.a.body.password} $t.accessToken).Status
Check 'Weak password rejected' 400 (Api PUT '/api/profile/password' @{currentPassword=$f.a.body.password;newPassword='abc';confirmPassword='abc'} $t.accessToken).Status
$new='Aa9!'+[Guid]::NewGuid().ToString('N')
Check 'Password change succeeds' 204 (Api PUT '/api/profile/password' @{currentPassword=$f.a.body.password;newPassword=$new;confirmPassword=$new} $t.accessToken).Status
Check 'Password change revokes old access' 401 (Api GET '/api/auth/me' $null $t.accessToken).Status
Check 'Old password rejected after change' 401 (Api POST '/api/auth/login' @{identifier=$f.a.body.emailAddress;password=$f.a.body.password}).Status
$f.a.body.password=$new;$f.a.body.confirmPassword=$new;Save
$t=Login $f.a;Check 'Updated password creates valid session' 200 (Api GET '/api/auth/me' $null $t.accessToken).Status
Check 'Other account survives password change' 200 (Api GET '/api/auth/me' $null $other.accessToken).Status
# Actual websocket transport, same authenticated session as HTTP logout.
$ws=[Net.WebSockets.ClientWebSocket]::new();$ws.Options.SetRequestHeader('Authorization',"Bearer $($t.accessToken)")
$cts=[Threading.CancellationTokenSource]::new([TimeSpan]::FromSeconds(8));$closed=$false
try{
 $ws.ConnectAsync([uri]'ws://127.0.0.1:5285/hubs/humrah',$cts.Token).GetAwaiter().GetResult()
 $payload=[Text.Encoding]::UTF8.GetBytes('{"protocol":"json","version":1}'+[char]30)
 $ws.SendAsync([ArraySegment[byte]]::new($payload),[Net.WebSockets.WebSocketMessageType]::Text,$true,$cts.Token).GetAwaiter().GetResult()
 $buffer=[byte[]]::new(4096);$reply=$ws.ReceiveAsync([ArraySegment[byte]]::new($buffer),$cts.Token).GetAwaiter().GetResult()
 Check 'Actual SignalR handshake' $true ($ws.State -eq [Net.WebSockets.WebSocketState]::Open) ([Text.Encoding]::UTF8.GetString($buffer,0,$reply.Count).Contains('{}'))
 Check 'Logout current connected device' 204 (Api POST '/api/auth/logout' $null $t.accessToken).Status
 $wait=[Threading.CancellationTokenSource]::new([TimeSpan]::FromSeconds(5))
 try{
  while(!$closed){$reply=$ws.ReceiveAsync([ArraySegment[byte]]::new($buffer),$wait.Token).GetAwaiter().GetResult();if($reply.MessageType -eq [Net.WebSockets.WebSocketMessageType]::Close){$closed=$true}}
 }catch{if($_.Exception.GetBaseException() -is [Net.WebSockets.WebSocketException]){$closed=$true}else{throw}}finally{$wait.Dispose()}
 Check 'Revocation actually terminates websocket' $true $closed
}finally{$ws.Dispose();$cts.Dispose()}
$t=Login $f.a
$key=ConvertTo-SecureString ((Get-Content -Raw "$PSScriptRoot/../.local/auth-final-jwt.dpapi").Trim());$env:HUMRAH_TEST_JWT_KEY=[PSCredential]::new('test',$key).GetNetworkCredential().Password
$tokens=$null;$errors=$null;$ast=[Management.Automation.Language.Parser]::ParseFile("$PSScriptRoot/Batch01-AccountManagement.ps1",[ref]$tokens,[ref]$errors)
foreach($fn in $ast.FindAll({param($n)$n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -in 'Base64Url','SignedToken'},$false)){. ([scriptblock]::Create($fn.Extent.Text))}
$now=[DateTimeOffset]::UtcNow.ToUnixTimeSeconds();$claims=@{sub="$($f.a.initial.userId)";sid=$t.sessionId;iss='HumRah.Testing';aud='HumRah.Testing';nbf=$now-1200;exp=$now-600}
Check 'Expired correctly signed JWT rejected' 401 (Api GET '/api/auth/me' $null (SignedToken $claims)).Status
$claims.exp=$now+600;$claims.Remove('sid')
Check 'Legacy correctly signed JWT without sid rejected' 401 (Api GET '/api/auth/me' $null (SignedToken $claims)).Status
$claims.sid=$other.sessionId
Check 'JWT cannot borrow another user session' 401 (Api GET '/api/auth/me' $null (SignedToken $claims)).Status
$f.restart=$t;Save
$rows=Import-Csv $out;$rows|Group-Object Status|Select-Object Name,Count;$rows|Where-Object Status -eq 'FAIL'|Format-Table
if($rows.Status -contains 'FAIL'){exit 1}
