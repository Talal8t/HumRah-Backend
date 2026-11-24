#Requires -RunAsAdministrator
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$handler = [System.Net.Http.HttpClientHandler]::new()
$handler.AllowAutoRedirect = $false
$handler.UseProxy = $false
$client = [System.Net.Http.HttpClient]::new($handler)
$client.BaseAddress = [uri]'http://localhost:8081/'
$client.Timeout = [TimeSpan]::FromSeconds(20)
$appcmd = Join-Path $env:windir 'System32\inetsrv\appcmd.exe'
$started = Get-Date

function Test-HumRahRequest([string]$Label, [string]$Path, [int]$Expected, $Body = $null, [switch]$CheckJwt) {
    $response = $null
    $content = $null
    $result = $null
    try {
        if ($null -eq $Body) {
            $response = $client.GetAsync($Path).GetAwaiter().GetResult()
        } else {
            $content = [System.Net.Http.StringContent]::new(($Body | ConvertTo-Json -Compress), [Text.Encoding]::UTF8, 'application/json')
            $response = $client.PostAsync($Path,$content).GetAwaiter().GetResult()
        }
        $code = [int]$response.StatusCode
        if ($code -ne $Expected) {
            Write-Host "FAIL $Label (HTTP $code, expected $Expected)"
        } elseif ($CheckJwt) {
            $result = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult() | ConvertFrom-Json
            if ($result.accessToken -isnot [string] -or $result.accessToken -notmatch '^[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+$' -or $result.tokenType -ne 'Bearer' -or $result.userId -le 0) {
                Write-Host "FAIL $Label (unexpected authentication response)"
            } else {
                $client.DefaultRequestHeaders.Authorization = [System.Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$result.accessToken)
                Write-Host "PASS $Label (HTTP $code, JWT present)"
                return $true
            }
        } else {
            Write-Host "PASS $Label (HTTP $code)"
            return $true
        }
    } catch {
        # Response aur exception text print mat karo. In mein private data ho sakta hai.
        Write-Host "FAIL $Label (request or response processing error)"
    } finally {
        if ($null -ne $content) { $content.Dispose() }
        if ($null -ne $response) { $response.Dispose() }
    }
    return $false
}

function Test-HumRahRound([string]$Phase) {
    $client.DefaultRequestHeaders.Authorization = $null
    $invalid = Test-HumRahRequest "$Phase invalid login" 'api/auth/login' 401 @{
        identifier = 'humrah-stage-one-check@example.invalid'
        password = 'Invalid-test-only'
    }
    $loggedIn = Test-HumRahRequest "$Phase valid login" 'api/auth/login' 200 $login -CheckJwt
    if (-not $loggedIn) {
        Write-Host "NOT RUN $Phase authenticated profile and vehicles"
        return $false
    }
    $profile = Test-HumRahRequest "$Phase profile" 'api/profile/me' 200
    $vehicles = Test-HumRahRequest "$Phase app DbContext vehicles" 'api/driver/vehicles' 200
    return ($invalid -and $profile -and $vehicles)
}

$login = $null
$passwordBuffer = [IntPtr]::Zero
try {
    $identifier = Read-Host 'Authorized test account email or phone'
    $secure = Read-Host 'Test account password' -AsSecureString
    if ([string]::IsNullOrWhiteSpace($identifier) -or $secure.Length -eq 0) {
        Write-Host 'BLOCKED authorized test credentials missing'
        return
    }
    $passwordBuffer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
    $login = @{identifier=$identifier;password=[Runtime.InteropServices.Marshal]::PtrToStringBSTR($passwordBuffer)}
    if (-not (Test-HumRahRound 'Before recycle')) {
        Write-Host 'NOT RUN recycle and post-recycle checks'
        return
    }

    & $appcmd recycle apppool HumRahAPI | Out-Null
    if ($LASTEXITCODE -ne 0) {
        Write-Host 'FAIL HumRahAPI app-pool recycle'
        return
    }
    Write-Host 'PASS HumRahAPI app-pool recycle'
    [void](Test-HumRahRound 'After recycle')
} finally {
    if ($null -ne $login) { $login.Clear() }
    if ($passwordBuffer -ne [IntPtr]::Zero) {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($passwordBuffer)
    }
    if ($null -ne $secure) { $secure.Dispose() }
    $client.Dispose()
    Get-WinEvent -FilterHashtable @{LogName='Application';ProviderName='.NET Runtime';StartTime=$started} -ErrorAction SilentlyContinue |
        Select-Object TimeCreated,Id,@{n='HumRah';e={$_.Message -match 'HumRah'}},@{n='LocalDB';e={$_.Message -match 'LocalDB|Local Database Runtime'}}
}
