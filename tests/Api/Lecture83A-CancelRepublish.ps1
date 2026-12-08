param([switch]$IsolationVerified)
$ErrorActionPreference='Stop'
if(!$IsolationVerified){throw 'Verified isolated Testing is required.'}
. "$PSScriptRoot/Common.ps1"
. "$PSScriptRoot/Registration.Db.ps1"
. "$PSScriptRoot/Registration.Cases.ps1"
Assert-RegistrationIsolation
$report=Join-Path $PSScriptRoot ('../Reports/Lecture83A-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')+'.json')
$script:Checks=@();$script:Fixture=[ordered]@{Users=@();Rides=@();Plans=@();Requests=@();Bookings=@();SetupChanges=@()}
$driverMessage='Published rides cannot be edited. Cancel the ride and publish a new one.'
$riderMessage='Existing trip plans cannot be edited. Cancel the trip plan and create a new one.'
function Save-Evidence { @{CreatedUtc=[DateTime]::UtcNow.ToString('o');Checks=$script:Checks;Fixtures=$script:Fixture}|ConvertTo-Json -Depth 18|Set-Content -LiteralPath $report }
function Check($name,$expected,$actual,[bool]$proof=$true){
 $ok="$expected" -eq "$actual" -and $proof
 $script:Checks+=,[ordered]@{Scenario=$name;Expected=$expected;Actual=$actual;Status=$(if($ok){'PASS'}else{'FAIL'})}
 Save-Evidence
 Write-Output ("$($script:Checks[-1].Status): $name; actual=$actual")
}
function Api($m,$p,$b=$null,$t=''){Invoke-TestApi -Method $m -Path $p -Body $b -Token $t}
function Hash-Text([string]$value){$sha=[Security.Cryptography.SHA256]::Create();try{return [BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($value))).Replace('-','').ToLowerInvariant()}finally{$sha.Dispose()}}
# Sirf Testing ki tamam persisted rows hash karo; private values evidence mein nahi likhni.
$keys=@(Read-RegistrationSql @'
SELECT OBJECT_NAME(i.object_id) TableName,
 STRING_AGG(CONVERT(nvarchar(max),QUOTENAME(c.name)),',') WITHIN GROUP(ORDER BY ic.key_ordinal) KeyColumns
FROM sys.indexes i JOIN sys.tables t ON t.object_id=i.object_id
JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id
JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id
WHERE i.is_primary_key=1 AND ic.key_ordinal>0 AND t.is_ms_shipped=0
GROUP BY i.object_id ORDER BY TableName
'@)
if($keys.Count -lt 30){throw 'Complete Testing table keys required for mutation proof.'}
function Database-Snapshot {
 foreach($key in $keys){
  if($key.TableName -notmatch '^[A-Za-z_][A-Za-z0-9_]*$' -or $key.KeyColumns -notmatch '^\[[A-Za-z_][A-Za-z0-9_]*\](,\[[A-Za-z_][A-Za-z0-9_]*\])*$'){throw 'Unexpected metadata identifier'}
  $table='dbo.['+$key.TableName+']'
  $row=Read-RegistrationSql ('SELECT (SELECT * FROM '+$table+' ORDER BY '+$key.KeyColumns+' FOR JSON PATH,INCLUDE_NULL_VALUES) Payload,(SELECT COUNT_BIG(*) FROM '+$table+') [RowCount]')
  [pscustomobject][ordered]@{Table=$key.TableName;Rows=[long]$row.RowCount;Sha256=(Hash-Text $row.Payload)}
 }
}
function No-Edit($name,$path,$body,$token,$expected=403,$message='',$method='PUT'){
 $before=@(Database-Snapshot)
 $reply=Api $method $path $body $token
 $after=@(Database-Snapshot)
 $changed=@();foreach($old in $before){$current=$after|Where-Object Table -eq $old.Table;if($old.Rows -ne $current.Rows -or $old.Sha256 -ne $current.Sha256){$changed+=,$old.Table}}
 $ok=$reply.Status -eq $expected -and $changed.Count -eq 0 -and (!$message -or $reply.Data.message -ceq $message)
 $script:Checks+=,[ordered]@{Scenario=$name;Expected=$expected;Actual=$reply.Status;Status=$(if($ok){'PASS'}else{'FAIL'});MessageMatches=(!$message -or $reply.Data.message -ceq $message);DatabaseUnchanged=($changed.Count -eq 0);ChangedTables=$changed;Before=$before;After=$after}
 Save-Evidence;Write-Output ("$($script:Checks[-1].Status): $name; HTTP $($reply.Status); changed tables=$($changed.Count)")
}
function Account {
 $r=Test-SignupAttempt (New-RegistrationBody) 200
 if(!$r.OK){throw 'Synthetic signup failed'}
 $script:Fixture.Users+=,$r.Reply.Data.userId
 @{Id=$r.Reply.Data.userId;Token=$r.Reply.Data.accessToken}
}
function Publish($body){$r=Api POST '/api/driver/rides' $body $dt;if($r.Status -ne 201){throw ('Publish fixture HTTP '+$r.Status)};$script:Fixture.Rides+=,$r.Data.rideShareId;return $r.Data}
function New-Plan($body,$token){$r=Api POST '/api/rider/trip-plans' $body $token;if($r.Status -ne 201){throw ('Plan fixture HTTP '+$r.Status)};$script:Fixture.Plans+=,$r.Data.tripPlanId;return $r.Data}
function Driver-Edit($name,$id,$token=$dt){$body=$ride.Clone();$body.origin='Forbidden changed origin';$body.availableSeats=3;$body.luggageCapacity=2;$body.detourToleranceKm=3;$body.departureTime=[DateTimeOffset]::UtcNow.AddHours(4).ToString('o');$body.rowVersion=(Api GET "/api/driver/rides/$id" $null $dt).Data.rowVersion;No-Edit $name "/api/driver/rides/$id" $body $token 403 $driverMessage}
function Rider-Edit($name,$id,$token=$rt){$body=$plan.Clone();$body.origin='Forbidden changed origin';$body.luggageBags=2;$body.requiredSeats=2;No-Edit $name "/api/rider/trip-plans/$id" $body $token 403 $riderMessage}
function Agreement($match){$a=@{};foreach($p in $match.preferenceAgreement.PSObject.Properties){$a[$p.Name]=$p.Value};return $a}
function Find-Match($planId,$rideId,$token){$r=Api GET "/api/matching/rider/$planId/rides" $null $token;if($r.Status -ne 200){throw 'Matching fixture failed'};return @($r.Data.matches|Where-Object rideShareId -eq $rideId)[0]}
# Expiry sirf isi run ki apni synthetic rows par seed karo; API protections change nahi hotin.
function Seed-Expired($table,$id,$owner){
 if(($table -eq 'RideShare' -and $script:Fixture.Rides -notcontains $id) -or ($table -eq 'RiderTripPlan' -and $script:Fixture.Plans -notcontains $id)){throw 'Own fixture required'}
 $cn=[System.Data.SqlClient.SqlConnection]::new($env:HUMRAH_TEST_CONNECTION)
 try{$cn.Open();if($cn.Database -ne 'fyp_Humrah_Test'){throw 'Unsafe database'};$cmd=$cn.CreateCommand()
 if($table -eq 'RideShare'){$cmd.CommandText='UPDATE dbo.RideShare SET DepartureTime=DATEADD(hour,-1,GETUTCDATE()) WHERE RideShareId=@id AND DriverUserId=@owner'}else{$cmd.CommandText='UPDATE dbo.RiderTripPlan SET DepartureWindowStart=DATEADD(hour,-2,GETUTCDATE()),DepartureWindowEnd=DATEADD(hour,-1,GETUTCDATE()),ExpiresAt=DATEADD(hour,-1,GETUTCDATE()) WHERE TripPlanId=@id AND UserId=@owner'}
 $null=$cmd.Parameters.AddWithValue('@id',$id);$null=$cmd.Parameters.AddWithValue('@owner',$owner);if($cmd.ExecuteNonQuery() -ne 1){throw 'Expiry fixture must update exactly one own row'}
 $script:Fixture.SetupChanges+=,@{Table=$table;Id=$id;Change='Own fresh fixture expiry timestamps only'};$cmd.Dispose()
 }finally{$cn.Dispose()}
}
try{
 $d=Account;$r=Account;$x=Account;$dt=$d.Token;$rt=$r.Token;$xt=$x.Token
 Check 'Driver mode remains available' 204 (Api PUT '/api/profile/mode' @{mode='Driver'} $dt).Status
 $tokens=$null;$errors=$null;$ast=[Management.Automation.Language.Parser]::ParseFile("$PSScriptRoot/Batch02-03-Verification.ps1",[ref]$tokens,[ref]$errors)
 foreach($fn in $ast.FindAll({param($n)$n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -in 'DriverFields','DriverSubmit'},$false)){. ([scriptblock]::Create($fn.Extent.Text))}
 $png=[Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aVh8AAAAASUVORK5CYII=')
 $files='CnicFront','CnicBack','IdentityPhoto','DrivingLicenseImage','VehicleRegistrationDocument','VehicleFrontPhoto','VehicleRearPhoto','VehicleSidePhoto'
 Check 'Existing multipart demo verification' 200 (DriverSubmit (DriverFields ('QA'+[guid]::NewGuid().ToString('N').Substring(0,10))) $dt)
 $vehicle=(Read-RegistrationSql 'SELECT VehicleId FROM dbo.Vehicle WHERE UserId=@u AND IsVerified=1' @{u=$d.Id}).VehicleId
 if(!$vehicle){throw 'Verified fixture vehicle missing'}
 $smoke=(Read-RegistrationSql "SELECT PreferenceId FROM dbo.Preference WHERE PreferenceCode='JOURNEY_SMOKING_ALLOWED'").PreferenceId
 $prefs=@(@{preferenceId=$smoke;booleanValue=$false;allowCompromise=$false})
 $pickup=@{latitude=33.5973;longitude=73.0551};$drop=@{latitude=33.6087;longitude=73.0699}
 $route=Api POST '/api/routing/routes' @{pickup=$pickup;destination=$drop;includeAlternatives=$false} $dt
 Check 'Existing local routing' 200 $route.Status
 $geometry=@($route.Data.routes)[0].geometry.coordinates
 if(!$geometry){throw 'Trusted geometry missing'}
 $mid=$geometry[[int]($geometry.Count/2)];$point=@{longitude=$mid[0];latitude=$mid[1]}
 $stopped=Api POST '/api/routing/routes' @{pickup=$pickup;destination=$drop;stopovers=@($point);baselineRouteIndex=0;includeAlternatives=$false} $dt
 Check 'Existing waypoint routing' 200 $stopped.Status
 $departure=[DateTimeOffset]::UtcNow.AddHours(1)
 $ride=@{vehicleId=$vehicle;origin='Lecture83A pickup';destination='Lecture83A destination';pickup=$pickup;dropOff=$drop;rideMode='Scheduled';departureTime=$departure.ToString('o');selectedRouteIndex=0;baselineRouteIndex=0;selectedRouteCoordinates=@($stopped.Data.routes)[0].geometry.coordinates;stopovers=@(@{locationName='Lecture83A optional waypoint';location=$point});availableSeats=2;luggageCapacity=1;detourToleranceKm=2;preferences=$prefs}
 $plan=@{origin=$ride.origin;destination=$ride.destination;pickup=$pickup;dropOff=$drop;tripMode='Scheduled';departureWindowStart=$departure.AddMinutes(-1).ToString('o');departureWindowEnd=$departure.AddMinutes(30).ToString('o');requiredSeats=1;luggageBags=0;preferences=$prefs;riderLocationFlexibilityMeters=500}
 $firstRide=Publish $ride;$firstPlan=New-Plan $plan $rt
 Check 'Publish ride with stored waypoint' $true ($firstRide.rideShareId -gt 0)
 Driver-Edit 'Owner scheduled ride edit rejected with zero mutations' $firstRide.rideShareId
 Rider-Edit 'Owner scheduled plan edit rejected with zero mutations' $firstPlan.tripPlanId
 Driver-Edit 'Unrelated user ride edit rejected with zero mutations' $firstRide.rideShareId $xt
 Rider-Edit 'Unrelated user plan edit rejected with zero mutations' $firstPlan.tripPlanId $xt
 $validRide=$ride.Clone();$validRide.rowVersion=$firstRide.rowVersion
 No-Edit 'Unauthenticated ride edit rejected' "/api/driver/rides/$($firstRide.rideShareId)" $validRide '' 401
 No-Edit 'Unauthenticated trip edit rejected' "/api/rider/trip-plans/$($firstPlan.tripPlanId)" $plan '' 401
 No-Edit 'Invalid driver DTO rejected before action' "/api/driver/rides/$($firstRide.rideShareId)" @{} $dt 400
 No-Edit 'Invalid rider DTO rejected before action' "/api/rider/trip-plans/$($firstPlan.tripPlanId)" @{} $rt 400
 $badVersion=$validRide.Clone();$badVersion.rowVersion='not-base64!'
 No-Edit 'Invalid RowVersion JSON rejected without mutation' "/api/driver/rides/$($firstRide.rideShareId)" $badVersion $dt 400
 No-Edit 'Abandoned limited PATCH remains absent' "/api/driver/rides/$($firstRide.rideShareId)/details" @{} $dt 404 '' 'PATCH'
 No-Edit 'Unexposed direct PATCH cannot bypass rule' "/api/driver/rides/$($firstRide.rideShareId)" $validRide $dt 405 '' 'PATCH'
 $instant=$ride.Clone();$instant.rideMode='Instant';$instant.Remove('departureTime');$ir=Publish $instant
 Driver-Edit 'Owner Instant ride edit rejected' $ir.rideShareId
 $ip=$plan.Clone();$ip.tripMode='Instant';$ip.Remove('departureWindowStart');$ip.Remove('departureWindowEnd');$ip.Remove('expiresAt');$it=New-Plan $ip $rt
 Rider-Edit 'Owner Instant plan edit rejected' $it.tripPlanId
 $expiredRide=Publish $ride;Seed-Expired 'RideShare' $expiredRide.rideShareId $d.Id
 Driver-Edit 'Owner expired ride edit rejected' $expiredRide.rideShareId
 $expiredPlan=New-Plan $plan $rt;Seed-Expired 'RiderTripPlan' $expiredPlan.tripPlanId $r.Id
 Rider-Edit 'Owner expired plan edit rejected' $expiredPlan.tripPlanId
 $oldRide=$firstRide.rideShareId
 Check 'Permitted ride cancellation unchanged' 200 (Api PATCH "/api/driver/rides/$oldRide/cancel" @{rowVersion=(Api GET "/api/driver/rides/$oldRide" $null $dt).Data.rowVersion} $dt).Status
 Driver-Edit 'Owner cancelled ride edit rejected' $oldRide
 $newRide=Publish $ride
 Check 'Cancel and republish has distinct ride ID and retained history' $true ($newRide.rideShareId -ne $oldRide -and (Read-RegistrationSql 'SELECT RideStatus FROM dbo.RideShare WHERE RideShareId=@id' @{id=$oldRide}).RideStatus -eq 'Cancelled')
 $oldPlan=$firstPlan.tripPlanId
 Check 'Permitted trip cancellation unchanged' 200 (Api PATCH "/api/rider/trip-plans/$oldPlan/cancel" $null $rt).Status
 Rider-Edit 'Owner cancelled plan edit rejected' $oldPlan
 $newPlan=New-Plan $plan $rt
 Check 'Cancel and create plan has distinct ID and retained history' $true ($newPlan.tripPlanId -ne $oldPlan -and (Read-RegistrationSql 'SELECT PlanStatus FROM dbo.RiderTripPlan WHERE TripPlanId=@id' @{id=$oldPlan}).PlanStatus -eq 'Cancelled')
 $matches=Api GET "/api/matching/rider/$($newPlan.tripPlanId)/rides" $null $rt
 Check 'Cancelled ride excluded and republished ride matchable' 200 $matches.Status (@($matches.Data.matches|Where-Object rideShareId -eq $oldRide).Count -eq 0 -and @($matches.Data.matches|Where-Object rideShareId -eq $newRide.rideShareId).Count -eq 1)
 $dm=Api GET "/api/matching/driver/$($newRide.rideShareId)/riders" $null $dt
 Check 'Cancelled plan excluded and new plan matchable' 200 $dm.Status (@($dm.Data.matches|Where-Object tripPlanId -eq $oldPlan).Count -eq 0 -and @($dm.Data.matches|Where-Object tripPlanId -eq $newPlan.tripPlanId).Count -eq 1)
 $match=Find-Match $newPlan.tripPlanId $newRide.rideShareId $rt;if(!$match){throw 'Republished match missing'};$agree=Agreement $match
 $request=Api POST '/api/ride-requests' @{rideShareId=$newRide.rideShareId;tripPlanId=$newPlan.tripPlanId;rideRowVersion=$match.rideRowVersion;acceptedPreferenceAgreement=$agree;maximumAcceptedAmount=$match.fare.maximumAmount} $rt
 Check 'Existing rider request remains available' 201 $request.Status
 $requestId=$request.Data.requestId;$script:Fixture.Requests+=,$requestId
 Driver-Edit 'Ride with pending request cannot be edited' $newRide.rideShareId
 Rider-Edit 'Plan with pending request cannot be edited' $newPlan.tripPlanId
 $booking=Api POST "/api/bookings/requests/$requestId/accept" @{rideRowVersion=$match.rideRowVersion;acceptedPreferenceAgreement=$agree} $dt
 Check 'Existing request acceptance and booking creation' 200 $booking.Status
 $bid=$booking.Data.bookingId;$script:Fixture.Bookings+=,$bid;if(!$bid){throw 'Booking fixture missing'}
 Check 'Existing seat allocation' 1 (Read-RegistrationSql 'SELECT COUNT(*) N FROM dbo.RideSeat WHERE BookingId=@b AND RideShareId=@r' @{b=$bid;r=$newRide.rideShareId}).N
 Driver-Edit 'Ride with confirmed booking cannot be edited' $newRide.rideShareId
 Rider-Edit 'Matched plan with confirmed booking cannot be edited' $newPlan.tripPlanId
 Check 'Booking Details driver read' 200 (Api GET "/api/bookings/$bid" $null $dt).Status
 Check 'Booking Details rider read' 200 (Api GET "/api/bookings/$bid" $null $rt).Status
 Check 'Booking Details unrelated user rejected' 404 (Api GET "/api/bookings/$bid" $null $xt).Status
 $near=[DateTimeOffset]::UtcNow.AddMinutes(2);$nearRide=$ride.Clone();$nearRide.departureTime=$near.ToString('o');$nr=Publish $nearRide
 $nearPlan=$plan.Clone();$nearPlan.departureWindowStart=$near.AddMinutes(-1).ToString('o');$nearPlan.departureWindowEnd=$near.AddMinutes(30).ToString('o');$np=New-Plan $nearPlan $xt
 $drivers=Api GET "/api/matching/driver/$($nr.rideShareId)/riders" $null $dt
 $im=@($drivers.Data.matches|Where-Object tripPlanId -eq $np.tripPlanId)[0];Check 'Driver matching remains available' 200 $drivers.Status ([bool]$im);if(!$im){throw 'Invitation match missing'};$ia=Agreement $im
 $inv=Api POST '/api/ride-requests' @{rideShareId=$nr.rideShareId;tripPlanId=$np.tripPlanId;rideRowVersion=$im.rideRowVersion;acceptedPreferenceAgreement=$ia} $dt
 Check 'Existing driver invitation remains available' 201 $inv.Status;$script:Fixture.Requests+=,$inv.Data.requestId
 $ib=Api POST "/api/bookings/requests/$($inv.Data.requestId)/accept" @{rideRowVersion=$im.rideRowVersion;acceptedPreferenceAgreement=$ia;maximumAcceptedAmount=$im.fare.maximumAmount} $xt
 Check 'Existing invitation acceptance' 200 $ib.Status;$script:Fixture.Bookings+=,$ib.Data.bookingId
 $life="/api/rides/$($nr.rideShareId)/lifecycle"
 Check 'Existing start journey' 200 (Api POST "$life/start" $null $dt).Status
 Driver-Edit 'In-progress ride edit rejected' $nr.rideShareId
 Rider-Edit 'Plan attached to in-progress booking edit rejected' $np.tripPlanId $xt
 foreach($step in 'arrive','pickup','drop-off'){Check ("Existing journey "+$step) 200 (Api POST "$life/bookings/$($ib.Data.bookingId)/$step" $null $dt).Status}
 Check 'Existing journey completion with optional waypoint' 200 (Api POST "$life/complete" $null $dt).Status
 Driver-Edit 'Completed ride edit rejected' $nr.rideShareId
 Rider-Edit 'Plan attached to completed booking edit rejected' $np.tripPlanId $xt
 $fare=Read-RegistrationSql 'SELECT FinalAmount,LockedAmount,MaximumAcceptedAmount FROM dbo.RideCostCalculation WHERE RequestId=@r' @{r=$inv.Data.requestId}
 Check 'Accepted financial ceilings and final contribution preserved' $true ($null -ne $fare.FinalAmount -and $fare.FinalAmount -ge 0 -and $fare.FinalAmount -le $fare.LockedAmount -and $fare.FinalAmount -le $fare.MaximumAcceptedAmount)
 $g=Api POST '/api/groups' @{groupName='Lecture83A synthetic group'} $dt;Check 'Existing group creation' 200 $g.Status
 $gb=$ride.Clone();$gb.groupId=$g.Data.groupId;$gb.visibility='GroupOnly';$gr=Publish $gb
 Check 'Existing group publication remains available' $true ($gr.groupId -eq $g.Data.groupId -and $gr.visibility -eq 'GroupOnly')
 Driver-Edit 'Group ride edit rejected' $gr.rideShareId
 Check 'Cancelled ride history remains readable' 200 (Api GET "/api/driver/rides/$oldRide" $null $dt).Status
 Check 'Cancelled trip history remains readable' 200 (Api GET "/api/rider/trip-plans/$oldPlan" $null $rt).Status
 Check 'Completed booking history remains readable' 200 (Api GET "/api/bookings/$($ib.Data.bookingId)" $null $xt).Status
}catch{
 $script:Checks+=,[ordered]@{Scenario='Remaining fixture workflow';Expected='completed';Actual=$_.Exception.GetType().Name;Status='BLOCKED';Line=$_.InvocationInfo.ScriptLineNumber;Reason=$_.Exception.Message}
 Save-Evidence;Write-Output ('BLOCKED: workflow stopped at line '+$_.InvocationInfo.ScriptLineNumber+' ('+$_.Exception.GetType().Name+')')
}finally{Save-Evidence;$script:Client.Dispose()}
Write-Output ('Evidence: '+$report)
if(@($script:Checks|Where-Object {$_.Status -ne 'PASS'}).Count -gt 0){exit 1}
