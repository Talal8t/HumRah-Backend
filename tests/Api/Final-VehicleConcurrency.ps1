param([switch]$IsolationVerified, [string]$FixtureName = "final-vehicle-fixture.dpapi")
$ErrorActionPreference='Stop';. "$PSScriptRoot/Common.ps1";. "$PSScriptRoot/Registration.Db.ps1"
if(!$IsolationVerified){throw 'Isolation required'};Assert-RegistrationIsolation
$sec=ConvertTo-SecureString ((Get-Content -Raw "$PSScriptRoot/../.local/$FixtureName").Trim());$f=([PSCredential]::new('fixture',$sec).GetNetworkCredential().Password)|ConvertFrom-Json
function Api($m,$p,$b=$null,$t=$f.user.accessToken){Invoke-TestApi -Method $m -Path $p -Body $b -Token $t}
$login=Api POST '/api/auth/login' @{identifier=$f.body.emailAddress;password=$f.body.password};$f.user=$login.Data
$tokens=$null;$errors=$null;$ast=[Management.Automation.Language.Parser]::ParseFile("$PSScriptRoot/Batch01-AccountManagement.ps1",[ref]$tokens,[ref]$errors);$fn=$ast.Find({param($n)$n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq 'BatchHttp'},$false);. ([scriptblock]::Create($fn.Extent.Text))
$out="$PSScriptRoot/../Reports/FinalVehicleConcurrency-$([DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')).csv"
function Check($n,$e,$a,[bool]$proof=$true){[pscustomobject]@{Scenario=$n;Expected=$e;Actual=$a;Status=$(if("$e" -eq "$a" -and $proof){'PASS'}else{'FAIL'})}|Export-Csv $out -Append -NoTypeInformation}
function State($id,$action){$v=(Api GET "/api/driver/vehicles/$id").Data;Api POST "/api/driver/vehicles/$id/$action" @{rowVersion=$v.rowVersion}}
$jobs=foreach($id in $f.carId,$f.bikeId){$v=(Api GET "/api/driver/vehicles/$id").Data;@{Method='POST';Path="/api/driver/vehicles/$id/remove";Token=$f.user.accessToken;Body=(@{rowVersion=$v.rowVersion}|ConvertTo-Json -Compress)}}
Check 'Concurrent removal of last two verified vehicles' '200,200' ((BatchHttp $jobs|Sort-Object)-join ',')
Check 'Concurrent removal recalculates driver once consistently' $false (Read-RegistrationSql 'SELECT DriverVerified FROM dbo.[User] WHERE UserId=@u' @{u=$f.user.userId}).DriverVerified
Check 'Rider functionality survives removal' 200 (Api GET '/api/profile/rider/activity').Status
Check 'Reactivate car safely restores eligibility' 200 (State $f.carId 'reactivate').Status ((Read-RegistrationSql 'SELECT DriverVerified FROM dbo.[User] WHERE UserId=@u' @{u=$f.user.userId}).DriverVerified)
$pickup=@{latitude=33.5973;longitude=73.0551};$drop=@{latitude=33.6087;longitude=73.0699}
$route=Api POST '/api/routing/routes' @{pickup=$pickup;destination=$drop;includeAlternatives=$false}
$smoke=(Read-RegistrationSql "SELECT PreferenceId FROM dbo.Preference WHERE PreferenceCode='JOURNEY_SMOKING_ALLOWED'").PreferenceId
$ride=@{vehicleId=$f.carId;origin='Final concurrency';destination='Final concurrency end';pickup=$pickup;dropOff=$drop;departureTime=[DateTimeOffset]::UtcNow.AddMinutes(4).ToString('o');selectedRouteCoordinates=@($route.Data.routes)[0].geometry.coordinates;availableSeats=1;preferences=@(@{preferenceId=$smoke;booleanValue=$false})}
$v=(Api GET "/api/driver/vehicles/$($f.carId)").Data
$jobs=@(@{Method='POST';Path='/api/driver/rides';Token=$f.user.accessToken;Body=($ride|ConvertTo-Json -Depth 20 -Compress)},@{Method='POST';Path="/api/driver/vehicles/$($f.carId)/deactivate";Token=$f.user.accessToken;Body=(@{rowVersion=$v.rowVersion}|ConvertTo-Json -Compress)})
$codes=@(BatchHttp $jobs);$state=Read-RegistrationSql "SELECT (SELECT IsActive FROM dbo.Vehicle WHERE VehicleId=@v) Active,(SELECT COUNT(*) FROM dbo.RideShare WHERE VehicleId=@v AND RideStatus NOT IN('Completed','Cancelled')) Unfinished" @{v=$f.carId}
Check 'Publication and deactivation serialize safely' $true (($codes[0] -eq 201 -and $codes[1] -eq 409 -and $state.Active -and $state.Unfinished -eq 1) -or ($codes[1] -eq 200 -and $codes[0] -in 403,409 -and !$state.Active -and $state.Unfinished -eq 0))
if(!$state.Active){$null=State $f.carId 'reactivate';$published=Api POST '/api/driver/rides' $ride;if($published.Status -ne 201){throw 'Follow-up ride creation failed'};$id=$published.Data.rideShareId}else{$id=(Read-RegistrationSql "SELECT TOP(1) RideShareId FROM dbo.RideShare WHERE VehicleId=@v AND RideStatus='Scheduled' ORDER BY RideShareId DESC" @{v=$f.carId}).RideShareId}
$v=(Api GET "/api/driver/vehicles/$($f.carId)").Data
$jobs=@(@{Method='POST';Path="/api/rides/$id/lifecycle/start";Token=$f.user.accessToken;Body=$null},@{Method='POST';Path="/api/driver/vehicles/$($f.carId)/remove";Token=$f.user.accessToken;Body=(@{rowVersion=$v.rowVersion}|ConvertTo-Json -Compress)})
Check 'Journey start versus vehicle removal preserves commitment' '200,409' ((BatchHttp $jobs)-join ',')
Check 'Completed original journey history preserved' $true ((Read-RegistrationSql 'SELECT COUNT(*) N FROM dbo.RideShare WHERE RideShareId=@r AND VehicleId=@v' @{r=$id;v=$f.carId}).N -eq 1)
Check 'Finish actual synthetic journey' 200 (Api POST "/api/rides/$id/lifecycle/complete").Status
Check 'Vehicle usable after completed historical ride' 200 (State $f.carId 'deactivate').Status
Check 'Reactivation preserves historical ride' 200 (State $f.carId 'reactivate').Status ((Read-RegistrationSql "SELECT COUNT(*) N FROM dbo.RideShare WHERE RideShareId=@r AND RideStatus='Completed'" @{r=$id}).N -eq 1)
$f|ConvertTo-Json -Depth 15 -Compress|ConvertTo-SecureString -AsPlainText -Force|ConvertFrom-SecureString|Set-Content "$PSScriptRoot/../.local/$FixtureName"
$rows=Import-Csv $out;$rows|Group-Object Status|Select-Object Name,Count;$rows|Where-Object Status -eq 'FAIL'|Format-Table;if($rows.Status -contains 'FAIL'){exit 1}
