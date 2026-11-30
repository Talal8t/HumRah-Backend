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
$d=Account; $r=Account
$dt=$d.token; $rt=$r.token
if((Mode $dt 'Driver').Status -ne 204){throw 'Driver mode fixture failed'}
$fields=DriverFields ('QA'+[guid]::NewGuid().ToString('N').Substring(0,10))
if((DriverSubmit $fields $dt) -ne 200){throw 'Driver verification fixture failed'}
$vehicle=(Read-RegistrationSql 'SELECT VehicleId FROM dbo.Vehicle WHERE UserId=@id AND IsVerified=1' @{id=$d.id}).VehicleId
if(!$vehicle){throw 'Verified vehicle fixture failed'}
$smoke=(Read-RegistrationSql "SELECT PreferenceId FROM dbo.Preference WHERE PreferenceCode='JOURNEY_SMOKING_ALLOWED'").PreferenceId
$prefs=@(@{preferenceId=$smoke;booleanValue=$false;allowCompromise=$false})
$pickup=@{latitude=33.5973;longitude=73.0551}
$drop=@{latitude=33.6087;longitude=73.0699}
$route=Api POST '/api/routing/routes' @{pickup=$pickup;destination=$drop;includeAlternatives=$false} $dt
$geometry=@($route.Data.routes)[0].geometry.coordinates
if(!$geometry){throw 'Route fixture failed'}
$departure=[DateTimeOffset]::UtcNow.AddHours(2)
$ride=@{vehicleId=$vehicle;origin='Synthetic pickup';destination='Synthetic drop-off';pickup=$pickup;dropOff=$drop;requiredSeats=1;availableSeats=1;luggageCapacity=1;detourToleranceKm=2;departureTime=$departure.ToString('o');selectedRouteCoordinates=$geometry;preferences=$prefs;rideMode='Scheduled'}
$published=Api POST '/api/driver/rides' $ride $dt
if($published.Status -ne 201){throw ('Luggage ride publish: '+$published.Status)}
$id=$published.Data.rideShareId
if(!$id){throw 'Scheduled publish failed'}
$plan=@{origin=$ride.origin;destination=$ride.destination;pickup=$pickup;dropOff=$drop;requiredSeats=1;luggageBags=0;tripMode='Scheduled';departureWindowStart=$departure.AddMinutes(-1).ToString('o');departureWindowEnd=$departure.AddMinutes(30).ToString('o');preferences=$prefs}
$trip=Api POST '/api/rider/trip-plans' $plan $rt
if($trip.Status -ne 201){throw ('Luggage plan create: '+$trip.Status)}
$tid=$trip.Data.tripPlanId
$matches=Api GET "/api/matching/rider/$tid/rides" $null $rt
if($matches.Status -ne 200 -or !($matches.Data.matches | Where-Object rideShareId -eq $id)){throw 'Persisted luggage fixture is not eligible'}
@{RideId=[int]$id;TripPlanId=[int]$tid}|ConvertTo-Json|Set-Content "$PSScriptRoot/../.local/final-luggage-fixture.json"
'PASS: persisted future ride and active plan matched in the isolated API'
