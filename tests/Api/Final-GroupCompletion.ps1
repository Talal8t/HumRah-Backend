param([switch]$IsolationVerified)
$ErrorActionPreference='Stop';. "$PSScriptRoot/Common.ps1";. "$PSScriptRoot/Registration.Db.ps1"
if(!$IsolationVerified){throw 'Isolation required'};Assert-RegistrationIsolation
$sec=ConvertTo-SecureString ((Get-Content -Raw "$PSScriptRoot/../.local/final-vehicle-fixture.dpapi").Trim());$f=([PSCredential]::new('fixture',$sec).GetNetworkCredential().Password)|ConvertFrom-Json
function Api($m,$p,$b=$null,$t=''){Invoke-TestApi -Method $m -Path $p -Body $b -Token $t}
$d=Api POST '/api/auth/login' @{identifier=$f.body.emailAddress;password=$f.body.password};$r=Api POST '/api/auth/login' @{identifier=$f.otherBody.emailAddress;password=$f.otherBody.password};$dt=$d.Data.accessToken;$rt=$r.Data.accessToken
$out="$PSScriptRoot/../Reports/FinalGroupCompletion-$([DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')).csv"
function Check($n,$e,$a,[bool]$proof=$true){[pscustomobject]@{Scenario=$n;Expected=$e;Actual=$a;Status=$(if("$e" -eq "$a" -and $proof){'PASS'}else{'FAIL'})}|Export-Csv $out -Append -NoTypeInformation}
$g=Api POST '/api/groups' @{groupName='Final actual group completion'} $dt;Check 'Group owner creates group' 200 $g.Status;$path="/api/groups/$($g.Data.groupId)"
$i=Api POST "$path/invitations" @{receiverUserId=$r.Data.userId} $dt;Check 'Owner invites rider' 200 $i.Status
Check 'Rider accepts group invitation' 200 (Api POST "/api/groups/invitations/$($i.Data.invitationId)/accept" $null $rt).Status
$p=@{latitude=33.5973;longitude=73.0551};$q=@{latitude=33.6087;longitude=73.0699};$route=Api POST "$path/routes" @{routeName='Final group route';origin='Final group origin';destination='Final group end';pickup=$p;dropOff=$q;stops=@()} $dt;Check 'Group route through local OSRM' 200 $route.Status
$utc=[DateTimeOffset]::UtcNow.AddMinutes(4);$pkt=$utc.ToOffset([TimeSpan]::FromHours(5));$time=$pkt.ToString('HH:mm:ss')
$s=Api POST "$path/schedules" @{groupRouteId=$route.Data.groupRouteId;daysOfWeekMask=(1 -shl (([int]$pkt.DayOfWeek+6)%7));departureTime=$time;windowStartTime=$time;windowEndTime=$time;effectiveFrom=$pkt.ToString('yyyy-MM-dd');effectiveUntil=$pkt.AddDays(7).ToString('yyyy-MM-dd')} $dt;Check 'Group schedule persists' 200 $s.Status
$road=Api POST '/api/routing/routes' @{pickup=$p;destination=$q;includeAlternatives=$false} $dt;$smoke=(Read-RegistrationSql "SELECT PreferenceId FROM dbo.Preference WHERE PreferenceCode='JOURNEY_SMOKING_ALLOWED'").PreferenceId;$prefs=@(@{preferenceId=$smoke;booleanValue=$false;allowCompromise=$false})
$pub=Api POST '/api/driver/rides' @{groupId=$g.Data.groupId;groupScheduleId=$s.Data.groupScheduleId;visibility='GroupOnly';vehicleId=$f.carId;origin='Final group origin';destination='Final group end';pickup=$p;dropOff=$q;departureTime=$pkt.ToString('yyyy-MM-ddTHH:mm:sszzz');selectedRouteCoordinates=@($road.Data.routes)[0].geometry.coordinates;availableSeats=1;luggageCapacity=1;preferences=$prefs} $dt;Check 'GroupOnly scheduled publication' 201 $pub.Status;$id=$pub.Data.rideShareId
$trip=Api POST '/api/rider/trip-plans' @{origin='Final group origin';destination='Final group end';pickup=$p;dropOff=$q;requiredSeats=1;luggageBags=0;tripMode='Scheduled';departureWindowStart=$utc.AddMinutes(-1).ToString('o');departureWindowEnd=$utc.AddMinutes(30).ToString('o');preferences=$prefs} $rt;Check 'Member creates trip plan' 201 $trip.Status
$match=Api GET "/api/matching/rider/$($trip.Data.tripPlanId)/rides" $null $rt;$m=@($match.Data.matches|Where-Object rideShareId -eq $id)[0];Check 'Group member finds exact ride' $true ([bool]$m);if(!$m){throw 'Eligible group match unavailable'}
$agreement=@{};foreach($prop in $m.preferenceAgreement.PSObject.Properties){$agreement[$prop.Name]=$prop.Value}
$request=Api POST '/api/ride-requests' @{rideShareId=$id;tripPlanId=$trip.Data.tripPlanId;rideRowVersion=$m.rideRowVersion;acceptedPreferenceAgreement=$agreement;maximumAcceptedAmount=$m.fare.maximumAmount} $rt;Check 'Group rider join request' 201 $request.Status
$book=Api POST "/api/bookings/requests/$($request.Data.requestId)/accept" @{rideRowVersion=$m.rideRowVersion;acceptedPreferenceAgreement=$agreement} $dt;Check 'Driver accepts group booking' 200 $book.Status;$bid=$book.Data.bookingId
if(!$bid){throw 'Group booking missing'}
Check 'Group start through lifecycle' 200 (Api POST "/api/rides/$id/lifecycle/start" $null $dt).Status
foreach($op in 'arrive','pickup','drop-off'){Check "Group passenger $op" 200 (Api POST "/api/rides/$id/lifecycle/bookings/$bid/$op" $null $dt).Status}
Check 'Group overall journey completes' 200 (Api POST "/api/rides/$id/lifecycle/complete" $null $dt).Status
$final=Read-RegistrationSql 'SELECT b.BookingStatus,r.RideStatus,c.FinalAmount,c.MaximumAcceptedAmount FROM dbo.RideBooking b JOIN dbo.RideShare r ON r.RideShareId=b.RideShareId JOIN dbo.RideCostCalculation c ON c.RequestId=b.RequestId WHERE b.BookingId=@b' @{b=$bid}
Check 'Group final state and capped settlement persisted' $true ($final.BookingStatus -eq 'Completed' -and $final.RideStatus -eq 'Completed' -and $final.FinalAmount -ne $null -and $final.FinalAmount -le $final.MaximumAcceptedAmount)
$rows=Import-Csv $out;$rows|Group-Object Status|Select-Object Name,Count;$rows|Where-Object Status -eq 'FAIL'|Format-Table;if($rows.Status -contains 'FAIL'){exit 1}
