param([switch]$IsolationVerified,[ValidateRange(4,120)][int]$DepartureMinutes=4)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/Common.ps1";. "$PSScriptRoot/Registration.Db.ps1"
if(!$IsolationVerified){throw 'Isolation required'};Assert-RegistrationIsolation
$target="$PSScriptRoot/../.local/message-fixture.dpapi"
$secure=ConvertTo-SecureString ((Get-Content -Raw $target).Trim());$f=([PSCredential]::new('fixture',$secure).GetNetworkCredential().Password)|ConvertFrom-Json
function Api($m,$p,$b=$null,$t=$f.driverToken){Invoke-TestApi -Method $m -Path $p -Body $b -Token $t}
$tokens=$null;$errors=$null;$ast=[Management.Automation.Language.Parser]::ParseFile("$PSScriptRoot/Batch05-ModeAndBooking.ps1",[ref]$tokens,[ref]$errors)
foreach($fn in $ast.FindAll({param($n)$n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -in 'FindMatch','NewRequest','Accept'},$false)){. ([scriptblock]::Create($fn.Extent.Text))}
$vehicle=(Read-RegistrationSql 'SELECT VehicleId FROM dbo.Vehicle WHERE UserId=@u AND IsVerified=1' @{u=$f.driverUserId}).VehicleId
$smoke=(Read-RegistrationSql "SELECT PreferenceId FROM dbo.Preference WHERE PreferenceCode='JOURNEY_SMOKING_ALLOWED'").PreferenceId
$prefs=@(@{preferenceId=$smoke;booleanValue=$false;allowCompromise=$false})
$pickup=@{latitude=33.5973;longitude=73.0551};$drop=@{latitude=33.6087;longitude=73.0699}
$route=Api POST '/api/routing/routes' @{pickup=$pickup;destination=$drop;includeAlternatives=$false}
$geometry=@($route.Data.routes)[0].geometry.coordinates;if(!$geometry){throw 'Real route unavailable'}
$departure=[DateTimeOffset]::UtcNow.AddMinutes($DepartureMinutes)
$ride=@{vehicleId=$vehicle;origin='Synthetic messaging regression';destination='Synthetic messaging regression end';pickup=$pickup;dropOff=$drop;availableSeats=1;luggageCapacity=1;detourToleranceKm=2;departureTime=$departure.ToString('o');selectedRouteCoordinates=$geometry;preferences=$prefs;rideMode='Scheduled'}
$pub=Api POST '/api/driver/rides' $ride;if($pub.Status -ne 201){throw "Publish HTTP $($pub.Status)"};$rid=$pub.Data.rideShareId
$plan=@{origin=$ride.origin;destination=$ride.destination;pickup=$pickup;dropOff=$drop;requiredSeats=1;luggageBags=0;tripMode='Scheduled';departureWindowStart=$departure.AddMinutes(-1).ToString('o');departureWindowEnd=$departure.AddMinutes(30).ToString('o');preferences=$prefs}
$trip=Api POST '/api/rider/trip-plans' $plan $f.riderToken;$match=FindMatch $trip.Data.tripPlanId $rid $f.riderToken;if(!$match){throw 'Regression match unavailable'}
$request=NewRequest $match $trip.Data.tripPlanId $f.riderToken;$booking=Accept $match $request.Data.requestId $f.driverToken;if($booking.Status -ne 200){throw "Acceptance HTTP $($booking.Status)"}
Copy-Item -LiteralPath $target -Destination "$PSScriptRoot/../.local/message-fixture-before-renew-$([DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')).dpapi"
Copy-Item -LiteralPath "$PSScriptRoot/../.local/message-restart-receipt.json" -Destination "$PSScriptRoot/../.local/message-restart-receipt-before-renew-$([DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')).json"
$f.rideId=$rid;$f.bookingId=$booking.Data.bookingId
$f|ConvertTo-Json -Depth 15 -Compress|ConvertTo-SecureString -AsPlainText -Force|ConvertFrom-SecureString|Set-Content $target
@{RideId=$f.rideId;BookingId=$f.bookingId;DriverUserId=$f.driverUserId;RiderUserId=$f.riderUserId}|ConvertTo-Json|Set-Content "$PSScriptRoot/../.local/message-provider-fixture.json"
$id=[Guid]::NewGuid().ToString();$text='Synthetic post-fix terminal retry anchor'
$sent=Api POST "/api/messages/rides/$($f.rideId)/bookings/$($f.bookingId)" @{clientMessageId=$id;messageText=$text}
if($sent.Status -ne 200){throw 'New anchor failed'}
@{rideId=$f.rideId;bookingId=$f.bookingId;uuid=$id;text=$text;messageId=$sent.Data.messageId}|ConvertTo-Json|Set-Content "$PSScriptRoot/../.local/message-restart-receipt.json"
'PASS new regression booking created through APIs; original completed fixtures retained'


