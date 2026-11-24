$ErrorActionPreference = 'Stop'
$base = 'http://localhost:5275'
$report = Join-Path $PSScriptRoot 'humrah-fare-approval-result.txt'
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
        if ($_.Exception.Response) {
            $code = $null
            try { $code = ($_.ErrorDetails.Message | ConvertFrom-Json).code } catch {}
            return @{ Code = [int]$_.Exception.Response.StatusCode; Data = @{ code = $code } }
        }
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
    $rider = Connect-HumRah 'Rider'
    if (!$rider) { return }
    $mine = '/api/rider/ride-history/1/2'
    $record = Invoke-HumRah $mine GET $rider.Headers
    if ($record.Code -ne 200 -or $record.Data.requestId -ne 2) {
        Write-Result "BLOCKED - Request 2 is unavailable for this Rider, HTTP $($record.Code)"
        return
    }
    if ($record.Data.requestStatus -ne 'Pending') {
        Write-Result "BLOCKED - Request status is $($record.Data.requestStatus)"
        return
    }
    if ($null -ne $record.Data.approvedFare) {
        Write-Result "PASS - Fare already approved, PKR $($record.Data.approvedFare)"
        return
    }
    $quotePath = '/api/rides/1/requests/2/fare-quote'
    $quote = Invoke-HumRah $quotePath POST $rider.Headers
    if ($quote.Code -ne 200 -or $null -eq $quote.Data.amount -or !$quote.Data.routeId -or !$quote.Data.rideVersion) {
        Write-Result "FAIL - Fare quote HTTP $($quote.Code), code $($quote.Data.code)"
        return
    }
    $payload = @{routeId=$quote.Data.routeId;rideVersion=$quote.Data.rideVersion;amount=$quote.Data.amount} | ConvertTo-Json -Compress
    $approval = Invoke-HumRah "$quotePath/approve" POST $rider.Headers $payload
    if ($approval.Code -notin @(200,201)) {
        Write-Result "FAIL - Fare approval HTTP $($approval.Code)"
        return
    }
    $saved = Invoke-HumRah $mine GET $rider.Headers
    if ($saved.Code -eq 200 -and $saved.Data.approvedFare -eq $quote.Data.amount) {
        Write-Result "PASS - Request 2 fare approved and read back, PKR $($saved.Data.approvedFare)"
    } else {
        Write-Result "FAIL - Approval response succeeded but read-back did not match, HTTP $($saved.Code)"
    }
} finally {
    if ($rider) { $rider.Headers.Clear() }
    Write-Result 'Fare approval check finished'
}
