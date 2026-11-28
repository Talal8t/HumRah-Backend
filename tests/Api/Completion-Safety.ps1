param([switch]$IsolationVerified)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/Common.ps1";. "$PSScriptRoot/Registration.Db.ps1"
if(!$IsolationVerified){throw 'Isolation required'};Assert-RegistrationIsolation
$s=ConvertTo-SecureString ((Get-Content -Raw "$PSScriptRoot/../.local/message-fixture.dpapi").Trim());$f=([PSCredential]::new('fixture',$s).GetNetworkCredential().Password)|ConvertFrom-Json
$out="$PSScriptRoot/../Reports/CompletionSafety-$([DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')).csv"
function Api($m,$p,$b=$null,$t=$f.driverToken){Invoke-TestApi -Method $m -Path $p -Body $b -Token $t}
function Check($name,$expected,$actual,[bool]$proof=$true){[pscustomobject]@{Scenario=$name;Expected=$expected;Actual=$actual;Status=$(if("$expected" -eq "$actual" -and $proof){'PASS'}else{'FAIL'})}|Export-Csv $out -Append -NoTypeInformation}
$path="/api/safety/rides/$($f.rideId)";$life="/api/rides/$($f.rideId)/lifecycle"
Check 'Anonymous safety request' 401 (Api POST "$path/sos" @{clientEventId=[guid]::NewGuid().ToString()} '').Status
Check 'Reject empty SOS UUID' 400 (Api POST "$path/sos" @{clientEventId=[guid]::Empty.ToString()}).Status
Check 'Unrelated user cannot raise SOS' 404 (Api POST "$path/sos" @{clientEventId=[guid]::NewGuid().ToString();bookingId=$f.bookingId} $f.outsiderToken).Status
Check 'Unstarted journey SOS rejected' 409 (Api POST "$path/sos" @{clientEventId=[guid]::NewGuid().ToString()}).Status
Check 'Start safety fixture through lifecycle' 200 (Api POST "$life/start").Status
$body=@{clientEventId=[guid]::NewGuid().ToString();bookingId=$f.bookingId;note='Synthetic SOS test, no emergency'}
$sos=Api POST "$path/sos" $body $f.riderToken
Check 'Rider SOS with own contact information' 200 $sos.Status ($sos.Data.eventId -gt 0 -and $sos.Data.emergencyServicesContacted -eq $false -and @($sos.Data.contacts).Count -ge 1)
$again=Api POST "$path/sos" $body $f.riderToken
Check 'SOS identical retry preserves event ID' 200 $again.Status ($again.Data.eventId -eq $sos.Data.eventId)
$notice=Read-RegistrationSql 'SELECT COUNT(*) N FROM dbo.Notification WHERE RideEventId=@e AND NotificationType=''SOS''' @{e=$sos.Data.eventId}
Check 'Exactly two participant notifications' 2 $notice.N
$body.note='Different synthetic payload'
Check 'SOS conflicting UUID rejected' 409 (Api POST "$path/sos" $body $f.riderToken).Status
$issue=Api POST "$path/issues" @{bookingId=$f.bookingId;title='Synthetic test issue';description='Synthetic test, no actual safety incident'} $f.riderToken
Check 'Rider issue persisted with audit event' 200 $issue.Status ((Read-RegistrationSql 'SELECT COUNT(*) N FROM dbo.IssueReport r JOIN dbo.RideEvent e ON e.EventId=r.RideEventId WHERE r.ReportId=@id AND r.ReportedByUserId=@u AND e.UserId=@u' @{id=$issue.Data.reportId;u=$f.riderUserId}).N -eq 1)
$mine=Api GET '/api/safety/issues' $null $f.riderToken
Check 'Owner reads own issue' 200 $mine.Status ($issue.Data.reportId -in $mine.Data.reportId)
$other=Api GET '/api/safety/issues' $null $f.outsiderToken
Check 'Other user cannot see issue' 200 $other.Status ($issue.Data.reportId -notin $other.Data.reportId)
Check 'Unrelated user cannot report on ride' 404 (Api POST "$path/issues" @{bookingId=$f.bookingId;title='Synthetic denied';description='Denied'} $f.outsiderToken).Status
Check 'Invalid issue rejected' 400 (Api POST "$path/issues" @{title=' ';description=' '}).Status
Check 'Vehicle schema gate returns unavailable' 503 (Api POST '/api/driver/vehicles' @{vehicleType='Motorcycle';make='Synthetic';model='Synthetic';modelYear=2024;color='Black';registrationNumber='SYNTH-UNCOMMITTED';passengerCapacity=1}).Status
Check 'Session schema gate returns unavailable' 503 (Api GET '/api/auth/sessions').Status
Check 'Share schema gate returns unavailable' 503 (Api POST "$path/shares" @{expiresMinutes=30}).Status
foreach($step in 'arrive','pickup','drop-off'){Check "Safety fixture $step" 200 (Api POST "$life/bookings/$($f.bookingId)/$step").Status}
Check 'Complete safety fixture' 200 (Api POST "$life/complete").Status
$body.note='Synthetic SOS test, no emergency'
Check 'Committed SOS retry after completion' 200 (Api POST "$path/sos" $body $f.riderToken).Status
Check 'New terminal SOS rejected' 409 (Api POST "$path/sos" @{clientEventId=[guid]::NewGuid().ToString();bookingId=$f.bookingId} $f.riderToken).Status
$rows=Import-Csv $out;$rows|Group-Object Status|Select-Object Name,Count
$rows|Where-Object Status -eq 'FAIL'|Format-Table
if($rows.Status -contains 'FAIL'){exit 1}
