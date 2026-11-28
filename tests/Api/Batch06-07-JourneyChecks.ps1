param([ValidateSet('Before','Active','After')][string]$Stage)
# Fixture parent ne HTTP se ride aur booking banayi hai. SQL sirf read-back ke liye hai.
$track="/api/rides/$id/tracking"
$life="/api/rides/$id/lifecycle"
$chat="/api/messages/rides/$id/bookings/$booking"
$config=Get-Content "$PSScriptRoot/../../fyp_Humrah/appsettings.json" -Raw|ConvertFrom-Json
$options=$config.Tracking
if(!$options){$options=@{MaximumAccuracyMeters=100;MaximumFutureSeconds=5;StaleLocationSeconds=30}}
if($Stage -eq 'Before'){
    Check 'Lifecycle foreign start' 404 (Api POST "$life/start" $null $rt).Status
    Check 'Anonymous tracking read' 401 (Api GET $track).Status
    Check 'Anonymous messaging' 401 (Api GET $chat).Status
    Check 'Anonymous notification list' 401 (Api GET '/api/notifications').Status
    function NegotiateStatus($token){
        $null=Assert-TestListener
        $m=[Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::Post,"$script:TestBaseUrl/hubs/humrah/negotiate?negotiateVersion=1")
        try{
            if($token){$m.Headers.Authorization=[Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$token)}
            $reply=$script:Client.SendAsync($m).GetAwaiter().GetResult()
            try{[int]$reply.StatusCode}finally{$reply.Dispose()}
        }finally{$m.Dispose()}
    }
    Check 'Anonymous SignalR negotiation' 401 (NegotiateStatus '')
    Check 'Invalid JWT SignalR negotiation' 401 (NegotiateStatus 'invalid-token')
    Check 'Authenticated SignalR negotiation' 200 (NegotiateStatus $rt)
    Check 'Driver sharing before start is denied' 409 (Api PUT "$track/sharing" @{enabled=$true} $dt).Status
    Check 'Confirmed rider shares before start' 200 (Api PUT "$track/sharing" @{enabled=$true;bookingId=$booking} $rt).Status
}
if($Stage -eq 'Active'){
    Check 'Repeat lifecycle start' 200 (Api POST "$life/start" $null $dt).Status ((Read-RegistrationSql "SELECT COUNT(*) AS N FROM dbo.RideEvent WHERE RideShareId=@id AND EventType='RideStarted'" @{id=$id}).N -eq 1)
    Check 'Premature completion' 409 (Api POST "$life/complete" $null $dt).Status
    Check 'Pickup before arrival' 409 (Api POST "$life/bookings/$booking/pickup" $null $dt).Status
    Check 'Drop-off before pickup' 409 (Api POST "$life/bookings/$booking/drop-off" $null $dt).Status
    Check 'Driver enables sharing after start' 200 (Api PUT "$track/sharing" @{enabled=$true} $dt).Status
    $point=@($geometry)[0]
    $sample=@{latitude=$point[1];longitude=$point[0];accuracyMeters=$options.MaximumAccuracyMeters;headingDegrees=0;speedKmh=0;capturedAt=[DateTimeOffset]::UtcNow.ToString('o')}
    Check 'Publish driver GPS and persist latest coordinates' 200 (Api POST "$track/location" $sample $dt).Status ((Read-RegistrationSql 'SELECT Latitude,Longitude FROM dbo.RideLiveStatus WHERE RideShareId=@id AND UserId=@u' @{id=$id;u=$d.id}).Latitude -eq [math]::Round([decimal]$point[1],6))
    Check 'Duplicate GPS capture rejected' 409 (Api POST "$track/location" $sample $dt).Status
    foreach($case in @(@{K='latitude';V=91},@{K='longitude';V=181},@{K='accuracyMeters';V=($options.MaximumAccuracyMeters+1)},@{K='headingDegrees';V=360},@{K='speedKmh';V=251},@{K='capturedAt';V=[DateTimeOffset]::UtcNow.AddSeconds($options.MaximumFutureSeconds+60).ToString('o')},@{K='capturedAt';V=[DateTimeOffset]::UtcNow.AddSeconds(-$options.StaleLocationSeconds-60).ToString('o')})){
        $bad=$sample.Clone();$bad[$case.K]=$case.V
        Check "Invalid GPS $($case.K)" 400 (Api POST "$track/location" $bad $dt).Status
    }
    $sample.bookingId=$booking;$sample.accuracyMeters=10;$sample.capturedAt=[DateTimeOffset]::UtcNow.ToString('o')
    Check 'Rider GPS saved to own booking' 200 (Api POST "$track/location" $sample $rt).Status ((Read-RegistrationSql 'SELECT LocationSharingEnabled FROM dbo.RideLiveStatus WHERE RideShareId=@id AND BookingId=@b AND UserId=@u' @{id=$id;b=$booking;u=$r.id}).LocationSharingEnabled)
    Check 'Unrelated account cannot read tracking' 404 (Api GET $track $null $waiting.token).Status
    Check 'ETA requires navigation-quality GPS' 409 (Api POST "$track/pickup-eta/refresh" $null $dt).Status
    $sample.Remove('bookingId');$sample.capturedAt=[DateTimeOffset]::UtcNow.ToString('o')
    Check 'Accurate driver sample for ETA and navigation' 200 (Api POST "$track/location" $sample $dt).Status
    . "$PSScriptRoot/Final-ShareChecks.ps1" Active
    Check 'ETA refresh' 200 (Api POST "$track/pickup-eta/refresh" $null $dt).Status
    $etaRow=Read-RegistrationSql 'SELECT DriverDistanceToPickupKm,DriverEtaToPickupMinutes,CalculatedAt FROM dbo.BookingPickupEstimate WHERE BookingId=@b' @{b=$booking}
    Check 'Near pickup ETA persists a short driver leg' $true ($etaRow.CalculatedAt -ne $null -and $etaRow.DriverDistanceToPickupKm -ge 0 -and $etaRow.DriverDistanceToPickupKm -lt 0.2)
    Check 'Participant ETA read' 200 (Api GET "$track/pickup-eta" $null $rt).Status
    Check 'Foreign ETA read' 404 (Api GET "$track/pickup-eta" $null $waiting.token).Status
    Check 'Navigation process' 200 (Api POST "$track/navigation/process" $null $dt).Status
    Check 'Navigation read by driver' 200 (Api GET "$track/navigation" $null $dt).Status
    Check 'Foreign navigation read' 404 (Api GET "$track/navigation" $null $waiting.token).Status
    . "$PSScriptRoot/Batch07-SignalR.ps1"
    Check 'Driver conversation list' 200 (Api GET '/api/messages/conversations' $null $dt).Status
    Check 'Empty text' 400 (Api POST $chat @{clientMessageId=[Guid]::NewGuid().ToString();messageText=''} $dt).Status
    Check 'Blank text' 400 (Api POST $chat @{clientMessageId=[Guid]::NewGuid().ToString();messageText=' '} $dt).Status
    Check 'Oversize text' 400 (Api POST $chat @{clientMessageId=[Guid]::NewGuid().ToString();messageText=('z'*501)} $dt).Status
    Check 'Foreign chat read' 404 (Api GET $chat $null $waiting.token).Status
    $send=Api POST $chat @{clientMessageId=[Guid]::NewGuid().ToString();messageText=('z'*500)} $dt
    Check 'Driver sends maximum length text to booked rider' 200 $send.Status ($send.Data.recipientUserId -eq $r.id)
    Check 'Rider replies to driver' 200 (Api POST $chat @{clientMessageId=[Guid]::NewGuid().ToString();messageText='Synthetic acknowledgement'} $rt).Status
    $page=Api GET ($chat+'?take=1') $null $rt
    Check 'History cursor page' 200 $page.Status (@($page.Data.items).Count -eq 1 -and $page.Data.hasMore)
    if($send.Data.messageId){
        Check 'Rider read receipt persists' 204 (Api PATCH "$chat/read" @{throughMessageId=$send.Data.messageId} $rt).Status ([bool](Read-RegistrationSql 'SELECT ReadAt FROM dbo.RideMessage WHERE MessageId=@id' @{id=$send.Data.messageId}).ReadAt)
    }
    $notification=Read-RegistrationSql 'SELECT TOP (1) NotificationId FROM dbo.Notification WHERE UserId=@u AND BookingId=@b ORDER BY NotificationId DESC' @{u=$r.id;b=$booking}
    $nid=$notification.NotificationId
    if($nid){
        Check 'Own notification read' 200 (Api GET "/api/notifications/$nid" $null $rt).Status
        Check 'Other account cannot read private notice' 404 (Api GET "/api/notifications/$nid" $null $waiting.token).Status
        Check 'Notification page' 200 (Api GET '/api/notifications?take=1' $null $rt).Status
        Check 'Notification unread-count' 200 (Api GET '/api/notifications/unread-count' $null $rt).Status
        $ack=Api PATCH "/api/notifications/$nid/acknowledge" $null $rt
        $nr=Read-RegistrationSql 'SELECT IsRead,AcknowledgedAt FROM dbo.Notification WHERE NotificationId=@id' @{id=$nid}
        Check 'ACK persists without marking read' 204 $ack.Status ($nr.AcknowledgedAt -ne $null -and !$nr.IsRead)
        Check 'Mark one notification read' 204 (Api PATCH "/api/notifications/$nid/read" $null $rt).Status ((Read-RegistrationSql 'SELECT IsRead FROM dbo.Notification WHERE NotificationId=@id' @{id=$nid}).IsRead)
        Check 'Mark all notifications read' 204 (Api PATCH '/api/notifications/read-all' $null $rt).Status
    }else{Check 'Persisted booking notification exists' $true $false}
    Check 'Rider opt-out clears coordinates' 200 (Api PUT "$track/sharing" @{enabled=$false;bookingId=$booking} $rt).Status ($null -eq (Read-RegistrationSql 'SELECT Latitude FROM dbo.RideLiveStatus WHERE BookingId=@b AND UserId=@u' @{b=$booking;u=$r.id}).Latitude)
}
if($Stage -eq 'After'){
    . "$PSScriptRoot/Final-ShareChecks.ps1" After
    Check 'Terminal conversation remains readable' 200 (Api GET $chat $null $rt).Status
    Check 'Terminal conversation rejects new text' 409 (Api POST $chat @{clientMessageId=[Guid]::NewGuid().ToString();messageText='Synthetic late message'} $rt).Status
    Check 'Completed tracking has no stored coordinates' 0 (Read-RegistrationSql 'SELECT COUNT(*) AS N FROM dbo.RideLiveStatus WHERE RideShareId=@id AND Latitude IS NOT NULL' @{id=$id}).N
    $fareProof=Read-RegistrationSql 'SELECT TOP (1) FinalAmount,LockedAmount,MaximumAcceptedAmount FROM dbo.RideCostCalculation WHERE RequestId=@id AND FinalAmount IS NOT NULL' @{id=$requestId}
    Check 'Completed fare persisted without exceeding accepted cap' $true ($fareProof.FinalAmount -ne $null -and $fareProof.FinalAmount -ge 0 -and $fareProof.FinalAmount -le $fareProof.MaximumAcceptedAmount -and $fareProof.FinalAmount -le $fareProof.LockedAmount)
}

