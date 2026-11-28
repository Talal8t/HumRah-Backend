param([ValidateSet('Active','After')][string]$Stage)
if($Stage -eq 'Active'){
 $sharePath="/api/safety/rides/$id/shares"
 $driverLink=Api POST $sharePath @{includeOwnLocation=$true;expiresMinutes=60} $dt
 Check 'Driver creates hash-only share' 200 $driverLink.Status ([bool]$driverLink.Data.shareRideId)
 $driverSecret=([uri]::UnescapeDataString(($driverLink.Data.relativeUrl -split '#token=')[1]))
 $riderLink=Api POST $sharePath @{bookingId=$booking;includeOwnLocation=$true;expiresMinutes=60} $rt
 Check 'Rider creates exact-booking share' 200 $riderLink.Status
 $riderSecret=($riderLink.Data.relativeUrl -split '#token=')[1]
 $read='/api/safety/shared-journeys/read'
 Check 'Anonymous valid token sees driver own fresh GPS' 200 ($view=Api POST $read @{token=$driverSecret}).Status ($null -ne $view.Data.latitude -and $view.Data.ownerRole -eq 'Driver' -and !($view.Data.PSObject.Properties.Name -match 'phone|document|password|userId'))
 Check 'Anonymous rider token sees only own GPS' 200 ($view=Api POST $read @{token=$riderSecret}).Status ($view.Data.ownerRole -eq 'Rider')
 Check 'Missing or invalid share token rejected' 404 (Api POST $read @{token='invalid'}).Status
 Check 'Other user cannot revoke share' 404 (Api DELETE "/api/safety/shares/$($driverLink.Data.shareRideId)" $null $waiting.token).Status
 $mine=Api GET '/api/safety/shares' $null $dt
 Check 'Owner-only listing excludes token secrets' 200 $mine.Status (@($mine.Data|Where-Object shareRideId -eq $driverLink.Data.shareRideId).Count -eq 1 -and !($mine.Data.PSObject.Properties.Name -match 'tokenHash|token$'))
 $other=Api GET '/api/safety/shares' $null $waiting.token
 Check 'Other user share listing isolates ownership' 200 $other.Status ($driverLink.Data.shareRideId -notin $other.Data.shareRideId)
 $row=Read-RegistrationSql 'SELECT DATALENGTH(ShareTokenHash) Bytes,BookingId,SharedByUserId FROM dbo.ShareRide WHERE ShareRideId=@s' @{s=$riderLink.Data.shareRideId}
 Check 'Share persists 32-byte hash and original booking' 32 $row.Bytes ($row.BookingId -eq $booking -and $row.SharedByUserId -eq $r.id)
 Check 'Withdraw driver GPS consent' 200 (Api PUT "$track/sharing" @{enabled=$false} $dt).Status
 Check 'Existing link hides location after consent withdrawal' 200 ($view=Api POST $read @{token=$driverSecret}).Status ($null -eq $view.Data.latitude)
 Check 'Restore explicit driver GPS consent' 200 (Api PUT "$track/sharing" @{enabled=$true} $dt).Status
 Check 'Missing GPS after consent reset hidden' 200 ($view=Api POST $read @{token=$driverSecret}).Status ($null -eq $view.Data.latitude)
 $fix=@{latitude=$point[1];longitude=$point[0];accuracyMeters=10;capturedAt=[DateTimeOffset]::UtcNow.ToString('o')}
 Check 'Restore actual synthetic GPS for journey' 200 (Api POST "$track/location" $fix $dt).Status
 $revokeLink=Api POST $sharePath @{includeOwnLocation=$false;expiresMinutes=30} $dt
 $revokeToken=($revokeLink.Data.relativeUrl -split '#token=')[1]
 $jobs=@(@{Method='POST';Path=$read;Body=(@{token=$revokeToken}|ConvertTo-Json -Compress)},@{Method='DELETE';Path="/api/safety/shares/$($revokeLink.Data.shareRideId)";Token=$dt;Body=$null})
 $codes=@(BatchHttp $jobs)
 Check 'Concurrent viewer and revoke serialize safely' $true ($codes[0] -in 200,410 -and $codes[1] -eq 204)
 Check 'Revoked token always unavailable afterward' 410 (Api POST $read @{token=$revokeToken}).Status
 $viewer=Invoke-WebRequest -Uri "$script:TestBaseUrl/journey-share" -SkipHttpErrorCheck -NoProxy
 Check 'Local sharing viewer no external scripts' 200 ([int]$viewer.StatusCode) (!$viewer.Content.Contains('https://') -and $viewer.Headers['Cache-Control'] -contains 'no-store')
 $sos=Api POST "/api/safety/rides/$id/sos" @{clientEventId=[Guid]::NewGuid().ToString();bookingId=$booking;note='Synthetic final regression'} $rt
 Check 'SOS preserves explicit no-emergency-service contract' 200 $sos.Status ($sos.Data.emergencyServicesContacted -eq $false)
 $issue=Api POST "/api/safety/rides/$id/issues" @{bookingId=$booking;title='Synthetic final issue';description='Automated test; no actual incident'} $rt
 Check 'Issue reporting persists during final journey' 200 $issue.Status
 @{driverToken=$driverSecret;riderToken=$riderSecret;driverShareId=$driverLink.Data.shareRideId;riderShareId=$riderLink.Data.shareRideId;rideId=$id;bookingId=$booking}|ConvertTo-Json|ConvertTo-SecureString -AsPlainText -Force|ConvertFrom-SecureString|Set-Content "$PSScriptRoot/../.local/final-shares.dpapi"
}
if($Stage -eq 'After'){
 Check 'Completed journey invalidates driver share' 410 (Api POST '/api/safety/shared-journeys/read' @{token=$driverSecret}).Status
 Check 'Completed booking invalidates rider share' 410 (Api POST '/api/safety/shared-journeys/read' @{token=$riderSecret}).Status
}
