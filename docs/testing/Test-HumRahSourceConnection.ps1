$ErrorActionPreference = 'Stop'
$base = 'http://localhost:5275'
$report = Join-Path $PSScriptRoot 'humrah-source-connection-result.txt'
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
    if (!$driver) { return }
    $null = Read-HumRah 'Source authenticated Profile' '/api/profile/me' $driver
    $null = Read-HumRah 'Source vehicle list' '/api/driver/vehicles' $driver
    $null = Read-HumRah 'Source Driver history' '/api/driver/ride-history' $driver
    $documents = Read-HumRah 'Source document metadata' '/api/driver/documents' $driver
    $first = @($documents.Data | Where-Object { $_.documentId } | Select-Object -First 1)
    if ($first.Count) {
        try {
            $file = Invoke-WebRequest -Uri "$base/api/driver/documents/$($first[0].documentId)/file" -Headers $driver.Headers -UseBasicParsing -TimeoutSec 15
            if ($file.StatusCode -eq 200 -and $file.RawContentLength -gt 0) { Write-Result 'PASS - Source private document file returned bytes' }
            else { Write-Result 'FAIL - Source private document file missing' }
        } catch { Write-Result 'FAIL - Source private document request failed' }
    } else { Write-Result 'NOT RUN - No uploaded document available' }

    foreach ($count in @(0,1)) {
        $stops=@()
        if ($count) { $stops=@(@{latitude=33.645;longitude=73.060}) }
        $payload=@{ origin=@{latitude=33.5958;longitude=73.0551}; destination=@{latitude=33.6938;longitude=73.0652}; stopovers=$stops; routePreference='fastest'; includeAlternatives=$false } | ConvertTo-Json -Depth 8
        $reply=Invoke-HumRah '/api/routing/preview' POST $driver.Headers $payload
        if ($reply.Code -eq 200 -and @($reply.Data.routes).Count -gt 0 -and @($reply.Data.routes[0].legs).Count -eq $count+1) {
            Write-Result "PASS - Source routing HTTP 200 with $count stops and correct leg count"
        } else { Write-Result "FAIL - Source routing with $count stops HTTP $($reply.Code)" }
        Start-Sleep -Seconds 1
    }
} finally {
    if ($driver) { $driver.Headers.Clear() }
    Write-Result 'Source integration checks finished'
}
