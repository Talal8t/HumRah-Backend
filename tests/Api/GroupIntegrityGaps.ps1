param([switch]$IsolationVerified,[switch]$Advanced,[switch]$MultiplePassengers)
$ErrorActionPreference='Stop'
if(!$IsolationVerified -or (git -C "$PSScriptRoot/../.." branch --show-current) -ne 'main'){throw 'Verified Testing on main required.'}
. "$PSScriptRoot/Common.ps1"
. "$PSScriptRoot/Registration.Db.ps1"
. "$PSScriptRoot/Registration.Cases.ps1"
Assert-RegistrationIsolation
$out=Join-Path $PSScriptRoot ('../Reports/GroupIntegrityGaps-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')+'.csv')
function Check($Name,$Expected,$Actual,[bool]$Proof=$true){
    # Har result foran CSV mein save karna.
    [pscustomobject]@{Scenario=$Name;Status=$(if("$Expected" -eq "$Actual" -and $Proof){'PASS'}else{'FAIL'});Expected=$Expected;Actual=$Actual;Proof=$Proof}|Export-Csv $out -Append -NoTypeInformation
}
function Api($M,$P,$B=$null,$T=''){Invoke-TestApi -Method $M -Path $P -Body $B -Token $T}
function Account{
    $r=Test-SignupAttempt (New-RegistrationBody) 200
    if(!$r.OK){throw 'Fixture signup failed'}
    $r.Reply.Data
}
foreach($source in 'Batch01-AccountManagement.ps1','Batch02-03-Verification.ps1'){
    $tokens=$null;$errors=$null
    $ast=[Management.Automation.Language.Parser]::ParseFile("$PSScriptRoot/$source",[ref]$tokens,[ref]$errors)
    foreach($fn in $ast.FindAll({param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -in 'BatchHttp','DriverFields','DriverSubmit'},$false)){
        . ([scriptblock]::Create($fn.Extent.Text))
    }
}
# Wohi membership row leave aur removal ke baad dobara active honi chahiye.
$d=Account;$r=Account;$dt=$d.accessToken;$rt=$r.accessToken
$base='/api/groups';$g=Api POST $base @{groupName='Synthetic membership rejoin'} $dt;$id=$g.Data.groupId
if(!$id){throw 'Group fixture failed'};$path="$base/$id"
function JoinAgain {
    $i=Api POST "$path/invitations" @{receiverUserId=$r.userId} $dt
    Check 'Reinvitation created' 200 $i.Status
    if(!$i.Data.invitationId){throw 'Invitation missing'}
    Check 'Invitation accepted' 200 (Api POST "$base/invitations/$($i.Data.invitationId)/accept" $null $rt).Status
}
JoinAgain
$old=(Read-RegistrationSql 'SELECT GroupMemberId FROM dbo.GroupMembers WHERE GroupId=@g AND UserId=@u' @{g=$id;u=$r.userId}).GroupMemberId
Check 'Voluntary leave' 204 (Api POST "$path/leave" $null $rt).Status
JoinAgain
$row=Read-RegistrationSql 'SELECT GroupMemberId,MembershipStatus FROM dbo.GroupMembers WHERE GroupId=@g AND UserId=@u' @{g=$id;u=$r.userId}
Check 'Leave and rejoin reactivates same row' $old $row.GroupMemberId (@($row).Count -eq 1 -and $row.MembershipStatus -eq 'Active')
Check 'Creator removes member' 204 (Api DELETE "$path/members/$($r.userId)" $null $dt).Status
JoinAgain
$row=Read-RegistrationSql 'SELECT GroupMemberId,MembershipStatus FROM dbo.GroupMembers WHERE GroupId=@g AND UserId=@u' @{g=$id;u=$r.userId}
Check 'Removal and reinvitation reactivates same row' $old $row.GroupMemberId (@($row).Count -eq 1 -and $row.MembershipStatus -eq 'Active')
$history=Read-RegistrationSql 'SELECT COUNT(*) N FROM dbo.GroupInvitation WHERE GroupId=@g AND ReceiverUserId=@u' @{g=$id;u=$r.userId}
Check 'Invitation history preserved' 3 $history.N
$results=Import-Csv $out;$results|Group-Object Status|Select-Object Name,Count
if($results.Status -contains 'FAIL'){exit 1}
