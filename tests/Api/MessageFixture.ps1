param([switch]$IsolationVerified,[switch]$RefreshTokens)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/Common.ps1"
. "$PSScriptRoot/Registration.Db.ps1"
. "$PSScriptRoot/Registration.Cases.ps1"
if(!$IsolationVerified -or (git -C "$PSScriptRoot/../.." branch --show-current) -ne 'main'){throw 'Isolated main required'}
Assert-RegistrationIsolation
$target="$PSScriptRoot/../.local/message-fixture.dpapi"
function Api($m,$p,$b=$null,$t=''){Invoke-TestApi -Method $m -Path $p -Body $b -Token $t}
function SaveFixture($data){$data|ConvertTo-Json -Depth 15 -Compress|ConvertTo-SecureString -AsPlainText -Force|ConvertFrom-SecureString|Set-Content $target}
if($RefreshTokens){
 $s=ConvertTo-SecureString ((Get-Content -Raw $target).Trim());$f=([PSCredential]::new('fixture',$s).GetNetworkCredential().Password)|ConvertFrom-Json
 foreach($a in $f.accounts){$r=Api POST '/api/auth/login' @{identifier=$a.email;password=$a.password};if($r.Status -ne 200){throw 'Synthetic fixture reauthentication failed'};$f.($a.role+'Token')=$r.Data.accessToken}
 SaveFixture $f;'PASS fixture tokens refreshed without logging credentials';return
}
if(Test-Path $target){throw 'Existing message fixture must be reused, not overwritten'}
foreach($source in 'Batch05-ModeAndBooking.ps1','Batch02-03-Verification.ps1'){
 $tokens=$null;$errors=$null;$ast=[Management.Automation.Language.Parser]::ParseFile("$PSScriptRoot/$source",[ref]$tokens,[ref]$errors)
 foreach($fn in $ast.FindAll({param($n)$n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -in 'Account','FindMatch','NewRequest','Accept','DriverFields','DriverSubmit'},$false)){. ([scriptblock]::Create($fn.Extent.Text))}
}
$png=[Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aVh8AAAAASUVORK5CYII=')
$files='CnicFront','CnicBack','IdentityPhoto','DrivingLicenseImage','VehicleRegistrationDocument','VehicleFrontPhoto','VehicleRearPhoto','VehicleSidePhoto'
$d=Account;$r=Account;$x=Account;$s=Account
# Setup fail bhi ho toh synthetic account recovery data private checkpoint mein rahe.
@{accounts=@(@{role='driver';email=$d.body.emailAddress;password=$d.body.password},@{role='rider';email=$r.body.emailAddress;password=$r.body.password},@{role='outsider';email=$x.body.emailAddress;password=$x.body.password},@{role='secondary';email=$s.body.emailAddress;password=$s.body.password})}|ConvertTo-Json -Depth 8|ConvertTo-SecureString -AsPlainText -Force|ConvertFrom-SecureString|Set-Content "$PSScriptRoot/../.local/message-fixture-setup.dpapi"
if((Api PUT '/api/profile/mode' @{mode='Driver'} $d.token).Status -ne 204){throw 'Driver mode fixture failed'}
if((DriverSubmit (DriverFields ('QA'+[guid]::NewGuid().ToString('N').Substring(0,10))) $d.token) -ne 200){throw 'Synthetic driver verification failed'}
$smoke=(Read-RegistrationSql "SELECT PreferenceId FROM dbo.Preference WHERE PreferenceCode='JOURNEY_SMOKING_ALLOWED'").PreferenceId
$prefs=@(@{preferenceId=$smoke;booleanValue=$false;allowCompromise=$false})
$vehicle=(Read-RegistrationSql 'SELECT VehicleId FROM dbo.Vehicle WHERE UserId=@u AND IsVerified=1' @{u=$d.id}).VehicleId
$pickup=@{latitude=33.5973;longitude=73.0551};$drop=@{latitude=33.6087;longitude=73.0699}
$route=Api POST '/api/routing/routes' @{pickup=$pickup;destination=$drop;includeAlternatives=$false} $d.token
$geometry=@($route.Data.routes)[0].geometry.coordinates;if(!$geometry){throw 'Real OSRM fixture failed'}
$bookings=@();$offset=4
foreach($rider in $r,$s){
 $departure=[DateTimeOffset]::UtcNow.AddMinutes($offset);$offset+=30
 $ride=@{vehicleId=$vehicle;origin='Synthetic message pickup';destination='Synthetic message drop-off';pickup=$pickup;dropOff=$drop;availableSeats=1;luggageCapacity=1;detourToleranceKm=2;departureTime=$departure.ToString('o');selectedRouteCoordinates=$geometry;preferences=$prefs;rideMode='Scheduled'}
 $publish=Api POST '/api/driver/rides' $ride $d.token;if($publish.Status -ne 201){throw "Ride fixture publish HTTP $($publish.Status)"};$rideId=$publish.Data.rideShareId
 $plan=@{origin=$ride.origin;destination=$ride.destination;pickup=$pickup;dropOff=$drop;requiredSeats=1;luggageBags=0;tripMode='Scheduled';departureWindowStart=$departure.AddMinutes(-1).ToString('o');departureWindowEnd=$departure.AddMinutes(30).ToString('o');preferences=$prefs}
 $trip=Api POST '/api/rider/trip-plans' $plan $rider.token;if($trip.Status -ne 201){throw 'Trip fixture failed'}
 $match=FindMatch $trip.Data.tripPlanId $rideId $rider.token;if(!$match){throw 'No real fixture match'}
 $request=NewRequest $match $trip.Data.tripPlanId $rider.token;if($request.Status -ne 201){throw 'Request fixture failed'}
 $booking=Accept $match $request.Data.requestId $d.token;if($booking.Status -ne 200){throw "Booking fixture HTTP $($booking.Status)"}
 $bookings+=@{rideId=$rideId;bookingId=$booking.Data.bookingId}
}
$f=@{rideId=$bookings[0].rideId;bookingId=$bookings[0].bookingId;otherRideId=$bookings[1].rideId;otherBookingId=$bookings[1].bookingId;driverUserId=$d.id;riderUserId=$r.id;outsiderUserId=$x.id;secondaryUserId=$s.id;driverToken=$d.token;riderToken=$r.token;outsiderToken=$x.token;secondaryToken=$s.token;accounts=@()}
foreach($pair in @(@{role='driver';a=$d},@{role='rider';a=$r},@{role='outsider';a=$x},@{role='secondary';a=$s})){$f.accounts+=@{role=$pair.role;email=$pair.a.body.emailAddress;password=$pair.a.body.password}}
SaveFixture $f
@{RideId=$f.rideId;BookingId=$f.bookingId;DriverUserId=$f.driverUserId;RiderUserId=$f.riderUserId}|ConvertTo-Json|Set-Content "$PSScriptRoot/../.local/message-provider-fixture.json"
# Legacy row legitimate text-only API se banti hai; koi SQL backfill/update nahi.
$legacy=Api POST "/api/messages/rides/$($f.rideId)/bookings/$($f.bookingId)" @{messageText='Synthetic legacy message before UUID activation'} $d.token
if($legacy.Status -ne 200){throw 'Legacy API message failed'}
$legacy.Data.messageId|Set-Content "$PSScriptRoot/../.local/message-legacy-id.txt"
'PASS two API-created confirmed bookings and one legacy message; fixtures retained privately'


