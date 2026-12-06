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
$ride=@{vehicleId=$vehicle;origin='Synthetic pickup';destination='Synthetic drop-off';pickup=$pickup;dropOff=$drop;requiredSeats=1;availableSeats=1;luggageCapacity=1;departureTime=$departure.ToString('o');selectedRouteCoordinates=$geometry;preferences=$prefs;rideMode='Scheduled'}
function Expect($label,$expected,$reply,$reason=''){
    if($reply.Status -ne $expected -or ($reason -and $reply.Data.message -notlike "*$reason*")){throw "$label expected $expected, got $($reply.Status): $($reply.Data.message)"}
    "PASS: $label"
}
$limits=Api GET '/api/routing/limits' $null $dt
Expect 'Authenticated limits with configured defaults' 200 $limits
if($limits.Data.defaultDriverDetourKm -ne 3 -or $limits.Data.maximumDriverDetourKm -ne 10 -or $limits.Data.riderLocationFlexibilityMeters -ne 500){throw 'Unexpected configured defaults'}
$near=@{latitude=33.603;longitude=73.0625}
$far=@{latitude=33.70;longitude=73.10}
$accepted=Api POST '/api/routing/routes' @{pickup=$pickup;destination=$drop;stopovers=@($near)} $dt
Expect 'Nearby stop preview' 200 $accepted
Expect 'Far stop preview' 400 (Api POST '/api/routing/routes' @{pickup=$pickup;destination=$drop;stopovers=@($far)} $dt) 'original route'
$ride.stopovers=@(@{locationName='Nearby';location=$near})
$ride.selectedRouteCoordinates=@($accepted.Data.routes)[0].geometry.coordinates
$invalid=$ride.Clone();$invalid.detourToleranceKm=11
Expect 'Driver detour outside configured range' 400 (Api POST '/api/driver/rides' $invalid $dt) 'between 0 and 10 km'
$badStop=$ride.Clone();$badStop.stopovers=@(@{locationName='Far';location=$far})
Expect 'Publish rejects far stop' 400 (Api POST '/api/driver/rides' $badStop $dt) 'original route'
$wrongGeometry=$ride.Clone();$wrongGeometry.selectedRouteCoordinates=$geometry
Expect 'Publish rejects geometry that differs from planned route' 409 (Api POST '/api/driver/rides' $wrongGeometry $dt) 'Selected route has changed'
$published=Api POST '/api/driver/rides' $ride $dt
Expect 'Publish validates selected preview with a nearby stop' 201 $published
if($published.Data.detourToleranceKm -ne 3){throw 'Default detour not persisted'}
$badStop.rowVersion=$published.Data.rowVersion
$edit="/api/driver/rides/$($published.Data.rideShareId)"
Expect 'Update rejects far stop' 400 (Api PUT $edit $badStop $dt) 'original route'
$ride.rowVersion=$published.Data.rowVersion
Expect 'Update accepts the same valid planned stop and geometry' 200 (Api PUT $edit $ride $dt)
