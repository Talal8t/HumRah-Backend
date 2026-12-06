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
$pickup=@{latitude=33.588326;longitude=73.044676}
$drop=@{latitude=33.648791;longitude=73.079895}
$route=Api POST '/api/routing/routes' @{pickup=$pickup;destination=$drop;includeAlternatives=$false} $dt
$tooManyStops = Api POST '/api/routing/routes' @{
    pickup=$pickup; destination=$drop; stopovers=@($pickup,$pickup,$pickup,$pickup,$pickup,$pickup)
} $dt
if ($tooManyStops.Status -ne 400) { throw "Public route stopover cap returned HTTP $($tooManyStops.Status)" }
'Public route with six planned stopovers: HTTP 400'
$geometry=@($route.Data.routes)[0].geometry.coordinates
if(!$geometry){throw 'Route fixture failed'}
$departure=[DateTimeOffset]::UtcNow.AddHours(2)
$ride=@{vehicleId=$vehicle;origin='Synthetic pickup';destination='Synthetic drop-off';pickup=$pickup;dropOff=$drop;requiredSeats=1;availableSeats=1;luggageCapacity=1;detourToleranceKm=3;departureTime=$departure.ToString('o');selectedRouteCoordinates=$geometry;preferences=$prefs;rideMode='Scheduled'}

# Har mode pair mein real OSRM aur persisted ride/trip plan use karo.
foreach ($driverMode in 'Instant','Scheduled') {
    $ride.rideMode = $driverMode
    $ride.departureTime = [DateTimeOffset]::UtcNow.AddMinutes(12).ToString('o')
    $published = Api POST '/api/driver/rides' $ride $dt
    if ($published.Status -ne 201) { throw "Publish ${driverMode}: HTTP $($published.Status), $($published.Data.message)" }
    $rideId = $published.Data.rideShareId
    $departure = [DateTimeOffset]$published.Data.departureTime
    foreach ($riderMode in 'Instant','Scheduled') {
        $plan = @{origin=$ride.origin;destination=$ride.destination;pickup=$pickup;dropOff=$drop;requiredSeats=1;luggageBags=0;tripMode=$riderMode;departureWindowStart=$departure.AddMinutes(-2).ToString('o');departureWindowEnd=$departure.AddMinutes(5).ToString('o');preferences=@()}
        $trip = Api POST '/api/rider/trip-plans' $plan $rt
        if ($trip.Status -ne 201) { throw "Trip $riderMode HTTP $($trip.Status), $($trip.Data.message)" }
        $planId = $trip.Data.tripPlanId
        $search = Api GET "/api/matching/rider/$planId/rides" $null $rt
        $match = @($search.Data.matches | Where-Object rideShareId -eq $rideId)
        if ($search.Status -ne 200 -or $match.Count -ne 1 -or !$match[0].fare) {
            throw "$driverMode/$riderMode HTTP $($search.Status), ride $rideId, plan $planId, considered $($search.Data.candidatesConsidered), matches $($match.Count), $($search.Data.message)"
        }
        "$driverMode/$riderMode identical route: HTTP 200, matching ride returned with fare"
    }
    $shared = $plan.Clone()
    $shared.pickup = @{latitude=33.588273;longitude=73.044548}
    $shared.dropOff = @{latitude=33.643334;longitude=73.077932}
    $trip = Api POST '/api/rider/trip-plans' $shared $rt
    if ($trip.Status -ne 201) { throw "Partial route plan HTTP $($trip.Status)" }
    $search = Api GET "/api/matching/rider/$($trip.Data.tripPlanId)/rides" $null $rt
    $sharedMatch = @($search.Data.matches | Where-Object rideShareId -eq $rideId)
    if ($search.Status -ne 200 -or $sharedMatch.Count -ne 1) {
        throw "Partial route search HTTP $($search.Status), considered $($search.Data.candidatesConsidered), matches $($sharedMatch.Count)"
    }
    "$driverMode partially shared route: HTTP 200, detour $($sharedMatch[0].totalDetourKm) km"
    $tooMany = $plan.Clone()
    $tooMany.requiredSeats = 2
    $trip = Api POST '/api/rider/trip-plans' $tooMany $rt
    if ($trip.Status -ne 201) { throw "Seat test plan HTTP $($trip.Status)" }
    $search = Api GET "/api/matching/rider/$($trip.Data.tripPlanId)/rides" $null $rt
    if ($search.Status -ne 200 -or ($search.Data.matches | Where-Object rideShareId -eq $rideId)) {
        throw 'Ride with insufficient seats matched'
    }
    "$driverMode insufficient seats: HTTP 200, ride excluded"
    $conflict = $plan.Clone()
    $conflict.preferences = @(@{preferenceId=$smoke;booleanValue=$true;allowCompromise=$false})
    $trip = Api POST '/api/rider/trip-plans' $conflict $rt
    if ($trip.Status -ne 201) { throw "Preference test plan HTTP $($trip.Status)" }
    $search = Api GET "/api/matching/rider/$($trip.Data.tripPlanId)/rides" $null $rt
    if ($search.Status -ne 200 -or ($search.Data.matches | Where-Object rideShareId -eq $rideId)) {
        throw 'Ride with incompatible strict preferences matched'
    }
    "$driverMode incompatible smoking preferences: HTTP 200, ride excluded"
    $cancel = Api PATCH "/api/driver/rides/$rideId/cancel" @{rowVersion=$match[0].rideRowVersion} $dt
    if ($cancel.Status -notin 200,204) { throw "Cancel fixture HTTP $($cancel.Status)" }
}

# Explicit expiry API se set karna, SQL fixtures manually change nahi karne.
$expired = $plan.Clone()
$expired.tripMode = 'Scheduled'
$expired.departureWindowStart = [DateTimeOffset]::UtcNow.AddMinutes(1).ToString('o')
$expired.departureWindowEnd = [DateTimeOffset]::UtcNow.AddMinutes(10).ToString('o')
$expiresAt = [DateTimeOffset]::UtcNow.AddSeconds(8)
$expired.expiresAt = $expiresAt.ToString('o')
$trip = Api POST '/api/rider/trip-plans' $expired $rt
if ($trip.Status -ne 201) { throw "Expiry fixture returned HTTP $($trip.Status), $($trip.Data.message)" }
while ([DateTimeOffset]::UtcNow -le $expiresAt) { Start-Sleep -Milliseconds 300 }
$search = Api GET "/api/matching/rider/$($trip.Data.tripPlanId)/rides" $null $rt
if ($search.Status -ne 409) { throw "Expired search returned HTTP $($search.Status)" }
'Expired trip plan: HTTP 409'
