param([switch]$IsolationVerified)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/Common.ps1"
. "$PSScriptRoot/Registration.Db.ps1"
. "$PSScriptRoot/Registration.Cases.ps1"
if(!$IsolationVerified){throw 'Isolation required'};Assert-RegistrationIsolation
$out=Join-Path $PSScriptRoot ('../Reports/SavedGaps-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')+'.csv')
function Api($M,$P,$B=$null,$T=''){Invoke-TestApi -Method $M -Path $P -Body $B -Token $T}
function Check($Name,$Expected,$Actual,$Proof=$true){[pscustomobject]@{Scenario=$Name;Expected=$Expected;Actual=$Actual;Status=$(if($Expected -eq $Actual -and $Proof){'PASS'}else{'FAIL'})}|Export-Csv $out -Append -NoTypeInformation}
$a=(Test-SignupAttempt (New-RegistrationBody) 200).Reply.Data;$t=$a.accessToken
if(!$t){throw 'Fixture failed'}
$point=@{latitude=33.5973;longitude=73.0551};$end=@{latitude=33.6087;longitude=73.0699}
foreach($n in 300,301){
$b=@{label='Boundary';address=('a'*$n);latitude=33.6;longitude=73.05}
$r=Api POST '/api/profile/saved-locations' $b $t
Check "Address length $n" $(if($n -eq 300){201}else{400}) $r.Status
if($r.Status -eq 201){$savedLocation=$r.Data.savedLocationId;Check 'Address untruncated SQL' 300 (Read-RegistrationSql 'SELECT LEN(Address) N FROM dbo.SavedLocation WHERE SavedLocationId=@id' @{id=$savedLocation}).N}
}
foreach($field in 'origin','destination'){
foreach($n in 200,201){
$b=@{routeName='Boundary';origin='Start';destination='End';originLatitude=33.6;originLongitude=73.05;destinationLatitude=33.7;destinationLongitude=73.1;stopovers=@()}
$b[$field]='z'*$n;$r=Api POST '/api/profile/saved-routes' $b $t
Check "$field length $n" $(if($n -eq 200){201}else{400}) $r.Status
}
}
$smoke=(Read-RegistrationSql "SELECT PreferenceId FROM dbo.Preference WHERE PreferenceCode='JOURNEY_SMOKING_ALLOWED'").PreferenceId
$time=[DateTimeOffset]::UtcNow.AddHours(2)
$plan=@{origin='Start';destination='End';pickup=$point;dropOff=$end;departureWindowStart=$time.ToString('o');departureWindowEnd=$time.AddMinutes(30).ToString('o');requiredSeats=1;luggageBags=0;preferences=@(@{preferenceId=$smoke;booleanValue=$false})}
$p=Api POST '/api/rider/trip-plans' $plan $t
Check 'Trip planning independent of saved route' 201 $p.Status
Check 'Delete saved location' 204 (Api DELETE "/api/profile/saved-locations/$savedLocation" $null $t).Status
$routes=Api GET '/api/profile/saved-routes' $null $t
foreach($row in $routes.Data){$null=Api DELETE "/api/profile/saved-routes/$($row.savedRouteId)" $null $t}
Check 'Plan survives deletion of saved records' 200 (Api GET "/api/rider/trip-plans/$($p.Data.tripPlanId)" $null $t).Status
Check 'No seat generated for saved account' 0 (Read-RegistrationSql 'SELECT COUNT(*) N FROM dbo.RideSeat s JOIN dbo.RideShare r ON r.RideShareId=s.RideShareId WHERE r.DriverUserId=@id' @{id=$a.userId}).N
$rows=Import-Csv $out;$rows|Format-Table
if($rows.Status -contains 'FAIL'){exit 1}
