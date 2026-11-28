param([switch]$IsolationVerified)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/Common.ps1"
. "$PSScriptRoot/Registration.Db.ps1"
. "$PSScriptRoot/Registration.Cases.ps1"
if(!$IsolationVerified){throw 'Isolation required'};Assert-RegistrationIsolation
foreach($source in 'Batch01-AccountManagement.ps1','Batch02-03-Verification.ps1'){
$tokens=$null;$errors=$null;$ast=[Management.Automation.Language.Parser]::ParseFile("$PSScriptRoot/$source",[ref]$tokens,[ref]$errors)
foreach($fn in $ast.FindAll({param($n)$n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -in 'BatchHttp','DriverFields','DriverSubmit'},$false)){. ([scriptblock]::Create($fn.Extent.Text))}
}
$png=[Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aVh8AAAAASUVORK5CYII=')
$files='CnicFront','CnicBack','IdentityPhoto','DrivingLicenseImage','VehicleRegistrationDocument','VehicleFrontPhoto','VehicleRearPhoto','VehicleSidePhoto'
function Api($M,$P,$B=$null,$T=''){Invoke-TestApi -Method $M -Path $P -Body $B -Token $T}
$out=Join-Path $PSScriptRoot ('../Reports/ModeStress-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')+'.csv')
function Check($Name,$Pass,$Actual){[pscustomobject]@{Scenario=$Name;Status=$(if($Pass){'PASS'}else{'FAIL'});Actual=$Actual}|Export-Csv $out -Append -NoTypeInformation}
for($i=0;$i -lt 1;$i++){
$a=(Test-SignupAttempt (New-RegistrationBody) 200).Reply.Data;$t=$a.accessToken
if(!$t){throw 'Fixture failed'}
$null=Api PUT '/api/profile/mode' @{mode='Driver'} $t
if((DriverSubmit (DriverFields ('QA'+[guid]::NewGuid().ToString('N').Substring(0,10))) $t) -ne 200){throw 'Verification fixture failed'}
$v=(Read-RegistrationSql 'SELECT VehicleId FROM dbo.Vehicle WHERE UserId=@u' @{u=$a.userId}).VehicleId
$smoke=(Read-RegistrationSql "SELECT PreferenceId FROM dbo.Preference WHERE PreferenceCode='JOURNEY_SMOKING_ALLOWED'").PreferenceId
$p=@{latitude=33.5973;longitude=73.0551};$q=@{latitude=33.6087;longitude=73.0699}
$route=Api POST '/api/routing/routes' @{pickup=$p;destination=$q;includeAlternatives=$false} $t
$body=@{vehicleId=$v;origin='Stress start';destination='Stress end';pickup=$p;dropOff=$q;departureTime=[DateTimeOffset]::UtcNow.AddMinutes(4).ToString('o');selectedRouteCoordinates=@($route.Data.routes)[0].geometry.coordinates;availableSeats=1;preferences=@(@{preferenceId=$smoke;booleanValue=$false})}
$ride=Api POST '/api/driver/rides' $body $t
$id=$ride.Data.rideShareId
Check 'Publication without any saved records' ($ride.Status -eq 201 -and (Read-RegistrationSql 'SELECT (SELECT COUNT(*) FROM dbo.SavedLocation WHERE UserId=@u)+(SELECT COUNT(*) FROM dbo.SavedRoute WHERE UserId=@u) N' @{u=$a.userId}).N -eq 0) $ride.Status
if(!$id){throw 'Publish fixture failed'}
$saved=Api POST '/api/profile/saved-locations' @{label='Independent';address='Synthetic';latitude=33.6;longitude=73.05} $t
$sr=Api POST '/api/profile/saved-routes' @{routeName='Independent';origin='Start';destination='End';originLatitude=33.6;originLongitude=73.05;destinationLatitude=33.7;destinationLongitude=73.1;stopovers=@()} $t
$dl=Api DELETE "/api/profile/saved-locations/$($saved.Data.savedLocationId)" $null $t
$dr=Api DELETE "/api/profile/saved-routes/$($sr.Data.savedRouteId)" $null $t
$read=Api GET "/api/driver/rides/$id" $null $t
Check 'Published ride survives saved record deletion' ($saved.Status -eq 201 -and $sr.Status -eq 201 -and $dl.Status -eq 204 -and $dr.Status -eq 204 -and $read.Status -eq 200 -and $read.Data.rideStatus -eq 'Scheduled') $read.Status
$race=@(BatchHttp @(@{Method='POST';Path="/api/rides/$id/lifecycle/start";Token=$t;Body=$null},@{Method='PUT';Path='/api/profile/mode';Token=$t;Body='{"mode":"Rider"}'}))
$state=Read-RegistrationSql 'SELECT r.RideStatus,u.CurrentMode FROM dbo.RideShare r JOIN dbo.[User] u ON u.UserId=r.DriverUserId WHERE r.RideShareId=@id' @{id=$id}
$expected=if($race[1] -eq 204){'Rider'}else{'Driver'}
Check "Mode/start stress $i" ($race[0] -eq 200 -and $race[1] -in 204,409 -and $state.RideStatus -eq 'InProgress' -and $state.CurrentMode -eq $expected) ($race -join ',')
$opposite=if($state.CurrentMode -eq 'Rider'){'Driver'}else{'Rider'}
Check 'Active participation prevents opposite mode' ((Api PUT '/api/profile/mode' @{mode=$opposite} $t).Status -eq 409) 'Expected 409'
$null=Api POST "/api/rides/$id/lifecycle/complete" $null $t
}
Import-Csv $out|Format-Table

