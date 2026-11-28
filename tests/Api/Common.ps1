Add-Type -AssemblyName System.Net.Http
$script:TestBaseUrl = 'http://127.0.0.1:5285'
$handler = [System.Net.Http.HttpClientHandler]::new()
$handler.AllowAutoRedirect = $false
$handler.UseProxy = $false
$handler.UseCookies = $false
$script:Client = [System.Net.Http.HttpClient]::new($handler)
$script:Client.Timeout = [TimeSpan]::FromSeconds(30)
$script:Results = @()

function Assert-TestListener {
    # Marker, process start time aur loopback listener teeno match hone chahiye.
    $marker = Join-Path $PSScriptRoot '..\.local\listener.json'
    $evidence = Get-Content -LiteralPath $marker -Raw -ErrorAction Stop | ConvertFrom-Json
    $process = Get-Process -Id $evidence.Pid -ErrorAction Stop
    $listeners = @(Get-NetTCPConnection -LocalPort 5285 -State Listen -ErrorAction Stop)
    if ($evidence.Environment -ne 'Testing' -or
        $evidence.Database -ne 'fyp_Humrah_Test' -or
        $process.StartTime.ToUniversalTime().Ticks.ToString() -ne $evidence.StartedAtTicks -or
        $listeners.Count -ne 1 -or $listeners[0].LocalAddress -ne '127.0.0.1' -or
        $listeners[0].OwningProcess -ne $evidence.Pid) {
        throw 'Test listener identity or binding does not match.'
    }
    return $evidence
}

function Invoke-TestApi {
    param([string]$Method, [string]$Path,
          $Body = $null, [string]$Token = '')
    # Relative API path hi allow karna; doosra server nahi.
    if (-not $Path.StartsWith('/api/') -or $Path.Contains('\')) {
        throw 'Only relative /api/ paths are allowed.'
    }
    $uri = [uri]($script:TestBaseUrl + $Path)
    if ($uri.Scheme -ne 'http' -or $uri.Host -ne '127.0.0.1' `
        -or $uri.Port -ne 5285 -or
        -not $uri.AbsolutePath.StartsWith('/api/')) { throw 'Unsafe target.' }
    $null = Assert-TestListener
    $request = [System.Net.Http.HttpRequestMessage]::new(
        [System.Net.Http.HttpMethod]::new($Method), $uri)
    $response = $null
    try {
        if ($Token) {
            $request.Headers.Authorization = `
                [System.Net.Http.Headers.AuthenticationHeaderValue]::new(
                    'Bearer', $Token)
        }
        if ($null -ne $Body) {
            $json = $Body | ConvertTo-Json -Depth 20 -Compress
            $request.Content = [System.Net.Http.StringContent]::new(
                $json, [Text.Encoding]::UTF8, 'application/json')
        }
        $response = $script:Client.SendAsync($request).GetAwaiter().GetResult()
        $raw = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
        $data = $null
        if ($raw) {
            try { $data = $raw | ConvertFrom-Json }
            catch { $data = $null }
        }
        return [pscustomobject]@{
            Status = [int]$response.StatusCode
            Data = $data
        }
    }
    finally {
        if ($response) { $response.Dispose() }
        $request.Dispose()
    }
}

function Assert-Status {
    param([string]$Name, [int]$Expected, [int]$Actual)
    # Report mein sirf safe scenario name aur HTTP status save karna.
    $script:Results += [pscustomobject]@{
        Scenario = $Name; Expected = $Expected; Actual = $Actual
        Status = $(if ($Actual -eq $Expected) { 'PASS' } else { 'FAIL' })
    }
}

function Save-TestReport {
    param([string]$Feature)
    if ($Feature -notmatch '^[a-zA-Z0-9_-]+$') {
        throw 'Invalid report name.'
    }
    $dir = Join-Path $PSScriptRoot '..\Reports'
    New-Item -ItemType Directory -Path $dir -Force | Out-Null
    $stamp = [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff')
    $file = Join-Path $dir "$Feature-$stamp.csv"
    $script:Results | Export-Csv $file -NoTypeInformation
    $script:Results | Format-Table -AutoSize
    if ($script:Results.Count -eq 0 -or
        @($script:Results | Where-Object Status -ne 'PASS').Count -gt 0) {
        throw 'Test report contains failures/errors or no assertions.'
    }
}
