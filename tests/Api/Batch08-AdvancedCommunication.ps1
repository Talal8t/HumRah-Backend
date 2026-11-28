param([switch]$IsolationVerified)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
if(!$IsolationVerified -or (git -C $root branch --show-current) -ne 'main'){throw 'Verified Testing on main required.'}
. "$PSScriptRoot/Common.ps1"
. "$PSScriptRoot/Registration.Db.ps1"
. "$PSScriptRoot/Registration.Cases.ps1"
Assert-RegistrationIsolation
$out=Join-Path $PSScriptRoot ('../Reports/Batch08-Communication-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')+'.csv')
function Check($Name,$Expected,$Actual,[bool]$Proof=$true){
    [pscustomobject]@{Scenario=$Name;Status=$(if("$Expected" -eq "$Actual" -and $Proof){'PASS'}else{'FAIL'});Expected=$Expected;Actual=$Actual;Proof=$Proof}|Export-Csv $out -Append -NoTypeInformation
}
function Api($M,$P,$B=$null,$T=''){Invoke-TestApi -Method $M -Path $P -Body $B -Token $T}
foreach($source in 'Run-Batch01WithTestApi.ps1','Batch01-AccountManagement.ps1','Batch07-SignalR.ps1'){
    $tokens=$null;$errors=$null
    $ast=[Management.Automation.Language.Parser]::ParseFile("$PSScriptRoot/$source",[ref]$tokens,[ref]$errors)
    foreach($fn in $ast.FindAll({param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -in 'Invoke-BatchRestart','SignedToken','Base64Url','ConnectHub','WriteHubFrame','ReadHubFrame'},$false)){
        $definition=$fn.Extent.Text
        if($fn.Name -eq 'Invoke-BatchRestart'){
            $definition=$definition.Replace("'-UseProvidedSigningKey')", "'-UseProvidedSigningKey','-SkipBuild')")
            $definition=$definition.Replace("Join-Path "+'$PSScriptRoot'+" 'Start-TestApi.ps1'", "Join-Path "+'$root'+" 'tests/Api/Start-TestApi.ps1'")
        }
        . ([scriptblock]::Create($definition))
    }
}
function Negotiate($Token){
    $null=Assert-TestListener
    $m=[Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::Post,"$script:TestBaseUrl/hubs/humrah/negotiate?negotiateVersion=1")
    try{
        $m.Headers.Authorization=[Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$Token)
        $response=$script:Client.SendAsync($m).GetAwaiter().GetResult()
        try{[int]$response.StatusCode}finally{$response.Dispose()}
    }finally{$m.Dispose()}
}
function NotificationState($Id){Read-RegistrationSql 'SELECT AttemptCount,DeliveryStatus,AcknowledgedAt FROM dbo.Notification WHERE NotificationId=@id' @{id=$Id}}
try{
    $sender=(Test-SignupAttempt (New-RegistrationBody) 200).Reply.Data
    $body=New-RegistrationBody
    $receiver=(Test-SignupAttempt $body 200).Reply.Data
    if(!$sender.userId -or !$receiver.userId){throw 'Synthetic account fixture unavailable'}
    $group=Api POST '/api/groups' @{groupName='Synthetic restart and retry'} $sender.accessToken
    $inv=Api POST "/api/groups/$($group.Data.groupId)/invitations" @{receiverUserId=$receiver.userId} $sender.accessToken
    Check 'Persist notice for disconnected group invite recipient' 200 $inv.Status
    $row=Read-RegistrationSql "SELECT TOP(1) NotificationId FROM dbo.Notification WHERE UserId=@u AND NotificationType='GroupInvitation' ORDER BY NotificationId DESC" @{u=$receiver.userId}
    $nid=$row.NotificationId
    if(!$nid){throw 'Notice fixture unavailable'}
    # Default worker timing preserve karo, first retry ko bounded poll se dekho.
    $deadline=[DateTime]::UtcNow.AddSeconds(19)
    do{
        $attempt=NotificationState $nid
        if($attempt.AttemptCount -ge 2){break}
        Start-Sleep -Milliseconds 550
    }while([DateTime]::UtcNow -lt $deadline)
    Check 'Disconnected recipient reaches a second delivery attempt' $true ($attempt.AttemptCount -ge 2 -and !$attempt.AcknowledgedAt)
    $ack=Api PATCH "/api/notifications/$nid/acknowledge" $null $receiver.accessToken
    $acknowledged=NotificationState $nid
    Check 'Acknowledgement during retry persists' 204 $ack.Status ($acknowledged.AcknowledgedAt -ne $null)
    Invoke-BatchRestart
    Check 'Old token rejected after Testing key rotation' 401 (Api GET "/api/notifications/$nid" $null $receiver.accessToken).Status
    $login=Api POST '/api/auth/login' @{identifier=$body.emailAddress;password=$body.password}
    Check 'Fresh login retrieves committed notice after restart' 200 (Api GET "/api/notifications/$nid" $null $login.Data.accessToken).Status ($login.Data.userId -eq $receiver.userId -and (NotificationState $nid).AcknowledgedAt -ne $null)
    $now=[DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    $claims=@{sub=[string]$receiver.userId;iss='HumRah.Testing';aud='HumRah.Testing';iat=$now-120;nbf=$now-120;exp=$now-60}
    Check 'Expired JWT rejects hub negotiation' 401 (Negotiate (SignedToken $claims))
    $claims.exp=[DateTimeOffset]::UtcNow.ToUnixTimeSeconds()+6
    $token=SignedToken $claims
    $socket=ConnectHub $token
    try{
        $deadline=[DateTime]::UtcNow.AddSeconds(17)
        while([DateTime]::UtcNow -lt $deadline -and $socket.State -eq [Net.WebSockets.WebSocketState]::Open){
            $remaining=[int][math]::Max(1,($deadline-[DateTime]::UtcNow).TotalMilliseconds)
            $null=ReadHubFrame $socket $remaining
        }
        Check 'Hub closes authenticated socket at token expiration' $true ($socket.State -in [Net.WebSockets.WebSocketState]::CloseReceived,[Net.WebSockets.WebSocketState]::Closed)
    }catch [OperationCanceledException]{Check 'Hub closes authenticated socket at token expiration' $true $false}
    finally{$socket.Dispose()}
}finally{
    Remove-Item Env:HUMRAH_TEST_JWT_KEY -ErrorAction SilentlyContinue
    $script:Client.Dispose()
}
$results=Import-Csv $out
$results|Group-Object Status|Select-Object Name,Count
$results|Where-Object Status -eq 'FAIL'|Format-Table -AutoSize
if($results.Status -contains 'FAIL'){exit 1}
