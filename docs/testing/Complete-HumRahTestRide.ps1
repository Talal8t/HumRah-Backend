$ErrorActionPreference = 'Stop'
$base = 'http://localhost:5275'
$report = Join-Path $PSScriptRoot 'humrah-finish-ride-result.txt'
Set-Content -LiteralPath $report -Value 'HumRah source backend read-only checks in progress'

function Write-Result([string]$message) {
    Write-Host $message
    Add-Content -LiteralPath $report -Value $message
}

function Invoke-HumRah([string]$path, [string]$method = 'GET', [hashtable]$headers = @{}, [string]$body) {
    $options = @{ Uri = "$base$path"; Method = $method; Headers = $headers; UseBasicParsing = $true; TimeoutSec = 15 }
    if ($body) { $options.ContentType = 'application/json'; $options.Body = $body }
    try {
        $response = Invoke-WebRequest @options
        return @{ Code = [int]$response.StatusCode; Data = (ConvertFrom-Json -InputObject $response.Content) }
    } catch {
        if ($_.Exception.Response) { return @{ Code = [int]$_.Exception.Response.StatusCode } }
        return @{ Code = 0 }
    }
}

function Connect-HumRah([string]$label) {
    $contact = if ($label -eq 'Driver') { 'email address' } else { 'phone number' }
    $identifier = Read-Host "$label test account $contact"
    $password = Read-Host "$label test account password" -AsSecureString
    if (!$identifier -or !$password.Length) { Write-Result "NOT RUN - $label login prompt cancelled"; return $null }
    $credential = New-Object System.Management.Automation.PSCredential($identifier, $password)
    $payload = @{ identifier = $credential.UserName; password = $credential.GetNetworkCredential().Password }
    try { $reply = Invoke-HumRah '/api/auth/login' POST @{} ($payload | ConvertTo-Json -Compress) }
    finally { $payload.Clear(); $credential = $null }
    if ($reply.Code -eq 200 -and $reply.Data.accessToken -and $reply.Data.userId -gt 0) {
        Write-Result "PASS - $label login HTTP 200 with JWT and user ID"
        return @{ Headers = @{ Authorization = "Bearer $($reply.Data.accessToken)" }; UserId = $reply.Data.userId }
    }
    Write-Result "FAIL - $label login HTTP $($reply.Code) or missing JWT/user ID"
    return $null
}

function Read-HumRah([string]$label, [string]$path, [hashtable]$session, [int]$expected = 200) {
    $reply = Invoke-HumRah $path GET $session.Headers
    $status = if ($reply.Code -eq $expected) { 'PASS' } else { 'FAIL' }
    Write-Result "$status - $label HTTP $($reply.Code) (expected $expected)"
    return $reply
}



function Read-Requests {
    $result=Invoke-HumRah '/api/driver/ride-history/1/requests' GET $driver.Headers
    if($result.Code -ne 200){throw 'Ride is unavailable to this Driver'}
    return $result.Data
}
function Send-TestLocation($latitude,$longitude,[string]$label) {
    if($null -eq $latitude -or $null -eq $longitude) {
        Write-Result "NOT RUN - $label coordinates unavailable"
        return
    }
    $payload=@{latitude=$latitude;longitude=$longitude;accuracyMeters=10;capturedAt=[DateTime]::UtcNow.ToString('o')}|ConvertTo-Json -Compress
    $result=Invoke-HumRah '/api/rides/1/location' POST $driver.Headers $payload
    if($result.Code -in @(200,201)) {
        Write-Result "PASS - $label synthetic GPS accepted"
    } else {
        Write-Result "NOT RUN - $label synthetic GPS rejected by tracking rules, HTTP $($result.Code)"
    }
}
try {
    $driver=Connect-HumRah 'Driver'
    if(!$driver){return}
    $history=Invoke-HumRah '/api/driver/ride-history' GET $driver.Headers
    $ride=@($history.Data|Where-Object {$_.rideShareId -eq 1})
    if($history.Code -ne 200 -or $ride.Count -ne 1){throw 'The Driver does not own Ride 1'}
    $ride=$ride[0]
    if($ride.rideStatus -eq 'Completed'){Write-Result 'PASS - Ride 1 is already completed';return}
    $rows=@(Read-Requests)
    $request=@($rows|Where-Object {$_.requestId -eq 2})
    if($request.Count -ne 1 -or !$request[0].booking.bookingId){throw 'Request 2 has no accepted booking'}
    $request=$request[0]
    $bookingId=$request.booking.bookingId
    Write-Result "Booking $bookingId status $($request.booking.status)"
    if($request.booking.status -ne 'Onboard' -and $request.booking.status -ne 'Completed') {
        Write-Result 'BLOCKED - Rider must be onboard before drop-off'
        return
    }
    if($request.booking.status -eq 'Onboard') {
        Send-TestLocation $request.dropoffLatitude $request.dropoffLongitude 'Rider drop-off'
        $drop=Invoke-HumRah "/api/driver/rides/1/bookings/$bookingId/dropoff" POST $driver.Headers
        if($drop.Code -notin @(200,201)){Write-Result "FAIL - Drop-off HTTP $($drop.Code)";return}
        $saved=@(Read-Requests|Where-Object {$_.requestId -eq 2})
        if($saved.Count -ne 1 -or $saved[0].booking.status -ne 'Completed' -or !$saved[0].booking.dropoffTime){
            Write-Result 'FAIL - Drop-off read-back did not confirm completion'
            return
        }
        Write-Result "PASS - Booking $bookingId drop-off and completion persisted"
    }
    $active=@(Read-Requests|Where-Object {$_.booking -and $_.booking.status -notin @('Completed','Cancelled')})
    if($active.Count){Write-Result 'BLOCKED - Another booking has not reached a terminal state';return}
    Send-TestLocation $ride.destinationLatitude $ride.destinationLongitude 'Driver destination'
    $complete=Invoke-HumRah '/api/driver/rides/1/complete' POST $driver.Headers
    if($complete.Code -notin @(200,201)){Write-Result "FAIL - Ride completion HTTP $($complete.Code)";return}
    $history=Invoke-HumRah '/api/driver/ride-history' GET $driver.Headers
    $savedRide=@($history.Data|Where-Object {$_.rideShareId -eq 1 -and $_.rideStatus -eq 'Completed' -and $_.completedAt})
    if($history.Code -eq 200 -and $savedRide.Count -eq 1){Write-Result 'PASS - Ride 1 completion persisted in Driver history'}
    else{Write-Result 'FAIL - Driver completion history did not match'}
    $saved=@(Read-Requests|Where-Object {$_.requestId -eq 2})
    if($saved.Count -eq 1 -and $saved[0].booking.status -eq 'Completed' -and $null -ne $saved[0].booking.finalFare -and $saved[0].booking.finalFare -le $saved[0].booking.lockedFare){
        Write-Result "PASS - Booking final fare PKR $($saved[0].booking.finalFare), within locked fare PKR $($saved[0].booking.lockedFare)"
    }else{Write-Result 'FAIL - Final fare read-back was unavailable or exceeded the locked fare'}
} catch {
    Write-Result "FAIL - Completion runner stopped at line $($_.InvocationInfo.ScriptLineNumber)"
} finally {
    if($driver){$driver.Headers.Clear()}
    Write-Result 'Test ride completion checks finished'
}
