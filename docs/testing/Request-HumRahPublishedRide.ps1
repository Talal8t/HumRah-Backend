$ErrorActionPreference = 'Stop'
$base = 'http://localhost:5275'
$report = Join-Path $PSScriptRoot 'humrah-join-published-result.txt'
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


try {
    $driver = Connect-HumRah 'Driver'
    if (!$driver) { return }
    $rider = Connect-HumRah 'Rider'
    if (!$driver -or !$rider -or $driver.UserId -eq $rider.UserId) { throw 'Two distinct test accounts are required.' }
    $history = Invoke-HumRah '/api/driver/ride-history' GET $driver.Headers
    if ($history.Code -ne 200) { Write-Result "FAIL - Driver history HTTP $($history.Code)"; return }
    $rides = @($history.Data | Where-Object { $_.rideStatus -eq 'Published' -and [DateTime]$_.departureTime -gt [DateTime]::UtcNow } | Sort-Object rideShareId -Descending)
    if (!$rides.Count) { Write-Result 'BLOCKED - No future published ride owned by this Driver'; return }
    foreach ($ride in $rides) { Write-Host "Ride $($ride.rideShareId): $($ride.origin) to $($ride.destination)" }
    $selected = Read-Host 'Enter the published ride ID to request'
    $ride = @($rides | Where-Object { $_.rideShareId.ToString() -eq $selected })
    if ($ride.Count -ne 1) { Write-Result 'NOT RUN - A valid owned ride was not selected'; return }
    $ride = $ride[0]
    $mine = Invoke-HumRah '/api/rider/ride-history' GET $rider.Headers
    if ($mine.Code -ne 200) { Write-Result "FAIL - Rider history HTTP $($mine.Code)"; return }
    $existing = @($mine.Data | Where-Object { $_.rideShareId -eq $ride.rideShareId -and $_.requestStatus -in @('Pending','Accepted') })
    if ($existing.Count) { Write-Result "PASS - Rider already has request $($existing[0].requestId), status $($existing[0].requestStatus). No duplicate submitted."; return }
    $body = @{
        pickup = @{name=$ride.origin;point=@{latitude=$ride.originLatitude;longitude=$ride.originLongitude}}
        dropoff = @{name=$ride.destination;point=@{latitude=$ride.destinationLatitude;longitude=$ride.destinationLongitude}}
        seats = 1
        luggageBags = 0
    } | ConvertTo-Json -Depth 8
    $reply = Invoke-HumRah "/api/rides/$($ride.rideShareId)/requests" POST $rider.Headers $body
    if ($reply.Code -notin @(200,201) -or !$reply.Data.requestId) { Write-Result "FAIL - Join request HTTP $($reply.Code)"; return }
    $id = $reply.Data.requestId
    $check = Invoke-HumRah "/api/rider/ride-history/$($ride.rideShareId)/$id" GET $rider.Headers
    if ($check.Code -eq 200 -and $check.Data.requestId -eq $id) {
        Write-Result "PASS - Request $id persisted for ride $($ride.rideShareId), status $($check.Data.requestStatus)"
    } else { Write-Result "FAIL - Created request $id could not be read back" }
    $inbox = Invoke-HumRah "/api/driver/ride-history/$($ride.rideShareId)/requests" GET $driver.Headers
    if ($inbox.Code -eq 200 -and @($inbox.Data | Where-Object { $_.requestId -eq $id }).Count -eq 1) {
        Write-Result 'PASS - Same request visible in Driver inbox'
    } else { Write-Result 'FAIL - Driver inbox did not return the request' }
} finally {
    if ($driver) { $driver.Headers.Clear() }
    if ($rider) { $rider.Headers.Clear() }
    Write-Result 'Published ride request check finished'
}
