param([switch]$IsolationVerified,[switch]$JourneyChecks,[switch]$BookingOnly)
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
$raceAst=[Management.Automation.Language.Parser]::ParseFile("$PSScriptRoot/Batch01-AccountManagement.ps1",[ref]$tokens,[ref]$errors)
$batchFn=$raceAst.Find({param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq 'BatchHttp'},$false)
. ([scriptblock]::Create($batchFn.Extent.Text))
$png=[Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aVh8AAAAASUVORK5CYII=')
$files='CnicFront','CnicBack','IdentityPhoto','DrivingLicenseImage','VehicleRegistrationDocument','VehicleFrontPhoto','VehicleRearPhoto','VehicleSidePhoto'
$reportPrefix=if($JourneyChecks){'Batch06-07'}else{'ModeAndBooking'}
$out=Join-Path $PSScriptRoot ("../Reports/$reportPrefix-"+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')+'.csv')
function Check($Name,$Expected,$Actual,[bool]$Proof=$true){
    [pscustomobject]@{Scenario=$Name;Status=$(if("$Expected" -eq "$Actual" -and $Proof){'PASS'}else{'FAIL'});Expected=$Expected;Actual=$Actual;Proof=$Proof}|Export-Csv $out -Append -NoTypeInformation
}
function Api($M,$P,$B=$null,$T=''){Invoke-TestApi -Method $M -Path $P -Body $B -Token $T}
function Mode($T,$Value){Api PUT '/api/profile/mode' @{mode=$Value} $T}
function Account{
    $body=New-RegistrationBody
    $result=Test-SignupAttempt $body 200
    if(!$result.OK){throw 'Signup fixture failed'}
    @{id=$result.Reply.Data.userId;token=$result.Reply.Data.accessToken;body=$body}
}
$d=Account;$r=Account
$dt=$d.token;$rt=$r.token
Check 'Anonymous GET mode' 401 (Api GET '/api/profile/mode').Status
Check 'Anonymous PUT mode' 401 (Mode '' 'Driver').Status
Check 'Unsupported mode' 400 (Mode $dt 'Admin').Status
Check 'Unverified account can select Driver' 204 (Mode $dt 'Driver').Status ((Read-RegistrationSql 'SELECT CurrentMode,DriverVerified FROM dbo.[User] WHERE UserId=@id' @{id=$d.id}).CurrentMode -eq 'Driver')
Check 'Driver to Rider without commitments' 204 (Mode $dt 'Rider').Status
Check 'Rider to Driver without commitments' 204 (Mode $dt 'Driver').Status
Check 'Idempotence' 204 (Mode $dt 'Driver').Status
$new=Api POST '/api/auth/login' @{identifier=$d.body.emailAddress;password=$d.body.password}
Check 'Mode and same identity after fresh login' 200 $new.Status ($new.Data.userId -eq $d.id -and (Api GET '/api/profile/mode' $null $new.Data.accessToken).Data.mode -eq 'Driver')
$fields=DriverFields ('QA'+[guid]::NewGuid().ToString('N').Substring(0,10))
Check 'Multipart approval' 200 (DriverSubmit $fields $dt)
$vehicle=(Read-RegistrationSql 'SELECT VehicleId FROM dbo.Vehicle WHERE UserId=@id AND IsVerified=1' @{id=$d.id}).VehicleId
if(!$vehicle){throw 'Verified vehicle fixture failed'}
$smoke=(Read-RegistrationSql "SELECT PreferenceId FROM dbo.Preference WHERE PreferenceCode='JOURNEY_SMOKING_ALLOWED'").PreferenceId
$prefs=@(@{preferenceId=$smoke;booleanValue=$false;allowCompromise=$false})
$pickup=@{latitude=33.5973;longitude=73.0551}
$drop=@{latitude=33.6087;longitude=73.0699}
$route=Api POST '/api/routing/routes' @{pickup=$pickup;destination=$drop;includeAlternatives=$false} $dt
$geometry=@($route.Data.routes)[0].geometry.coordinates
if(!$geometry){throw 'Route fixture failed'}
$departure=[DateTimeOffset]::UtcNow.AddMinutes(4)
$ride=@{vehicleId=$vehicle;origin='Synthetic pickup';destination='Synthetic drop-off';pickup=$pickup;dropOff=$drop;requiredSeats=1;availableSeats=1;luggageCapacity=1;detourToleranceKm=2;departureTime=$departure.ToString('o');selectedRouteCoordinates=$geometry;preferences=$prefs;rideMode='Scheduled'}
$published=Api POST '/api/driver/rides' $ride $dt
Check 'Scheduled publish' 201 $published.Status
$id=$published.Data.rideShareId
if(!$id){throw 'Scheduled publish failed'}
Check 'Switch with scheduled commitment' 204 (Mode $dt 'Rider').Status
Check 'Scheduled ride retains owner and state' 200 (Api GET "/api/driver/rides/$id" $null $dt).Status ((Read-RegistrationSql 'SELECT RideStatus FROM dbo.RideShare WHERE RideShareId=@id AND DriverUserId=@u' @{id=$id;u=$d.id}).RideStatus -eq 'Scheduled')
Check 'New publishing still requires Driver mode' 403 (Api POST '/api/driver/rides' $ride $dt).Status
$plan=@{origin=$ride.origin;destination=$ride.destination;pickup=$pickup;dropOff=$drop;requiredSeats=1;luggageBags=0;tripMode='Scheduled';departureWindowStart=$departure.AddMinutes(-1).ToString('o');departureWindowEnd=$departure.AddMinutes(30).ToString('o');preferences=$prefs}
function FindMatch($PlanId,$RideId,$Token){
    $reply=Api GET "/api/matching/rider/$PlanId/rides" $null $Token
    @($reply.Data.matches|Where-Object rideShareId -eq $RideId)|Select-Object -First 1
}
function NewRequest($Match,$PlanId,$Token){
    $agreement=@{};foreach($p in $Match.preferenceAgreement.PSObject.Properties){$agreement[$p.Name]=$p.Value}
    Api POST '/api/ride-requests' @{rideShareId=$Match.rideShareId;tripPlanId=$PlanId;rideRowVersion=$Match.rideRowVersion;acceptedPreferenceAgreement=$agreement;maximumAcceptedAmount=$Match.fare.maximumAmount} $Token
}
function Accept($Match,$Req,$Token){
    $agreement=@{};foreach($p in $Match.preferenceAgreement.PSObject.Properties){$agreement[$p.Name]=$p.Value}
    Api POST "/api/bookings/requests/$Req/accept" @{rideRowVersion=$Match.rideRowVersion;acceptedPreferenceAgreement=$agreement} $Token
}
if(!$BookingOnly){
$trip=Api POST '/api/rider/trip-plans' $plan $rt
$tid=$trip.Data.tripPlanId
Check 'Scheduled rider trip' 201 $trip.Status
$match=FindMatch $tid $id $rt
Check 'OSRM rider match agreement and geometry score' $true ([bool]$match) ($match.routeOverlapPercent -ge 95 -and $match.dropOffRouteKm -gt $match.pickupRouteKm -and $match.fare.maximumAmount -ge $match.fare.estimatedAmount)
$ownSearch=Api GET "/api/matching/driver/$id/riders" $null $dt
Check 'Driver finds rider' 200 $ownSearch.Status (@($ownSearch.Data.matches|Where-Object tripPlanId -eq $tid).Count -eq 1)
if($match){
    $waiting=Account
    $waitingPlan=Api POST '/api/rider/trip-plans' $plan $waiting.token
    $wt=$waitingPlan.Data.tripPlanId
    $waitingMatch=FindMatch $wt $id $waiting.token
    if($waitingMatch){
        $withdraw=NewRequest $waitingMatch $wt $waiting.token
        $wid=$withdraw.Data.requestId
        Check 'Passenger withdraws own pending request' 200 (Api PATCH "/api/ride-requests/$wid/cancel" $null $waiting.token).Status ((Read-RegistrationSql 'SELECT RequestStatus FROM dbo.RideRequest WHERE RequestId=@id' @{id=$wid}).RequestStatus -eq 'Cancelled')
        $waitingMatch=FindMatch $wt $id $waiting.token
        $expires=NewRequest $waitingMatch $wt $waiting.token
        Check 'Pending request ready for ride-start expiry' 201 $expires.Status
        $expiringId=$expires.Data.requestId
    }else{Check 'Find pending expiry fixture' $true $false}
    $req=NewRequest $match $tid $rt
    Check 'Rider submits request without reserving seat' 201 $req.Status ((Read-RegistrationSql 'SELECT COUNT(*) AS N FROM dbo.RideSeat WHERE RideShareId=@id AND BookingId IS NOT NULL' @{id=$id}).N -eq 0)
    $requestId=$req.Data.requestId
    if($requestId){
        Check 'Rider switches with pending request' 204 (Mode $rt 'Driver').Status
        Check 'Owner can read pending request across modes' 200 (Api GET "/api/ride-requests/$requestId" $null $rt).Status
        $accepted=Accept $match $requestId $dt
        Check 'Driver accepts existing request from Rider mode and allocates one seat' 200 $accepted.Status ((Read-RegistrationSql 'SELECT COUNT(*) AS N FROM dbo.RideSeat WHERE RideShareId=@id AND BookingId IS NOT NULL' @{id=$id}).N -eq 1)
        $booking=$accepted.Data.bookingId
        if($booking){
            $before=Read-RegistrationSql 'SELECT LockedAmount,MaximumAcceptedAmount FROM dbo.RideCostCalculation WHERE RequestId=@id' @{id=$requestId}
            Check 'Rider switches with confirmed future booking' 204 (Mode $rt 'Rider').Status
            $after=Read-RegistrationSql 'SELECT LockedAmount,MaximumAcceptedAmount FROM dbo.RideCostCalculation WHERE RequestId=@id' @{id=$requestId}
            Check 'Rider retains booking and locked fare' 200 (Api GET "/api/bookings/$booking" $null $rt).Status ($before.LockedAmount -ne $null -and $before.LockedAmount -eq $after.LockedAmount -and $before.MaximumAcceptedAmount -eq $after.MaximumAcceptedAmount -and $after.LockedAmount -le $after.MaximumAcceptedAmount)
        }
    }
}
if($JourneyChecks -and $booking){. "$PSScriptRoot/Batch06-07-JourneyChecks.ps1" Before}
Check 'Owner returns to Driver with confirmed booking' 204 (Mode $dt 'Driver').Status
# Race mein mode write pehle ho sakti hai, warna started ride ka 409 lazmi hai.
$race=@(BatchHttp @(
    @{Method='POST';Path="/api/rides/$id/lifecycle/start";Token=$dt;Body=$null},
    @{Method='PUT';Path='/api/profile/mode';Token=$dt;Body='{"mode":"Rider"}'}
))
$current=(Api GET '/api/profile/mode' $null $dt).Data.mode
$expectedCurrent=if($race[1] -eq 204){'Rider'}else{'Driver'}
$row=Read-RegistrationSql 'SELECT RideStatus FROM dbo.RideShare WHERE RideShareId=@id' @{id=$id}
Check 'Concurrent lifecycle start and mode change serialize' $true ($race[0] -eq 200 -and $race[1] -in 204,409) ($row.RideStatus -eq 'InProgress' -and $current -eq $expectedCurrent)
if($race[0] -eq 200){
    if($JourneyChecks -and $booking){. "$PSScriptRoot/Batch06-07-JourneyChecks.ps1" Active}
    if($expiringId){
        Check 'Starting expires unaccepted requests' 'Expired' (Read-RegistrationSql 'SELECT RequestStatus FROM dbo.RideRequest WHERE RequestId=@id' @{id=$expiringId}).RequestStatus
    }
    $opposite=if($current -eq 'Driver'){'Rider'}else{'Driver'}
    Check 'Active driver cannot change mode' 409 (Mode $dt $opposite).Status
    Check 'Active driver same mode is idempotent' 204 (Mode $dt $current).Status
    if($booking){
        Check 'Confirmed passenger in started ride cannot switch' 409 (Mode $rt 'Driver').Status
        foreach($action in 'arrive','pickup','drop-off'){
            Check "Passenger $action for mode fixture" 200 (Api POST "/api/rides/$id/lifecycle/bookings/$booking/$action" $null $dt).Status
            if($action -eq 'pickup'){Check 'Onboard passenger cannot change mode' 409 (Mode $rt 'Driver').Status}
        }
        $participation=Read-RegistrationSql 'SELECT BookingStatus FROM dbo.RideBooking WHERE BookingId=@id' @{id=$booking}
        Check 'Completed passenger can switch while ride remains active' 204 (Mode $rt 'Driver').Status ($participation.BookingStatus -eq 'Completed' -and (Read-RegistrationSql 'SELECT RideStatus FROM dbo.RideShare WHERE RideShareId=@id' @{id=$id}).RideStatus -eq 'InProgress')
    }
    Check 'Complete journey for mode fixture' 200 (Api POST "/api/rides/$id/lifecycle/complete" $null $dt).Status
    Check 'Driver can change mode after completion' 204 (Mode $dt $opposite).Status
}
if($JourneyChecks){
    if($booking){. "$PSScriptRoot/Batch06-07-JourneyChecks.ps1" After}
    $results=Import-Csv $out
    $results|Group-Object Status|Select-Object Name,Count
    $results|Where-Object Status -eq 'FAIL'|Format-Table -AutoSize
    $script:Client.Dispose()
    if($results.Status -contains 'FAIL'){exit 1}
    return
}
}
Check 'Driver verification preserved' 204 (Mode $dt 'Driver').Status ((Read-RegistrationSql 'SELECT DriverVerified FROM dbo.[User] WHERE UserId=@id' @{id=$d.id}).DriverVerified)
$ride.rideMode='Instant';$ride.Remove('departureTime')
$instant=Api POST '/api/driver/rides' $ride $dt
Check 'Publish instant ride' 201 $instant.Status
$i=$instant.Data.rideShareId
if($i){
    Check 'Switch with unstarted instant ride' 204 (Mode $dt 'Rider').Status
    $cancel=Api PATCH "/api/driver/rides/$i/cancel" @{rowVersion=(Api GET "/api/driver/rides/$i" $null $dt).Data.rowVersion} $dt
    Check 'Owner can cancel unstarted instant ride from Rider mode' 200 $cancel.Status
    Check 'Switch after cancellation' 204 (Mode $dt 'Driver').Status
}
# Aik seat par do pending requests. Winner ki booking aur fare SQL se verify karna.
$left=Account;$right=Account
$future=[DateTimeOffset]::UtcNow.AddHours(1)
$ride.rideMode='Scheduled';$ride.departureTime=$future.ToString('o')
$raceRide=Api POST '/api/driver/rides' $ride $dt
Check 'Publish final-seat fixture' 201 $raceRide.Status
$rid=$raceRide.Data.rideShareId
if($rid){
    $update=$ride.Clone();$update.rowVersion=$raceRide.Data.rowVersion
    $update.origin='Synthetic updated pickup'
    Check 'Owner selects Rider before prohibited edit attempt' 204 (Mode $dt 'Rider').Status
    $updated=Api PUT "/api/driver/rides/$rid" $update $dt
    # Cancel aur republish rule har mode mein same hai; origin aur version nahi badalne.
    $unchanged=Api GET "/api/driver/rides/$rid" $null $dt
    Check 'Published ride editing from Rider mode is disabled' 403 $updated.Status ($unchanged.Data.origin -eq $ride.origin -and $unchanged.Data.rowVersion -eq $raceRide.Data.rowVersion)
    Check 'Repeated published ride edit remains disabled' 403 (Api PUT "/api/driver/rides/$rid" $update $dt).Status
    Check 'Return to Driver for new publishing' 204 (Mode $dt 'Driver').Status
    $plan.departureWindowStart=$future.AddMinutes(-5).ToString('o')
    $plan.departureWindowEnd=$future.AddMinutes(25).ToString('o')
    $pending=@()
    foreach($candidate in $left,$right){
        $created=Api POST '/api/rider/trip-plans' $plan $candidate.token
        $mid=$created.Data.tripPlanId
        $m=FindMatch $mid $rid $candidate.token
        if($m){
            # Blocked edit version nahi badalta; mismatch check ke liye alag valid 8-byte token do.
            $stale=$m.PSObject.Copy();$stale.rideRowVersion=[Convert]::ToBase64String((New-Object byte[] 8))
            Check 'Request with stale matching RowVersion is rejected' 409 (NewRequest $stale $mid $candidate.token).Status
            $rr=NewRequest $m $mid $candidate.token
            Check 'Competing pending request created' 201 $rr.Status
            if($rr.Data.requestId){
                Check 'Duplicate pending request rejected' 409 (NewRequest $m $mid $candidate.token).Status
                $pending+=@{Rider=$candidate;RequestId=$rr.Data.requestId;Match=$m}
            }
        }else{Check 'Find eligible final-seat match' $true $false}
    }
    if($pending.Count -eq 2){
        Check 'Two pending requests leave seat unassigned' 0 (Read-RegistrationSql 'SELECT COUNT(*) AS N FROM dbo.RideSeat WHERE RideShareId=@id AND BookingId IS NOT NULL' @{id=$rid}).N
        $messages=foreach($p in $pending){
            $agreement=@{};foreach($item in $p.Match.preferenceAgreement.PSObject.Properties){$agreement[$item.Name]=$item.Value}
            @{Method='POST';Path="/api/bookings/requests/$($p.RequestId)/accept";Token=$dt;Body=(@{rideRowVersion=$p.Match.rideRowVersion;acceptedPreferenceAgreement=$agreement}|ConvertTo-Json -Compress)}
        }
        $codes=(BatchHttp $messages|Sort-Object)-join ','
        $winner=Read-RegistrationSql "SELECT BookingId,RequestId,RiderUserId FROM dbo.RideBooking WHERE RideShareId=@id AND BookingStatus='Confirmed'" @{id=$rid}
        $bookings=@($winner|Where-Object {$null -ne $_})
        $seat=Read-RegistrationSql 'SELECT COUNT(*) AS N FROM dbo.RideSeat WHERE RideShareId=@id AND BookingId=@b' @{id=$rid;b=$winner.BookingId}
        Check 'Synchronized acceptance commits one booking and seat' '200,409' $codes ($bookings.Count -eq 1 -and $seat.N -eq 1)
        if($bookings.Count -eq 1){
            $party=$pending|Where-Object RequestId -eq $winner.RequestId
            $other=$pending|Where-Object RequestId -ne $winner.RequestId
            $duplicate=Accept $party.Match $winner.RequestId $dt
            Check 'Repeat acceptance returns existing booking' 200 $duplicate.Status ($duplicate.Data.bookingId -eq $winner.BookingId)
            Check 'Other rider cannot access existing booking' 404 (Api GET "/api/bookings/$($winner.BookingId)" $null $other.Rider.token).Status
            $state=Read-RegistrationSql 'SELECT (SELECT COUNT(*) FROM dbo.Stopover WHERE BookingId=@b) AS Stops,(SELECT COUNT(*) FROM dbo.RideCostCalculation WHERE RequestId=@r AND LockedAmount IS NOT NULL) AS Fares' @{b=$winner.BookingId;r=$winner.RequestId}
            Check 'Winning booking retains matching stops and locked fare' $true ($state.Stops -eq 2 -and $state.Fares -eq 1)
            $oldShare=Api POST "/api/safety/rides/$rid/shares" @{bookingId=$winner.BookingId;expiresMinutes=60;includeOwnLocation=$false} $party.Rider.token
            Check 'Rider cancellation share created' 200 $oldShare.Status
            $oldShareToken=($oldShare.Data.relativeUrl -split '#token=')[1]
            Check 'Cancel confirmed booking before departure' 200 (Api PATCH "/api/bookings/$($winner.BookingId)/cancel" $null $party.Rider.token).Status ((Read-RegistrationSql "SELECT BookingStatus FROM dbo.RideBooking WHERE BookingId=@b" @{b=$winner.BookingId}).BookingStatus -eq 'Cancelled')
            Check 'Driver rejects losing pending request' 200 (Api PATCH "/api/ride-requests/$($other.RequestId)/reject" $null $dt).Status ((Read-RegistrationSql 'SELECT RequestStatus FROM dbo.RideRequest WHERE RequestId=@id' @{id=$other.RequestId}).RequestStatus -eq 'Rejected')
            Check 'Cancellation releases its seat' 0 (Read-RegistrationSql 'SELECT COUNT(*) AS N FROM dbo.RideSeat WHERE RideShareId=@id AND BookingId IS NOT NULL' @{id=$rid}).N
            # Cancelled historical booking ko preserve karte huay nayi request aur seat reassignment.
            $freshPlan=(Read-RegistrationSql 'SELECT TripPlanId FROM dbo.RideRequest WHERE RequestId=@r' @{r=$winner.RequestId}).TripPlanId
            $fresh=FindMatch $freshPlan $rid $party.Rider.token
            if(!$fresh){throw 'Rebooking match unavailable'}
            $agreement=@{};foreach($item in $fresh.preferenceAgreement.PSObject.Properties){$agreement[$item.Name]=$item.Value}
            $body=@{rideShareId=$rid;tripPlanId=$freshPlan;rideRowVersion=$fresh.rideRowVersion;acceptedPreferenceAgreement=$agreement;maximumAcceptedAmount=$fresh.fare.maximumAmount}|ConvertTo-Json -Compress
            $job=@{Method='POST';Path='/api/ride-requests';Token=$party.Rider.token;Body=$body}
            $codes=(BatchHttp @($job,$job)|Sort-Object)-join ','
            $newRequest=Read-RegistrationSql "SELECT RequestId FROM dbo.RideRequest WHERE RideShareId=@r AND RiderUserId=@u AND RequestStatus='Pending'" @{r=$rid;u=$party.Rider.id}
            Check 'Concurrent resubmission after cancellation creates one pending' '201,409' $codes (@($newRequest).Count -eq 1)
            $rebook=Accept $fresh $newRequest.RequestId $dt
            $proof=Read-RegistrationSql "SELECT (SELECT COUNT(*) FROM dbo.RideSeat WHERE RideShareId=@r AND BookingId=@b) Seats,(SELECT COUNT(*) FROM dbo.RideBooking WHERE BookingId=@old AND BookingStatus='Cancelled') Historical" @{r=$rid;b=$rebook.Data.bookingId;old=$winner.BookingId}
            Check 'Rebooking reassigns released seat and preserves history' 200 $rebook.Status ($proof.Seats -eq 1 -and $proof.Historical -eq 1 -and $rebook.Data.bookingId -ne $winner.BookingId)
            Check 'Old share cannot migrate after rebooking' 410 (Api POST '/api/safety/shared-journeys/read' @{token=$oldShareToken}).Status

        }
    }
}
if($rid){
    Check 'Cancel final-seat test ride' 200 (Api PATCH "/api/driver/rides/$rid/cancel" @{rowVersion=(Api GET "/api/driver/rides/$rid" $null $dt).Data.rowVersion} $dt).Status
}
$invitee=Account
$strict=Account
$ride.availableSeats=2
$invitedRide=Api POST '/api/driver/rides' $ride $dt
Check 'Publish two-seat invitation fixture' 201 $invitedRide.Status
$vid=$invitedRide.Data.rideShareId
if($vid){
    $strictPlan=$plan.Clone()
    $strictPlan.preferences=@(@{preferenceId=$smoke;booleanValue=$true;allowCompromise=$false})
    $strictTrip=Api POST '/api/rider/trip-plans' $strictPlan $strict.token
    if($strictTrip.Data.tripPlanId){
        $strictMatch=FindMatch $strictTrip.Data.tripPlanId $vid $strict.token
        Check 'Same road route cannot override strict smoking conflict' $false ([bool]$strictMatch)
    }else{Check 'Create strict rider fixture' 201 $strictTrip.Status}
    $multi=$plan.Clone();$multi.requiredSeats=2
    $multiTrip=Api POST '/api/rider/trip-plans' $multi $invitee.token
    Check 'Create two-seat rider plan' 201 $multiTrip.Status
    if($multiTrip.Data.tripPlanId){
        $mid=$multiTrip.Data.tripPlanId
        $m=FindMatch $mid $vid $invitee.token
        Check 'Find two-seat invitation match' $true ([bool]$m)
        if($m){
            $agreement=@{};foreach($p in $m.preferenceAgreement.PSObject.Properties){$agreement[$p.Name]=$p.Value}
            $invitation=Api POST '/api/ride-requests' @{rideShareId=$vid;tripPlanId=$mid;rideRowVersion=$m.rideRowVersion;acceptedPreferenceAgreement=$agreement} $dt
            Check 'Driver sends invitation' 201 $invitation.Status
            $iid=$invitation.Data.requestId
            if($iid){
                Check 'Rider can switch with pending invitation' 204 (Mode $invitee.token 'Driver').Status
                Check 'Rider accesses invitation after switching' 200 (Api GET "/api/ride-requests/$iid" $null $invitee.token).Status
                Check 'Invitation sender cannot accept it' 403 (Accept $m $iid $dt).Status
                $book=Api POST "/api/bookings/requests/$iid/accept" @{rideRowVersion=$m.rideRowVersion;acceptedPreferenceAgreement=$agreement;maximumAcceptedAmount=$m.fare.maximumAmount} $invitee.token
                Check 'Rider accepts invitation with two seats' 200 $book.Status
                if($book.Data.bookingId){
                    $bid=$book.Data.bookingId
                    $seatProof=Read-RegistrationSql 'SELECT COUNT(DISTINCT SeatNumber) AS Seats FROM dbo.RideSeat WHERE RideShareId=@id AND BookingId=@b' @{id=$vid;b=$bid}
                    Check 'Two distinct seat numbers persisted' 2 $seatProof.Seats
                    $notice=Read-RegistrationSql "SELECT COUNT(*) AS N FROM dbo.Notification WHERE RideShareId=@id AND BookingId=@b AND NotificationType='BookingConfirmed'" @{id=$vid;b=$bid}
                    Check 'Booking confirmation persisted' $true ($notice.N -gt 0)
                }
            }
        }
    }
}
$results=Import-Csv $out
$results|Group-Object Status|Select-Object Name,Count
$results|Where-Object Status -eq 'FAIL'|Format-Table
$script:Client.Dispose()
if($results.Status -contains 'FAIL'){exit 1}


