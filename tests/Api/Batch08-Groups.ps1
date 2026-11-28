param([switch]$IsolationVerified,[switch]$Advanced,[switch]$MultiplePassengers)
$ErrorActionPreference='Stop'
if(!$IsolationVerified -or (git -C "$PSScriptRoot/../.." branch --show-current) -ne 'main'){throw 'Verified Testing on main required.'}
. "$PSScriptRoot/Common.ps1"
. "$PSScriptRoot/Registration.Db.ps1"
. "$PSScriptRoot/Registration.Cases.ps1"
Assert-RegistrationIsolation
$out=Join-Path $PSScriptRoot ('../Reports/Batch08-Groups-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')+'.csv')
function Check($Name,$Expected,$Actual,[bool]$Proof=$true){
    # Har result foran CSV mein save karna.
    [pscustomobject]@{Scenario=$Name;Status=$(if("$Expected" -eq "$Actual" -and $Proof){'PASS'}else{'FAIL'});Expected=$Expected;Actual=$Actual;Proof=$Proof}|Export-Csv $out -Append -NoTypeInformation
}
function Api($M,$P,$B=$null,$T=''){Invoke-TestApi -Method $M -Path $P -Body $B -Token $T}
function Account{
    $r=Test-SignupAttempt (New-RegistrationBody) 200
    if(!$r.OK){throw 'Fixture signup failed'}
    $r.Reply.Data
}
foreach($source in 'Batch01-AccountManagement.ps1','Batch02-03-Verification.ps1'){
    $tokens=$null;$errors=$null
    $ast=[Management.Automation.Language.Parser]::ParseFile("$PSScriptRoot/$source",[ref]$tokens,[ref]$errors)
    foreach($fn in $ast.FindAll({param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -in 'BatchHttp','DriverFields','DriverSubmit'},$false)){
        . ([scriptblock]::Create($fn.Extent.Text))
    }
}
$png=[Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aVh8AAAAASUVORK5CYII=')
$files='CnicFront','CnicBack','IdentityPhoto','DrivingLicenseImage','VehicleRegistrationDocument','VehicleFrontPhoto','VehicleRearPhoto','VehicleSidePhoto'
$d=Account;$r=Account;$x=Account;$y=Account
$dt=$d.accessToken;$rt=$r.accessToken;$xt=$x.accessToken;$yt=$y.accessToken
$base='/api/groups'
Check 'Anonymous group list' 401 (Api GET $base).Status
Check 'Blank group name' 400 (Api POST $base @{groupName=' '} $dt).Status
Check 'Overlong group name' 400 (Api POST $base @{groupName=('x'*101)} $dt).Status
$g=Api POST $base @{groupName=('x'*100);description=('y'*500)} $dt
$id=$g.Data.groupId
Check 'Create private group at field limits' 200 $g.Status ([bool]$id)
if(!$id){throw 'Group fixture unavailable'}
$path="$base/$id"
$owner=(Read-RegistrationSql 'SELECT COUNT(*) AS N FROM dbo.GroupMembers WHERE GroupId=@g AND UserId=@u' @{g=$id;u=$d.userId}).N
Check 'Creator membership persisted' 1 $owner
Check 'Nonmember denied group details' 404 (Api GET $path $null $xt).Status
Check 'Creator group list contains group' 200 (Api GET $base $null $dt).Status (@((Api GET $base $null $dt).Data|Where-Object groupId -eq $id).Count -eq 1)
Check 'Creator updates group' 200 (Api PUT $path @{groupName='Synthetic carpool';description='Synthetic'} $dt).Status ((Read-RegistrationSql 'SELECT GroupName FROM dbo.RideGroup WHERE GroupId=@g' @{g=$id}).GroupName -eq 'Synthetic carpool')
Check 'Self invite denied' 400 (Api POST "$path/invitations" @{receiverUserId=$d.userId} $dt).Status
Check 'Missing invite recipient' 404 (Api POST "$path/invitations" @{receiverUserId=2147483647} $dt).Status
$invite=@{receiverUserId=$r.userId}
$msg=@{Method='POST';Path="$path/invitations";Token=$dt;Body=($invite|ConvertTo-Json -Compress)}
$codes=(BatchHttp @($msg,$msg)|Sort-Object)-join ','
$pending=Read-RegistrationSql "SELECT InvitationId FROM dbo.GroupInvitation WHERE GroupId=@g AND ReceiverUserId=@u AND InvitationStatus='Pending'" @{g=$id;u=$r.userId}
Check 'Concurrent duplicate invite leaves one pending' '200,409' $codes (@($pending).Count -eq 1)
$iid=$pending.InvitationId
if(!$iid){throw 'Invitation fixture unavailable'}
$inv="$base/invitations/$iid"
Check 'Outsider cannot accept invitation' 404 (Api POST "$inv/accept" $null $xt).Status
Check 'Accept group invitation' 200 (Api POST "$inv/accept" $null $rt).Status ((Read-RegistrationSql 'SELECT COUNT(*) AS N FROM dbo.GroupMembers WHERE GroupId=@g AND UserId=@u' @{g=$id;u=$r.userId}).N -eq 1)
Check 'Repeat accepted invitation' 200 (Api POST "$inv/accept" $null $rt).Status
Check 'Member list contains group' 200 (Api GET $base $null $rt).Status (@((Api GET $base $null $rt).Data|Where-Object groupId -eq $id).Count -eq 1)
Check 'Existing member cannot be reinvited' 409 (Api POST "$path/invitations" $invite $dt).Status
Check 'Member cannot manage group' 403 (Api PUT $path @{groupName='Invalid edit'} $rt).Status
$notice=Read-RegistrationSql "SELECT COUNT(*) AS N FROM dbo.Notification WHERE UserId=@u AND NotificationType LIKE 'Group%'" @{u=$r.userId}
Check 'Recipient group notification persisted' $true ($notice.N -gt 0)
$decline=Api POST "$path/invitations" @{receiverUserId=$y.userId} $dt
$did=$decline.Data.invitationId
if($did){Check 'Reject invitation' 200 (Api POST "$base/invitations/$did/reject" $null $yt).Status}
if($MultiplePassengers){
    $second=Api POST "$path/invitations" @{receiverUserId=$y.userId} $dt
    Check 'Invite second passenger' 200 $second.Status
    Check 'Second passenger joins group' 200 (Api POST "$base/invitations/$($second.Data.invitationId)/accept" $null $yt).Status
}
$p=@{latitude=33.5973;longitude=73.0551};$q=@{latitude=33.6087;longitude=73.0699}
$route=@{routeName='Fixture route';origin='Fixture origin';destination='Fixture destination';pickup=$p;dropOff=$q;stops=@()}
$bad=$route.Clone();$bad.pickup=@{latitude=91;longitude=73.05}
Check 'Invalid group route latitude' 400 (Api POST "$path/routes" $bad $dt).Status
Check 'Noncreator cannot create template' 403 (Api POST "$path/routes" $route $rt).Status
$made=Api POST "$path/routes" $route $dt
$routeId=$made.Data.groupRouteId
Check 'Local OSRM group route creation' 200 $made.Status ([bool]$routeId)
if(!$routeId){throw 'Route fixture unavailable'}
Check 'Members list routes' 200 (Api GET "$path/routes" $null $rt).Status
Check 'Outsiders cannot list routes' 404 (Api GET "$path/routes" $null $xt).Status
$utc=[DateTimeOffset]::UtcNow.AddMinutes(4)
$pkt=$utc.ToOffset([TimeSpan]::FromHours(5))
$time=$pkt.ToString('HH:mm:ss')
$schedule=@{groupRouteId=$routeId;daysOfWeekMask=(1 -shl (([int]$pkt.DayOfWeek+6)%7));departureTime=$time;windowStartTime=$time;windowEndTime=$time;effectiveFrom=$pkt.ToString('yyyy-MM-dd');effectiveUntil=$pkt.AddDays(7).ToString('yyyy-MM-dd')}
$bad=$schedule.Clone();$bad.daysOfWeekMask=128
Check 'Invalid days mask' 400 (Api POST "$path/schedules" $bad $dt).Status
Check 'Member cannot create schedule' 403 (Api POST "$path/schedules" $schedule $rt).Status
$s=Api POST "$path/schedules" $schedule $dt
$sid=$s.Data.groupScheduleId
Check 'Recurring schedule persisted' 200 $s.Status ([bool]$sid -and (Read-RegistrationSql 'SELECT DaysOfWeekMask FROM dbo.GroupSchedule WHERE GroupScheduleId=@id AND GroupId=@g' @{id=$sid;g=$id}).DaysOfWeekMask -eq $schedule.daysOfWeekMask)
if(!$sid){throw 'Schedule fixture unavailable'}
$occ=Api GET "$path/schedules/$sid/occurrences" $null $rt
Check 'PKT occurrence projects departure to UTC' 200 $occ.Status (@($occ.Data|Where-Object {[math]::Abs(([DateTimeOffset]$_.departureUtc-$utc).TotalSeconds) -lt 2}).Count -eq 1)
Check 'Opt into Driver mode' 204 (Api PUT '/api/profile/mode' @{mode='Driver'} $dt).Status
$fields=DriverFields ('QA'+[guid]::NewGuid().ToString('N').Substring(0,10))
Check 'Verified creator through HTTP multipart' 200 (DriverSubmit $fields $dt)
$v=(Read-RegistrationSql 'SELECT VehicleId FROM dbo.Vehicle WHERE UserId=@id AND IsVerified=1' @{id=$d.userId}).VehicleId
$osrm=Api POST '/api/routing/routes' @{pickup=$p;destination=$q;includeAlternatives=$false} $dt
$smoke=(Read-RegistrationSql "SELECT PreferenceId FROM dbo.Preference WHERE PreferenceCode='JOURNEY_SMOKING_ALLOWED'").PreferenceId
$prefs=@(@{preferenceId=$smoke;booleanValue=$false;allowCompromise=$false})
$ride=@{groupId=$id;groupScheduleId=$sid;visibility='GroupOnly';vehicleId=$v;origin=$route.origin;destination=$route.destination;pickup=$p;dropOff=$q;departureTime=$pkt.ToString('yyyy-MM-ddTHH:mm:sszzz');selectedRouteCoordinates=@($osrm.Data.routes)[0].geometry.coordinates;availableSeats=$(if($MultiplePassengers){2}else{1});luggageCapacity=1;detourToleranceKm=2;preferences=$prefs}
Check 'Unverified member cannot publish group ride' 403 (Api POST '/api/driver/rides' $ride $rt).Status
$published=Api POST '/api/driver/rides' $ride $dt
$rid=$published.Data.rideShareId
Check 'Publish restricted scheduled occurrence' 201 $published.Status ([bool]$rid)
if($rid){
    $sql=Read-RegistrationSql 'SELECT GroupId,GroupScheduleId,Visibility FROM dbo.RideShare WHERE RideShareId=@r' @{r=$rid}
    Check 'Group and schedule linkage persisted' $true ($sql.GroupId -eq $id -and $sql.GroupScheduleId -eq $sid -and $sql.Visibility -eq 'GroupOnly')
    $plan=@{origin=$route.origin;destination=$route.destination;pickup=$p;dropOff=$q;departureWindowStart=$utc.AddMinutes(-1).ToString('o');departureWindowEnd=$utc.AddMinutes(25).ToString('o');requiredSeats=1;luggageBags=0;preferences=$prefs}
    $rp=Api POST '/api/rider/trip-plans' $plan $rt
    $xp=Api POST '/api/rider/trip-plans' $plan $xt
    $mid=$rp.Data.tripPlanId
    $match=Api GET "/api/matching/rider/$mid/rides" $null $rt
    $m=@($match.Data.matches|Where-Object rideShareId -eq $rid)[0]
    Check 'Member matches group ride' 200 $match.Status ($null -ne $m -and $m.routeOverlapPercent -ge 95)
    $outside=Api GET "/api/matching/rider/$($xp.Data.tripPlanId)/rides" $null $xt
    Check 'Nonmember cannot see restricted candidate' 200 $outside.Status (@($outside.Data.matches|Where-Object rideShareId -eq $rid).Count -eq 0)
    if($m){
        $agree=@{};foreach($prop in $m.preferenceAgreement.PSObject.Properties){$agree[$prop.Name]=$prop.Value}
        $body=@{rideShareId=$rid;tripPlanId=$mid;rideRowVersion=$m.rideRowVersion;acceptedPreferenceAgreement=$agree;maximumAcceptedAmount=$m.fare.maximumAmount}
        $outsideBody=$body.Clone();$outsideBody.tripPlanId=$xp.Data.tripPlanId
        Check 'Nonmember direct group request denied' 404 (Api POST '/api/ride-requests' $outsideBody $xt).Status
        Check 'Membership does not reserve seats' 0 (Read-RegistrationSql 'SELECT COUNT(*) AS N FROM dbo.RideSeat WHERE RideShareId=@id AND BookingId IS NOT NULL' @{id=$rid}).N
        $request=Api POST '/api/ride-requests' $body $rt
        $req=$request.Data.requestId
        Check 'Member creates ride request' 201 $request.Status
        if($req){
            $book=Api POST "/api/bookings/requests/$req/accept" @{rideRowVersion=$m.rideRowVersion;acceptedPreferenceAgreement=$agree} $dt
            $bid=$book.Data.bookingId
            Check 'Driver accepts and locks group booking' 200 $book.Status ([bool]$bid -and (Read-RegistrationSql 'SELECT COUNT(*) AS N FROM dbo.RideSeat WHERE RideShareId=@id AND BookingId=@b' @{id=$rid;b=$bid}).N -eq 1)
            if($bid){
                $secondBooking=$null
                if($MultiplePassengers){
                    $extra=Api POST '/api/rider/trip-plans' $plan $yt
                    $extraId=$extra.Data.tripPlanId
                    $other=Api GET "/api/matching/rider/$extraId/rides" $null $yt
                    $otherMatch=@($other.Data.matches|Where-Object rideShareId -eq $rid)[0]
                    Check 'Other passenger matches same ride' $true ([bool]$otherMatch)
                    if($otherMatch){
                        $otherAgreement=@{};foreach($prop in $otherMatch.preferenceAgreement.PSObject.Properties){$otherAgreement[$prop.Name]=$prop.Value}
                        $rr=Api POST '/api/ride-requests' @{rideShareId=$rid;tripPlanId=$extraId;rideRowVersion=$otherMatch.rideRowVersion;acceptedPreferenceAgreement=$otherAgreement;maximumAcceptedAmount=$otherMatch.fare.maximumAmount} $yt
                        Check 'Second passenger request' 201 $rr.Status
                        if($rr.Data.requestId){
                            $bb=Api POST "/api/bookings/requests/$($rr.Data.requestId)/accept" @{rideRowVersion=$otherMatch.rideRowVersion;acceptedPreferenceAgreement=$otherAgreement} $dt
                            $secondBooking=$bb.Data.bookingId
                            Check 'Second passenger booking confirmed' 200 $bb.Status ([bool]$secondBooking)
                        }
                    }
                }
                Check 'Remove member after booking' 204 (Api DELETE "$path/members/$($r.userId)" $null $dt).Status
                Check 'Former member retains booking access' 200 (Api GET "/api/bookings/$bid" $null $rt).Status
                $chat="/api/messages/rides/$rid/bookings/$bid"
                $chatBody=@{clientMessageId=[Guid]::NewGuid().ToString();messageText='Synthetic group booking message'}|ConvertTo-Json -Compress
                $left=@{Method='POST';Path=$chat;Token=$dt;Body=$chatBody}
                $right=@{Method='POST';Path=$chat;Token=$rt;Body=$chatBody}
                $codes=(BatchHttp @($left,$right)|Sort-Object)-join ','
                $chatSql=Read-RegistrationSql "SELECT (SELECT COUNT(*) FROM dbo.RideMessage WHERE BookingId=@b) AS Messages,(SELECT COUNT(*) FROM dbo.Notification WHERE BookingId=@b AND NotificationType='NewMessage') AS Notices" @{b=$bid}
                Check 'Concurrent private messages persist their notices' '200,200' $codes ($chatSql.Messages -eq 2 -and $chatSql.Notices -eq 2)
                Check 'Unrelated group fixture cannot read booking messages' 404 (Api GET $chat $null $xt).Status
                $life="/api/rides/$rid/lifecycle"
                $start=Api POST "$life/start" $null $dt
                Check 'Start group ride' 200 $start.Status
                if($start.Status -eq 200){
                    if($Advanced){. "$PSScriptRoot/Batch08-RerouteChecks.ps1"}
                    if($MultiplePassengers -and $secondBooking){. "$PSScriptRoot/Batch08-MultiplePassengers.ps1"}else{
                    foreach($action in 'arrive','pickup','drop-off'){Check "Group rider $action" 200 (Api POST "$life/bookings/$bid/$action" $null $dt).Status}
                    Check 'Complete group ride' 200 (Api POST "$life/complete" $null $dt).Status
                    $fare=Read-RegistrationSql 'SELECT TOP(1) FinalAmount,MaximumAcceptedAmount FROM dbo.RideCostCalculation WHERE RequestId=@id AND FinalAmount IS NOT NULL' @{id=$req}
                    Check 'Group final settlement stays within cap' $true ($null -ne $fare.FinalAmount -and $fare.FinalAmount -le $fare.MaximumAcceptedAmount)
                    }
                }
            }
        }
    }
}
$secondInvite=Api POST "$path/invitations" @{receiverUserId=$y.userId} $dt
if($secondInvite.Data.invitationId){
    $target="$base/invitations/$($secondInvite.Data.invitationId)"
    $acceptJob=@{Method='POST';Path="$target/accept";Token=$yt;Body=$null}
    $rejectJob=@{Method='POST';Path="$target/reject";Token=$yt;Body=$null}
    $codes=(BatchHttp @($acceptJob,$rejectJob)|Sort-Object)-join ','
    $state=Read-RegistrationSql "SELECT (SELECT InvitationStatus FROM dbo.GroupInvitation WHERE InvitationId=@i) AS InvitationStatus,(SELECT COUNT(*) FROM dbo.GroupMembers WHERE UserId=@u AND GroupId=@g AND MembershipStatus='Active') AS Members" @{i=$secondInvite.Data.invitationId;u=$y.userId;g=$id}
    Check 'Concurrent accept and reject preserve one result' '200,409' $codes (($state.InvitationStatus -eq 'Accepted' -and $state.Members -eq 1) -or ($state.InvitationStatus -eq 'Rejected' -and $state.Members -eq 0))
    if($state.Members -eq 0){
        $again=Api POST "$path/invitations" @{receiverUserId=$y.userId} $dt
        if($again.Data.invitationId){$null=Api POST "$base/invitations/$($again.Data.invitationId)/accept" $null $yt}
    }
    Check 'Member voluntarily leaves group' 204 (Api POST "$path/leave" $null $yt).Status ((Read-RegistrationSql 'SELECT MembershipStatus FROM dbo.GroupMembers WHERE GroupId=@g AND UserId=@u' @{g=$id;u=$y.userId}).MembershipStatus -eq 'Left')
}
$line=@($osrm.Data.routes)[0].geometry.coordinates
if($line.Count -gt 8){
    $first=$line[[int]($line.Count/3)];$second=$line[[int](2*$line.Count/3)]
    $withStops=$route.Clone()
    $withStops.routeName='Fixture with ordered stops'
    $withStops.stops=@(@{locationName='Stop A';location=@{longitude=$first[0];latitude=$first[1]}},@{locationName='Stop B';location=@{longitude=$second[0];latitude=$second[1]}})
    $ordered=Api POST "$path/routes" $withStops $dt
    if($ordered.Data.groupRouteId){
        $persisted=@(Read-RegistrationSql 'SELECT StopOrder,LocationName FROM dbo.GroupRouteStop WHERE GroupRouteId=@route ORDER BY StopOrder' @{route=$ordered.Data.groupRouteId})
        Check 'Template stops preserve SQL and API order' 200 $ordered.Status ($persisted.Count -eq 2 -and $persisted[0].StopOrder -eq 1 -and $persisted[1].StopOrder -eq 2 -and ($persisted.LocationName -join ',') -eq 'Stop A,Stop B' -and ($ordered.Data.stops.locationName -join ',') -eq 'Stop A,Stop B')
    }else{Check 'Create ordered stop template' 200 $ordered.Status}
}
Check 'Creator cannot leave via member endpoint' 409 (Api POST "$path/leave" $null $dt).Status
Check 'Deactivate schedule' 204 (Api POST "$path/schedules/$sid/deactivate" $null $dt).Status
Check 'Inactive schedule cannot project occurrences' 404 (Api GET "$path/schedules/$sid/occurrences" $null $dt).Status
Check 'Deactivate route template' 204 (Api POST "$path/routes/$routeId/deactivate" $null $dt).Status
Check 'Deactivate group' 204 (Api POST "$path/deactivate" $null $dt).Status
Check 'Repeated deactivation hides inactive group' 404 (Api POST "$path/deactivate" $null $dt).Status
$results=Import-Csv $out
$results|Group-Object Status|Select-Object Name,Count
$results|Where-Object Status -eq 'FAIL'|Format-Table -AutoSize
$script:Client.Dispose()
if($results.Status -contains 'FAIL'){exit 1}

