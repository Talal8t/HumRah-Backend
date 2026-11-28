param([switch]$IsolationVerified)
$ErrorActionPreference='Stop'
if(!$IsolationVerified -or (git -C "$PSScriptRoot/../.." branch --show-current) -ne 'main'){throw 'Verified Testing on main required.'}
. "$PSScriptRoot/Common.ps1"
. "$PSScriptRoot/Registration.Db.ps1"
. "$PSScriptRoot/Registration.Cases.ps1"
Assert-RegistrationIsolation
$out=Join-Path $PSScriptRoot ('../Reports/RemainingContacts-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')+'.csv')
function Record($Name,$Expected,$Actual,[bool]$Proof){
    [pscustomobject]@{Scenario=$Name;Expected=$Expected;Actual=$Actual;Status=$(if($Proof -and $Expected -eq $Actual){'PASS'}else{'FAIL'})}|Export-Csv $out -Append -NoTypeInformation
}
function Contact($Phone){@{contactName='Synthetic';phoneNumber=$Phone;relationship='Sibling'}}
try{
    # Synthetic requests use the same helper that checks contact rows and default primary flags.
    foreach($name in 'invalid','equivalent duplicate','four contacts','three canonical contacts'){
        $body=New-RegistrationBody
        $expected=400
        switch($name){
            'invalid' {$body.emergencyContacts[0].phoneNumber='abc'}
            'equivalent duplicate' {$body.emergencyContacts+=Contact '+92 300-0000000'}
            'four contacts' {foreach($i in 1..3){$body.emergencyContacts+=Contact "0300000000$i"}}
            'three canonical contacts' {$body.emergencyContacts+=Contact '+92 300-0000001';$body.emergencyContacts+=Contact '03000000002';$expected=200}
        }
        $r=Test-SignupAttempt $body $expected
        Record "Signup $name" $expected $r.Reply.Status $r.OK
        if($expected -eq 200 -and $r.OK){$fixture=$r.Reply.Data}
    }
    if($fixture){
        $first=@(Get-RegistrationContacts $fixture.userId)[0]
        $id=(Read-RegistrationSql 'SELECT ContactId FROM dbo.EmergencyContact WHERE UserId=@id AND IsPrimary=1' @{id=$fixture.userId}).ContactId
        $path="/api/profile/emergency-contacts/$id"
        foreach($case in @(@{Number='abc';Status=400},@{Number='03000000001';Status=409})){
            $r=Invoke-TestApi -Method PUT -Path $path -Body (Contact $case.Number) -Token $fixture.accessToken
            $recheck=@(Get-RegistrationContacts $fixture.userId)
            Record "Profile edit HTTP $($case.Status)" $case.Status $r.Status ($recheck.Count -eq 3 -and $recheck[0].PhoneNumber -eq $first.PhoneNumber -and $recheck[0].IsPrimary)
        }
    }
}finally{$script:Client.Dispose()}
$results=Import-Csv $out
$results|Format-Table -AutoSize
if($results.Count -ne 6 -or $results.Status -contains 'FAIL'){exit 1}
