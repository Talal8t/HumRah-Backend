$ErrorActionPreference = 'Stop'
$base = 'http://localhost:5275'
$report = Join-Path $PSScriptRoot 'humrah-source-readonly-result.txt'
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
    $identifier = Read-Host "$label test account phone number"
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

try {
    $driver = Connect-HumRah 'Driver'
    $rider = Connect-HumRah 'Rider'
    if ($driver -and $rider -and $driver.UserId -eq $rider.UserId) {
        Write-Result 'FAIL - The two logins returned the same account'
        $rider = $null
    }

    foreach ($entry in @(@{ Role = 'Driver'; Session = $driver }, @{ Role = 'Rider'; Session = $rider })) {
        if (!$entry.Session) { continue }
        $role = $entry.Role
        $session = $entry.Session
        $mode = $role.ToLowerInvariant()
        $profile = Read-HumRah "$role Profile" '/api/profile/me' $session
        $null = Read-HumRah "$role Emergency Contacts" '/api/profile/emergency-contacts' $session
        $null = Read-HumRah "$role Preferences API" "/api/profile/$mode/preferences" $session
        $history = Read-HumRah "$role History" "/api/$mode/ride-history" $session
        if ($role -eq 'Driver') {
            $null = Read-HumRah 'Driver Vehicles' '/api/driver/vehicles' $session
            $null = Read-HumRah 'Driver Verification Status' '/api/driver-verification/status' $session
            $docs = Read-HumRah 'Driver Documents' '/api/driver/documents' $session
            $ride = @($history.Data | Where-Object { $_.rideShareId } | Select-Object -First 1)
            if ($ride.Count) {
                $null = Read-HumRah 'Driver ride requests' "/api/driver/ride-history/$($ride[0].rideShareId)/requests" $session
            } else { Write-Result 'NOT RUN - No existing Driver ride for request read-back' }
        } else {
            $record = @($history.Data | Where-Object { $_.rideShareId -and $_.requestId -and $_.booking.bookingId } | Select-Object -First 1)
            if ($record.Count) {
                $row = $record[0]
                $detail = Read-HumRah 'Rider Booking Details' "/api/rider/ride-history/$($row.rideShareId)/$($row.requestId)" $session
                if ($detail.Code -eq 200) {
                    $actual = $detail.Data
                    $fieldsMatch = $actual.requestId -eq $row.requestId -and $actual.booking.bookingId -eq $row.booking.bookingId -and
                        $actual.booking.status -eq $row.booking.status -and $actual.booking.lockedFare -eq $row.booking.lockedFare -and
                        ($actual.booking.seatNumbers -join ',') -eq ($row.booking.seatNumbers -join ',')
                    if ($fieldsMatch) { Write-Result 'PASS - Booking IDs, status, fare and seats match history' }
                    else { Write-Result 'FAIL - Booking detail and history fields differ' }
                }
                if ($row.rideStatus -eq 'InProgress' -and $row.booking.status -ne 'Cancelled') {
                    $null = Read-HumRah 'Rider ETA' "/api/bookings/$($row.booking.bookingId)/eta" $session
                } else { Write-Result 'NOT RUN - No active Rider booking selected for ETA' }
                if ($driver) {
                    $null = Read-HumRah 'Other user denied Rider booking details' "/api/rider/ride-history/$($row.rideShareId)/$($row.requestId)" $driver 404
                }
            } else { Write-Result 'NOT RUN - No existing Rider booking for details or ETA' }
        }
    }
} catch {
    Write-Result "FAIL - Read-only runner stopped at line $($_.InvocationInfo.ScriptLineNumber), exception $($_.Exception.GetType().Name)"
} finally {
    if ($driver) { $driver.Headers.Clear() }
    if ($rider) { $rider.Headers.Clear() }
    Write-Result 'Read-only checks finished'
}
