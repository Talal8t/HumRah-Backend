param([switch]$IsolationVerified)
$ErrorActionPreference='Stop'
if(!$IsolationVerified -or (git -C "$PSScriptRoot/../.." branch --show-current) -ne 'main'){throw 'Verified Testing on main required.'}
. "$PSScriptRoot/Common.ps1"
. "$PSScriptRoot/Registration.Db.ps1"
. "$PSScriptRoot/Registration.Cases.ps1"
Assert-RegistrationIsolation
# Batch 02 ki existing synthetic multipart helpers reuse karna.
$tokens=$null;$errors=$null
$ast=[Management.Automation.Language.Parser]::ParseFile("$PSScriptRoot/Batch02-03-Verification.ps1",[ref]$tokens,[ref]$errors)
foreach($fn in $ast.FindAll({param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -in 'Fixture','DriverFields','DriverSubmit'},$false)){
    . ([scriptblock]::Create($fn.Extent.Text))
}
$png=[Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aVh8AAAAASUVORK5CYII=')
$files='CnicFront','CnicBack','IdentityPhoto','DrivingLicenseImage','VehicleRegistrationDocument','VehicleFrontPhoto','VehicleRearPhoto','VehicleSidePhoto'
function Api($M,$P,$B=$null,$T=''){Invoke-TestApi -Method $M -Path $P -Body $B -Token $T}
function Mode($T,$Value){Api PUT '/api/profile/mode' @{mode=$Value} $T}
function Account{
    $body=New-RegistrationBody
    $result=Test-SignupAttempt $body 200
    if(!$result.OK){throw 'Signup fixture failed'}
    @{id=$result.Reply.Data.userId;token=$result.Reply.Data.accessToken;body=$body}
}
$d=Account; $otherDriver=Account
$dt=$d.token
if((Mode $dt 'Driver').Status -ne 204){throw 'Driver mode fixture failed'}
$fields=DriverFields ('QA'+[guid]::NewGuid().ToString('N').Substring(0,10))
if((DriverSubmit $fields $dt) -ne 200){throw 'Driver verification fixture failed'}
$vehicle=(Read-RegistrationSql 'SELECT VehicleId FROM dbo.Vehicle WHERE UserId=@id AND IsVerified=1' @{id=$d.id}).VehicleId
if(!$vehicle){throw 'Verified vehicle fixture failed'}
if((Mode $otherDriver.token 'Driver').Status -ne 204){throw 'Other driver mode fixture failed'}
$otherFields=DriverFields ('QA'+[guid]::NewGuid().ToString('N').Substring(0,10))
if((DriverSubmit $otherFields $otherDriver.token) -ne 200){throw 'Other vehicle fixture failed'}
$foreignVehicle=(Read-RegistrationSql 'SELECT VehicleId FROM dbo.Vehicle WHERE UserId=@id AND IsVerified=1' @{id=$otherDriver.id}).VehicleId
if(!$foreignVehicle){throw 'Foreign verified vehicle fixture failed'}
$smoke=(Read-RegistrationSql "SELECT PreferenceId FROM dbo.Preference WHERE PreferenceCode='JOURNEY_SMOKING_ALLOWED'").PreferenceId
$prefs=@(@{preferenceId=$smoke;booleanValue=$false;allowCompromise=$false})
$pickup=@{latitude=33.5973;longitude=73.0551}
$drop=@{latitude=33.6087;longitude=73.0699}
$route=Api POST '/api/routing/routes' @{pickup=$pickup;destination=$drop;includeAlternatives=$false} $dt
$geometry=@($route.Data.routes)[0].geometry.coordinates
if(!$geometry){throw 'Route fixture failed'}
$departure=[DateTimeOffset]::UtcNow.AddHours(2)
$ride=@{vehicleId=$vehicle;origin='Synthetic pickup';destination='Synthetic drop-off';pickup=$pickup;dropOff=$drop;requiredSeats=1;availableSeats=1;luggageCapacity=1;detourToleranceKm=2;departureTime=$departure.ToString('o');selectedRouteCoordinates=$geometry;preferences=$prefs;rideMode='Scheduled'}
$otherPreference = (Read-RegistrationSql "SELECT TOP (1) PreferenceId FROM dbo.Preference WHERE ValueType='Boolean' AND CreatedByUserId IS NULL AND PreferenceCode IN ('DRIVER_MUSIC_ALLOWED','DRIVER_PETS_ALLOWED') ORDER BY PreferenceId").PreferenceId
if(!$otherPreference){throw 'A second Boolean preference is required'}
$extra=@{preferenceId=$otherPreference;booleanValue=$false;allowCompromise=$false}
$ride.preferences=@($extra,$prefs[0])
$out=Join-Path $PSScriptRoot ('../Reports/DriverRideValidation-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')+'.csv')
function Check($name,$expected,$response,$message=''){
    $ok=$response.Status -eq $expected -and (!$message -or $response.Data.message -eq $message)
    [pscustomobject]@{Scenario=$name;Expected=$expected;Actual=$response.Status;Passed=$ok;Message=$response.Data.message}|Export-Csv $out -Append -NoTypeInformation
    if(!$ok){throw "Failed: $name (HTTP $($response.Status))"}
    "PASS: $name"
}
$empty=$ride.Clone();$empty.preferences=@()
Check 'Publish rejects empty preferences' 400 (Api POST '/api/driver/rides' $empty $dt) 'Smoking preference is required.'
$missing=$ride.Clone();$missing.preferences=@($extra)
Check 'Publish rejects preferences without smoking' 400 (Api POST '/api/driver/rides' $missing $dt) 'Smoking preference is required.'
$unknown=$ride.Clone();$unknown.vehicleId=$foreignVehicle
Check 'Publish rejects a verified vehicle owned by another driver' 404 (Api POST '/api/driver/rides' $unknown $dt) 'Vehicle not found.'
$car=Api GET "/api/driver/vehicles/$vehicle" $null $dt
Check 'Read vehicle version' 200 $car
Check 'Deactivate fresh vehicle' 200 (Api POST "/api/driver/vehicles/$vehicle/deactivate" @{rowVersion=$car.Data.rowVersion} $dt)
Check 'Publish rejects driver after only vehicle is deactivated' 403 (Api POST '/api/driver/rides' $ride $dt) 'Driver is not eligible to publish rides.'
$car=Api GET "/api/driver/vehicles/$vehicle" $null $dt
Check 'Reactivate fresh vehicle' 200 (Api POST "/api/driver/vehicles/$vehicle/reactivate" @{rowVersion=$car.Data.rowVersion} $dt)
$published=Api POST '/api/driver/rides' $ride $dt
Check 'Publish accepts smoking preference last' 201 $published
$id=$published.Data.rideShareId
$path="/api/driver/rides/$id"
foreach($payload in @($empty,$missing,$unknown,$ride)){
    $payload.rowVersion=$published.Data.rowVersion
}
Check 'Update rejects empty preferences' 400 (Api PUT $path $empty $dt) 'Smoking preference is required.'
Check 'Update rejects preferences without smoking' 400 (Api PUT $path $missing $dt) 'Smoking preference is required.'
Check 'Update rejects a verified vehicle owned by another driver' 404 (Api PUT $path $unknown $dt) 'Vehicle not found.'
Check 'Update accepts smoking preference last' 200 (Api PUT $path $ride $dt)
"Evidence: $out"
