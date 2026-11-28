param([switch]$IsolationVerified,[switch]$CutoverVerified,[Parameter(Mandatory)][string]$FixturePath,
 [ValidateSet('BeforeRestart','AfterRestart','ConcurrencyAndTerminal')][string]$Phase='BeforeRestart',[switch]$CompleteFixture)
$ErrorActionPreference='Stop'
if(!$IsolationVerified -or !$CutoverVerified){throw 'Approved Testing schema and explicit coordinated API cutover required.'}
if((git -C "$PSScriptRoot/../.." branch --show-current) -ne 'main'){throw 'main required'}
. "$PSScriptRoot/Common.ps1"
. "$PSScriptRoot/Registration.Db.ps1"
Assert-RegistrationIsolation
# Secrets sirf current Windows account ki DPAPI-protected fixture mein; output mein nahi.
$secure=ConvertTo-SecureString ((Get-Content -Raw -LiteralPath $FixturePath).Trim())
$f=([PSCredential]::new('fixture',$secure).GetNetworkCredential().Password)|ConvertFrom-Json
foreach($sql in 'Verify-09B-ProposedMessageClientId.sql','Verify-11A-ProposedMessageIdempotencyIndex.sql'){
 $null=Read-RegistrationSql (Get-Content -Raw "$PSScriptRoot/../Sql/$sql")
}
foreach($user in $f.driverUserId,$f.riderUserId,$f.outsiderUserId){
 $row=Read-RegistrationSql 'SELECT Email FROM dbo.[User] WHERE UserId=@id' @{id=$user}
 if($row.Email -notlike '*@example.test'){throw 'Only synthetic accounts allowed'}
}
foreach($pair in @(@{Ride=$f.rideId;Booking=$f.bookingId},@{Ride=$f.otherRideId;Booking=$f.otherBookingId})){
 $check=Read-RegistrationSql 'SELECT r.DriverUserId,b.RiderUserId,u.Email,r.RideStatus,b.BookingStatus FROM dbo.RideBooking b JOIN dbo.RideShare r ON r.RideShareId=b.RideShareId JOIN dbo.[User] u ON u.UserId=b.RiderUserId WHERE b.BookingId=@b AND r.RideShareId=@r' @{b=$pair.Booking;r=$pair.Ride}
 if($check.DriverUserId -ne $f.driverUserId -or $check.Email -notlike '*@example.test'){throw 'Unauthorized fixture conversation'}
 if($Phase -eq 'BeforeRestart' -and ($check.RideStatus -notin 'Scheduled','InProgress' -or $check.BookingStatus -notin 'Confirmed','Arrived','PickedUp')){throw 'Open synthetic conversations required for initial sends'}
}
$tokens=$null;$errors=$null
$ast=[Management.Automation.Language.Parser]::ParseFile("$PSScriptRoot/Batch01-AccountManagement.ps1",[ref]$tokens,[ref]$errors)
$fn=$ast.Find({param($n)$n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq 'BatchHttp'},$false)
. ([scriptblock]::Create($fn.Extent.Text))
$out=Join-Path $PSScriptRoot ('../Reports/MessageIdempotency-'+$Phase+'-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')+'.csv')
$receipt="$PSScriptRoot/../.local/message-restart-receipt.json"
function Check($name,$expected,$actual,[bool]$proof=$true){[pscustomobject]@{Scenario=$name;Expected=$expected;Actual=$actual;Status=$(if("$expected" -eq "$actual" -and $proof){'PASS'}else{'FAIL'})}|Export-Csv $out -Append -NoTypeInformation}
$path="/api/messages/rides/$($f.rideId)/bookings/$($f.bookingId)"
function Api($m,$p,$b=$null,$t=$f.driverToken){Invoke-TestApi -Method $m -Path $p -Body $b -Token $t}
if($Phase -eq 'AfterRestart'){
 $old=Get-Content -Raw $receipt|ConvertFrom-Json
 if($old.rideId -ne $f.rideId -or $old.bookingId -ne $f.bookingId){throw 'Restart fixture mismatch'}
 $again=Api POST $path @{clientMessageId=$old.uuid;messageText=$old.text}
 Check 'Committed retry after API restart' 200 $again.Status ($again.Data.messageId -eq $old.messageId)
 }elseif($Phase -eq 'ConcurrencyAndTerminal'){
 # Response body bhi compare karna; sirf do HTTP 200 kaafi nahi.
 $bodyFn=$fn.Extent.Text.Replace('function BatchHttp','function MessageBatch').Replace('[int]$r.StatusCode','[pscustomobject]@{Status=[int]$r.StatusCode;Data=($r.Content.ReadAsStringAsync().GetAwaiter().GetResult()|ConvertFrom-Json)}')
 . ([scriptblock]::Create($bodyFn))
 $id=[Guid]::NewGuid().ToString();$body=@{clientMessageId=$id;messageText='Synthetic response-level retry'}
 $job=@{Method='POST';Path=$path;Token=$f.driverToken;Body=($body|ConvertTo-Json -Compress)}
 $responses=@(MessageBatch @($job,$job));$original=($responses.Status -join ',')
 for($i=0;$i -lt $responses.Count;$i++){
  for($attempt=0;$attempt -lt 2 -and $responses[$i].Status -eq 409;$attempt++){$responses[$i]=Api POST $path $body}
 }
 Check "Concurrent identical responses (initial $original)" '200,200' (($responses.Status|Sort-Object)-join ',') ($responses[0].Data.messageId -eq $responses[1].Data.messageId)
 $id=[Guid]::NewGuid().ToString();$cross=@{clientMessageId=$id;messageText='Synthetic explained cross-booking conflict'}
 $a=@{Method='POST';Path=$path;Token=$f.driverToken;Body=($cross|ConvertTo-Json -Compress)}
 $b=@{Method='POST';Path="/api/messages/rides/$($f.otherRideId)/bookings/$($f.otherBookingId)";Token=$f.driverToken;Body=$a.Body}
 $responses=@(MessageBatch @($a,$b));Check 'Cross-booking response statuses' '200,409' (($responses.Status|Sort-Object)-join ',')
 $loser=if($responses[0].Status -ne 200){0}else{1}
 $response=$responses[$loser]
 if($response.Data.message -ne 'Client message identifier was already used.'){
  # UUID conflict aur transient SQL conflict alag record hon; retry sirf is test submission ki hai.
  $loserJob=@($a,$b)[$loser];$response=Api POST $loserJob.Path $cross
 }
 Check 'Cross-booking loser is explained UUID conflict' 409 $response.Status ($response.Data.message -eq 'Client message identifier was already used.')
 $row=Read-RegistrationSql 'SELECT COUNT(*) N,MIN(MessageId) Id FROM dbo.RideMessage WHERE SenderUserId=@u AND ClientMessageId=@id' @{u=$f.driverUserId;id=[Guid]$id}
 Check 'Explained cross-booking race SQL one row' 1 $row.N
 Check 'Explained cross-booking race SQL one notice' 1 (Read-RegistrationSql 'SELECT COUNT(*) N FROM dbo.Notification WHERE DedupKey=@k' @{k="message:$($row.Id)"}).N
 $latest=Api GET "$path`?take=2";Check 'Latest page bounded to two messages' 200 $latest.Status ($latest.Data.items.Count -eq 2 -and $latest.Data.hasMore)
 $older=Api GET "$path`?beforeId=$($latest.Data.nextBeforeId)&take=2"
 $overlap=@($older.Data.items|Where-Object {$_.messageId -in $latest.Data.items.messageId})
 Check 'Older pagination is disjoint' 200 $older.Status ($older.Data.items.Count -eq 2 -and $overlap.Count -eq 0)
 $newer=Api GET "$path`?afterId=$($older.Data.items[-1].messageId)&take=50"
 Check 'Newer cursor contains latest server message' 200 $newer.Status ($latest.Data.items[-1].messageId -in $newer.Data.items.messageId)
 $old=Get-Content -Raw $receipt|ConvertFrom-Json
 $active=Read-RegistrationSql "SELECT COUNT(*) N FROM dbo.RideBooking WHERE RideShareId=@r AND BookingStatus IN ('Confirmed','Arrived','PickedUp')" @{r=$f.rideId}
 if($active.N -ne 1){throw 'Terminal fixture must contain one active booking'}
 $life="/api/rides/$($f.rideId)/lifecycle"
 Check 'Start synthetic journey' 200 (Api POST "$life/start").Status
 foreach($action in 'arrive','pickup','drop-off'){Check "Lifecycle $action" 200 (Api POST "$life/bookings/$($f.bookingId)/$action").Status}
 Check 'Complete synthetic journey' 200 (Api POST "$life/complete").Status
 $again=Api POST $path @{clientMessageId=$old.uuid;messageText=$old.text}
 Check 'Terminal identical retry returns original message' 200 $again.Status ($again.Data.messageId -eq $old.messageId)
 Check 'New terminal message rejected' 409 (Api POST $path @{clientMessageId=[Guid]::NewGuid().ToString();messageText='Synthetic terminal new send'}).Status
 Check 'Terminal history remains readable' 200 (Api GET $path).Status
}else{
 foreach($invalid in @(@{messageText='Synthetic missing UUID'},@{clientMessageId='not-a-uuid';messageText='Synthetic malformed UUID'},@{clientMessageId=[Guid]::Empty.ToString();messageText='Synthetic empty UUID'})){
  Check 'Missing/malformed/empty UUID' 400 (Api POST $path $invalid).Status
 }
 $uuid=[Guid]::NewGuid().ToString();$body=@{clientMessageId=$uuid;messageText='Synthetic idempotent message'}
 $first=Api POST $path $body;Check 'Driver to rider send' 200 $first.Status
 if(!$first.Data.messageId){throw 'Cutover message fixture failed'}
 Check 'Identical sequential retry' 200 ($again=Api POST $path $body).Status ($again.Data.messageId -eq $first.Data.messageId)
 Check 'Changed content conflicts' 409 (Api POST $path @{clientMessageId=$uuid;messageText='Changed synthetic content'}).Status
 Check 'Unauthorized retry denied' 404 (Api POST $path $body $f.outsiderToken).Status
 Check 'Missing authentication denied' 401 (Api POST $path $body '').Status
 Check 'Same sender UUID in another authorized booking conflicts' 409 (Api POST "/api/messages/rides/$($f.otherRideId)/bookings/$($f.otherBookingId)" $body).Status
 Check 'Same UUID independent rider sender' 200 (Api POST $path $body $f.riderToken).Status
 Check 'Same text different UUID legitimate' 200 (Api POST $path @{clientMessageId=[Guid]::NewGuid().ToString();messageText=$body.messageText}).Status
 # Same sender aur UUID ki different-booking race: winner sirf aik conversation hogi.
 $crossId=[Guid]::NewGuid().ToString();$crossBody=@{clientMessageId=$crossId;messageText='Synthetic cross booking race'}|ConvertTo-Json -Compress
 $crossA=@{Method='POST';Path=$path;Token=$f.driverToken;Body=$crossBody}
 $crossB=@{Method='POST';Path="/api/messages/rides/$($f.otherRideId)/bookings/$($f.otherBookingId)";Token=$f.driverToken;Body=$crossBody}
 Check 'Concurrent same UUID across bookings' '200,409' ((BatchHttp @($crossA,$crossB)|Sort-Object)-join ',')
 Check 'Cross-booking race persists one message' 1 (Read-RegistrationSql 'SELECT COUNT(*) N FROM dbo.RideMessage WHERE SenderUserId=@u AND ClientMessageId=@id' @{u=$f.driverUserId;id=[Guid]$crossId}).N
 $raceId=[Guid]::NewGuid().ToString();$race=@{clientMessageId=$raceId;messageText='Synthetic concurrent identical'}
 $job=@{Method='POST';Path=$path;Token=$f.driverToken;Body=($race|ConvertTo-Json -Compress)}
 Check 'Concurrent identical HTTP retries' '200,200' ((BatchHttp @($job,$job)|Sort-Object)-join ',')
 $sql=Read-RegistrationSql 'SELECT COUNT(*) N,MIN(MessageId) Id FROM dbo.RideMessage WHERE SenderUserId=@u AND ClientMessageId=@id' @{u=$f.driverUserId;id=[Guid]$raceId}
 Check 'Concurrent retry one persisted message' 1 $sql.N
 $notices=Read-RegistrationSql 'SELECT COUNT(*) N FROM dbo.Notification WHERE UserId=@u AND DedupKey=@key' @{u=$f.riderUserId;key="message:$($sql.Id)"}
 Check 'Concurrent retry one associated notification' 1 $notices.N
 $history=Api GET "$path`?take=50" $null $f.riderToken
 Check 'History includes new UUID' 200 $history.Status (@($history.Data.items|Where-Object clientMessageId -eq $raceId).Count -eq 1)
 Check 'Read receipt succeeds' 204 (Api PATCH "$path/read" @{throughMessageId=$sql.Id} $f.riderToken).Status
 $read=Read-RegistrationSql 'SELECT ReadAt FROM dbo.RideMessage WHERE MessageId=@m' @{m=$sql.Id}
 Check 'Read receipt persisted' $true ($null -ne $read.ReadAt)
 $inbox=Api GET '/api/messages/conversations?take=50' $null $f.riderToken
 $conversation=@($inbox.Data.items|Where-Object bookingId -eq $f.bookingId)
 Check 'Conversation unread count after read' 0 $conversation.unreadCount
 $legacy=Read-RegistrationSql 'SELECT TOP(1) MessageId FROM dbo.RideMessage WHERE BookingId=@b AND ClientMessageId IS NULL ORDER BY MessageId' @{b=$f.bookingId}
 if($legacy){
  $page=Api GET "$path`?beforeId=$($legacy.MessageId+1)&take=50" $null $f.driverToken
  $item=@($page.Data.items|Where-Object messageId -eq $legacy.MessageId)
  Check 'Legacy history retains null UUID' 200 $page.Status ($item.Count -eq 1 -and $null -eq $item[0].clientMessageId)
 }else{[pscustomobject]@{Scenario='Legacy history';Expected='existing legacy fixture';Actual='none';Status='BLOCKED'}|Export-Csv $out -Append -NoTypeInformation}
 if($CompleteFixture){
  $active=Read-RegistrationSql "SELECT COUNT(*) N FROM dbo.RideBooking WHERE RideShareId=@r AND BookingStatus IN ('Confirmed','Arrived','PickedUp')" @{r=$f.rideId}
  if($active.N -ne 1){throw 'Terminal fixture must have one active synthetic booking; never bypass other participants'}
  $life="/api/rides/$($f.rideId)/lifecycle"
  Check 'Start synthetic journey' 200 (Api POST "$life/start").Status
  foreach($action in 'arrive','pickup','drop-off'){Check "Lifecycle $action" 200 (Api POST "$life/bookings/$($f.bookingId)/$action").Status}
  Check 'Complete synthetic journey' 200 (Api POST "$life/complete").Status
  Check 'Identical committed retry after completion' 200 ($again=Api POST $path $body).Status ($again.Data.messageId -eq $first.Data.messageId)
  Check 'New send after completion rejected' 409 (Api POST $path @{clientMessageId=[Guid]::NewGuid().ToString();messageText='New terminal send'}).Status
 }
 @{rideId=$f.rideId;bookingId=$f.bookingId;uuid=$uuid;text=$body.messageText;messageId=$first.Data.messageId}|ConvertTo-Json|Set-Content $receipt
}
$results=Import-Csv $out;$results|Group-Object Status|Select-Object Name,Count
if($results.Status -contains 'FAIL'){exit 1}



