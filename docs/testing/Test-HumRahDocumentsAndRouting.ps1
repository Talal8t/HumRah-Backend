$ErrorActionPreference = 'Stop'
$base = 'http://localhost:8081'
$report = Join-Path $PSScriptRoot 'humrah-doc-routing-result.txt'
Set-Content -LiteralPath $report -Value 'HumRah IIS read-only checks in progress'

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
    $docs = Read-HumRah 'Driver document metadata' '/api/driver/documents' $driver
    if ($docs.Code -eq 200) {
        foreach ($group in @($docs.Data | Group-Object documentType)) {
            Write-Result "Saved type $($group.Name): $($group.Count)"
        }
    }
    foreach ($count in @(0,1)) {
        $stops = @()
        if ($count) { $stops = @(@{latitude=33.645;longitude=73.060}) }
        $body = @{origin=@{latitude=33.5958;longitude=73.0551};destination=@{latitude=33.6938;longitude=73.0652};stopovers=$stops;routePreference='fastest';includeAlternatives=$false} | ConvertTo-Json -Depth 6
        $reply = Invoke-HumRah '/api/routing/preview' POST $driver.Headers $body
        Write-Result "Route preview with $count stopovers: HTTP $($reply.Code), routes $(@($reply.Data.routes | Where-Object {$_}).Count)"
    }
} finally {
    if ($driver) { $driver.Headers.Clear() }
    Write-Result 'Document and routing checks finished'
}
