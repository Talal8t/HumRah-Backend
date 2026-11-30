param([switch]$IsolationVerified)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
if(!$IsolationVerified -or (git -C $root branch --show-current) -ne 'main'){throw 'Verified Testing on main required.'}
. "$PSScriptRoot/Common.ps1"
. "$PSScriptRoot/Registration.Db.ps1"
. "$PSScriptRoot/Registration.Cases.ps1"
Assert-RegistrationIsolation
$out=Join-Path $PSScriptRoot ('../Reports/DemoNotificationExpiry-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')+'.csv')
function Check($Name,$Expected,$Actual,[bool]$Proof=$true){
    [pscustomobject]@{Scenario=$Name;Status=$(if("$Expected" -eq "$Actual" -and $Proof){'PASS'}else{'FAIL'});Expected=$Expected;Actual=$Actual;Proof=$Proof}|Export-Csv $out -Append -NoTypeInformation
}
function Api($M,$P,$B=$null,$T=''){Invoke-TestApi -Method $M -Path $P -Body $B -Token $T}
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
    # Test API par chhoti retry timing se end state check karo.
    $deadline=[DateTime]::UtcNow.AddSeconds(45)
    do {
        $attempt=NotificationState $nid
        if($attempt.DeliveryStatus -eq 'Failed'){break}
        Start-Sleep -Milliseconds 600
    }while([DateTime]::UtcNow -lt $deadline)
    Check 'Unacknowledged notification reaches terminal expiry' 'Failed' $attempt.DeliveryStatus ($attempt.AttemptCount -eq 5 -and !$attempt.AcknowledgedAt)
    Start-Sleep -Seconds 3
    $after=NotificationState $nid
    Check 'Terminal notification is not claimed again' 5 $after.AttemptCount ($after.DeliveryStatus -eq 'Failed')
}finally{$script:Client.Dispose()}
$results=Import-Csv $out
$results|Group-Object Status|Select-Object Name,Count
if($results.Status -contains 'FAIL'){exit 1}
