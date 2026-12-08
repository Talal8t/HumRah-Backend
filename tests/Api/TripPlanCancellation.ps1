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
$published = Api POST '/api/driver/rides' $ride $dt
if ($published.Status -ne 201) { throw "Publish: HTTP $($published.Status)" }
$id = $published.Data.rideShareId
$planBody = @{origin=$ride.origin;destination=$ride.destination;pickup=$pickup;dropOff=$drop;requiredSeats=1;luggageBags=0;tripMode='Scheduled';departureWindowStart=$departure.AddMinutes(-1).ToString('o');departureWindowEnd=$departure.AddMinutes(30).ToString('o');preferences=$prefs}
function Expect($Name, $Actual, $Expected) {
    if ($Actual -ne $Expected) { throw "$Name expected $Expected, got $Actual" }
    "PASS $Name"
}
function PlanStatus($PlanId) {
    (Read-RegistrationSql 'SELECT PlanStatus FROM dbo.RiderTripPlan WHERE TripPlanId=@id' @{id=$PlanId}).PlanStatus
}
function RequestStatus($RequestId) {
    (Read-RegistrationSql 'SELECT RequestStatus FROM dbo.RideRequest WHERE RequestId=@id' @{id=$RequestId}).RequestStatus
}
function CheckRequestNotice($RequestId, $Action, $RecipientId) {
    $result = Read-RegistrationSql 'SELECT COUNT(*) Notices FROM dbo.Notification WHERE DedupKey=@key AND UserId=@user' @{key="request:${RequestId}:$Action";user=$RecipientId}
    Expect "Request $Action notification persisted once" $result.Notices 1
}
function NewPlan {
    $reply = Api POST '/api/rider/trip-plans' $planBody $rt
    if ($reply.Status -ne 201) { throw "Plan fixture: HTTP $($reply.Status)" }
    $reply.Data.tripPlanId
}
function NewRequest($PlanId, $Sender) {
    $search = Api GET "/api/matching/rider/$PlanId/rides" $null $rt
    $match = $search.Data.matches | Where-Object rideShareId -eq $id
    if (!$match.fare) { throw "Missing fare for request fixture, HTTP $($search.Status)" }
    $agreement = @{}
    foreach ($entry in $match.preferenceAgreement.PSObject.Properties) { $agreement[$entry.Name] = $entry.Value }
    $body = @{rideShareId=$id;tripPlanId=$PlanId;rideRowVersion=$match.rideRowVersion;acceptedPreferenceAgreement=$agreement}
    # Invitation banate waqt driver rider ki fare consent nahi de sakta.
    if ($Sender -eq $rt) { $body.maximumAcceptedAmount = $match.fare.maximumAmount }
    $reply = Api POST '/api/ride-requests' $body $Sender
    if ($reply.Status -ne 201) { throw "Request fixture: HTTP $($reply.Status), $($reply.Data.message)" }
    @{ Id=$reply.Data.requestId; Acceptance=@{rideRowVersion=$match.rideRowVersion;acceptedPreferenceAgreement=$agreement} }
}
function Cancel($PlanId, $Token) { Api PATCH "/api/rider/trip-plans/$PlanId/cancel" $null $Token }

$tid = NewPlan
Expect 'Unauthorized user cannot cancel' (Cancel $tid $dt).Status 404
Expect 'Unauthorized operation leaves plan active' (PlanStatus $tid) 'Active'
Expect 'Cancellation without requests' (Cancel $tid $rt).Status 200
Expect 'Repeated cancellation' (Cancel $tid $rt).Status 200
Expect 'Cancelled state persisted' (PlanStatus $tid) 'Cancelled'

$tid = NewPlan
$request = NewRequest $tid $rt
Expect 'Reject fixture request' (Api PATCH "/api/ride-requests/$($request.Id)/reject" $null $dt).Status 200
Expect 'Editing is disabled even with historical requests' (Api PUT "/api/rider/trip-plans/$tid" $planBody $rt).Status 403
Expect 'Cancel trip with rejected request' (Cancel $tid $rt).Status 200
Expect 'Rejection preserved' (RequestStatus $request.Id) 'Rejected'

