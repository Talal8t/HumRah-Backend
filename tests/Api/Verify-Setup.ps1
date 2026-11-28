param([switch]$IsolationVerified,
      [string]$ProtectedPath = '/api/auth/me')
$ErrorActionPreference = 'Stop'
if (-not $IsolationVerified) { throw 'Isolation not verified.' }
. (Join-Path $PSScriptRoot 'Common.ps1')
try {
    # Marker startup guard ke baad banta hai. Listener ka PID match karna.
    $evidence = Assert-TestListener
    $script:Results += [pscustomobject]@{
        Scenario = 'Testing process and isolated catalog'; Expected = 'Loopback only'
        Actual = "127.0.0.1:5285 (PID $($evidence.Pid))"; Status = 'PASS'
    }
    # Bina JWT protected read endpoint reject hona chahiye.
    $result = Invoke-TestApi -Method GET -Path $ProtectedPath
    Assert-Status 'Protected GET without JWT' 401 $result.Status
}
catch {
    # Secret ya raw exception body report mein nahi likhni.
    $script:Results += [pscustomobject]@{
        Scenario = 'Setup request'; Expected = 'HTTP response'
        Actual = 'Transport or script error'; Status = 'ERROR'
    }
}
finally {
    $script:Client.Dispose()
    Save-TestReport -Feature '00-Setup'
}
