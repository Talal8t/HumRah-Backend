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
$tooHigh=$ride.Clone();$tooHigh.detourToleranceKm=11
$limitResult=Api POST '/api/driver/rides' $tooHigh $dt
if($limitResult.Status -ne 400){throw 'Driver detour cap was not enforced'}
"Driver detour above server limit: HTTP $($limitResult.Status), $($limitResult.Data.message)"
$published=Api POST '/api/driver/rides' $ride $dt
if($published.Status -ne 201){throw ('Synthetic ride publish returned '+$published.Status)}
$id=$published.Data.rideShareId
$plan=@{origin=$ride.origin;destination=$ride.destination;pickup=$pickup;dropOff=$drop;requiredSeats=1;luggageBags=0;tripMode='Scheduled';departureWindowStart=$departure.AddMinutes(-1).ToString('o');departureWindowEnd=$departure.AddMinutes(30).ToString('o');preferences=$prefs;riderLocationFlexibilityMeters=500}
$zero=$plan.Clone();$zero.pickup=@{latitude=33.5975;longitude=73.0551};$zero.riderLocationFlexibilityMeters=0
$zp=Api POST '/api/rider/trip-plans' $zero $rt
if($zp.Status -ne 201){throw ('Zero plan create returned '+$zp.Status)}
$zs=Api GET "/api/matching/rider/$($zp.Data.tripPlanId)/rides" $null $rt
if($zs.Status -ne 200 -or ($zs.Data.matches|Where-Object rideShareId -eq $id)){throw 'Expected no selected ride for off-route zero flexibility'}
'Off-route rider with explicit zero: HTTP 200, selected ride excluded'
# Same pickup location ke saath flexibility compare karo
$flexible = $zero.Clone()

$flexible.riderLocationFlexibilityMeters = 500

$trip = Api POST '/api/rider/trip-plans' $flexible $rt
if($trip.Status -ne 201){throw ('Flexible plan create returned '+$trip.Status)}
$tid=$trip.Data.tripPlanId
$matches=Api GET "/api/matching/rider/$tid/rides" $null $rt
$match=@($matches.Data.matches|Where-Object rideShareId -eq $id)[0]
if($matches.Status -ne 200 -or !$match.fare -or $match.totalDetourKm -gt 2){throw 'Flexible rider match or bounded fare preview unavailable'}
"500 m rider match: HTTP $($matches.Status), detour $($match.totalDetourKm) km, estimate $($match.fare.estimatedAmount), cap $($match.fare.maximumAmount)"
$agreement=@{};foreach($p in $match.preferenceAgreement.PSObject.Properties){$agreement[$p.Name]=$p.Value}
$request=Api POST '/api/ride-requests' @{rideShareId=$id;tripPlanId=$tid;rideRowVersion=$match.rideRowVersion;acceptedPreferenceAgreement=$agreement;maximumAcceptedAmount=$match.fare.maximumAmount} $rt
if($request.Status -ne 201){throw ('Request returned '+$request.Status)}
$req=$request.Data.requestId
"Create request: HTTP $($request.Status)"
$quote=Api GET "/api/ride-requests/$req/preview" $null $dt
if($quote.Status -ne 200){throw ('Quote preview returned '+$quote.Status)}
"Driver fare preview: HTTP $($quote.Status)"
$book=Api POST "/api/bookings/requests/$req/accept" @{rideRowVersion=$match.rideRowVersion;acceptedPreferenceAgreement=$agreement} $dt
if($book.Status -ne 200 -or !$book.Data.bookingId){throw ('Acceptance returned '+$book.Status)}
$state=Read-RegistrationSql 'SELECT CalculationStatus,LockedAmount,MaximumAcceptedAmount FROM dbo.RideCostCalculation WHERE RequestId=@id' @{id=$req}
if($state.CalculationStatus -ne 'Locked' -or $null -eq $state.LockedAmount -or $state.LockedAmount -gt $state.MaximumAcceptedAmount){throw 'Locked fare invariant failed'}
"Accept booking: HTTP $($book.Status), locked fare $($state.LockedAmount), accepted cap $($state.MaximumAcceptedAmount)"
$after=Api GET "/api/bookings/$($book.Data.bookingId)" $null $rt
if($after.Status -ne 200){throw 'Rider cannot retrieve booking'}
'Rider booking read: HTTP 200'