$tid = NewPlan
$request = NewRequest $tid $rt
Expect 'Cancel trip with outgoing request' (Cancel $tid $rt).Status 200
Expect 'Outgoing request withdrawn' (RequestStatus $request.Id) 'Cancelled'
Expect 'Repeated cancellation with request history' (Cancel $tid $rt).Status 200
CheckRequestNotice $request.Id 'cancelled' $d.id
Expect 'Cancelled plan cannot be accepted' (Api POST "/api/bookings/requests/$($request.Id)/accept" $request.Acceptance $dt).Status 409

$tid = NewPlan
$request = NewRequest $tid $dt
Expect 'Cancel trip with incoming invitation' (Cancel $tid $rt).Status 200
Expect 'Incoming invitation declined' (RequestStatus $request.Id) 'Rejected'
CheckRequestNotice $request.Id 'rejected' $d.id

$tid = NewPlan
$request = NewRequest $tid $rt
$accepted = Api POST "/api/bookings/requests/$($request.Id)/accept" $request.Acceptance $dt
Expect 'Booking fixture confirmed' $accepted.Status 200
$booking = $accepted.Data.bookingId
Expect 'Cancel trip with confirmed booking' (Cancel $tid $rt).Status 200
Expect 'Accepted request cancelled' (RequestStatus $request.Id) 'Cancelled'
$state = Read-RegistrationSql @'
SELECT b.BookingStatus,c.CalculationStatus,c.CurrentAmount,
  (SELECT COUNT(*) FROM dbo.RideSeat s WHERE s.BookingId=b.BookingId) Allocated,
  (SELECT COUNT(*) FROM dbo.Stopover s WHERE s.BookingId=b.BookingId) Stops
FROM dbo.RideBooking b JOIN dbo.RideCostCalculation c ON c.RequestId=b.RequestId
WHERE b.BookingId=@id
'@ @{id=$booking}
Expect 'Booking history retained as cancelled' $state.BookingStatus 'Cancelled'
Expect 'Fare cancelled' $state.CalculationStatus 'Cancelled'
Expect 'Fare charge zero' $state.CurrentAmount 0
Expect 'Seat released' $state.Allocated 0
Expect 'Passenger stops removed' $state.Stops 0

$tid = NewPlan
$request = NewRequest $tid $rt
$go = [DateTime]::UtcNow.AddSeconds(4)
$run = {
    param($Common, $Go, $Method, $Path, $Body, $Token)
    . $Common
    while ([DateTime]::UtcNow -lt $Go) { Start-Sleep -Milliseconds 25 }
    (Invoke-TestApi -Method $Method -Path $Path -Body $Body -Token $Token).Status
}
$jobs = @()
try {
    $common = Join-Path $PSScriptRoot 'Common.ps1'
    $jobs += Start-Job -ScriptBlock $run -ArgumentList $common,$go,'POST',"/api/bookings/requests/$($request.Id)/accept",$request.Acceptance,$dt
    $jobs += Start-Job -ScriptBlock $run -ArgumentList $common,$go,'PATCH',"/api/rider/trip-plans/$tid/cancel",$null,$rt
    if (@($jobs | Wait-Job -Timeout 45 | Where-Object State -eq 'Completed').Count -ne 2) { throw 'Concurrent requests did not finish' }
    $acceptStatus = Receive-Job $jobs[0]
    $cancelStatus = Receive-Job $jobs[1]
    if ($acceptStatus -notin 200,409 -or $cancelStatus -notin 200,409 -or
        ($acceptStatus -ne 200 -and $cancelStatus -ne 200)) { throw "Race acceptance $acceptStatus, cancellation $cancelStatus" }
    if ($cancelStatus -eq 409) { Expect 'Retry cancellation after acceptance contention' (Cancel $tid $rt).Status 200 }
    "PASS Race acceptance HTTP $acceptStatus, cancellation HTTP $cancelStatus"
    Expect 'Race ends with cancelled trip' (PlanStatus $tid) 'Cancelled'
    Expect 'Race ends with cancelled request' (RequestStatus $request.Id) 'Cancelled'
    $remaining = Read-RegistrationSql "SELECT COUNT(*) ActiveBookings FROM dbo.RideBooking WHERE RequestId=@id AND BookingStatus <> 'Cancelled'" @{id=$request.Id}
    Expect 'Race leaves no active booking' $remaining.ActiveBookings 0
} finally {
    if ($jobs) { $jobs | Remove-Job -Force }
}
