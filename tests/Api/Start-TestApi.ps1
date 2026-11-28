param([switch]$IsolationVerified, [switch]$UseProvidedSigningKey, [switch]$SkipBuild, [ValidateSet('Debug','Release')][string]$Configuration='Debug')
$ErrorActionPreference = 'Stop'
if (-not $IsolationVerified) {
    throw 'Review test DB, JWT and storage isolation first.'
}
if (-not $env:HUMRAH_TEST_CONNECTION) {
    throw 'Set the test connection in this session first.'
}
if (Get-NetTCPConnection -LocalPort 5285 -State Listen `
    -ErrorAction SilentlyContinue) {
    throw 'Port 5285 already in use. Do not kill unknown process.'
}
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$api = Join-Path $root 'fyp_Humrah\fyp_Humrah.csproj'
# Har run ke liye alag signing key; console ya disk par print nahi karni.
if ($UseProvidedSigningKey) {
    # Signed JWT negative cases ke liye caller ki ephemeral key memory mein use karo.
    if (-not $env:HUMRAH_TEST_JWT_KEY) { throw 'Isolated signing key is required.' }
} else {
    $keyBytes = New-Object byte[] 64
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($keyBytes) } finally { $rng.Dispose() }
    $env:HUMRAH_TEST_JWT_KEY = [Convert]::ToBase64String($keyBytes)
    [Array]::Clear($keyBytes, 0, $keyBytes.Length)
}
$env:Jwt__Key = $env:HUMRAH_TEST_JWT_KEY
$env:Jwt__Issuer = 'HumRah.Testing'
$env:Jwt__Audience = 'HumRah.Testing'
$env:ASPNETCORE_ENVIRONMENT = 'Testing'
$env:DOTNET_ENVIRONMENT = 'Testing'
$env:ConnectionStrings__DefaultConnection = `
    $env:HUMRAH_TEST_CONNECTION
$env:ASPNETCORE_URLS = 'http://127.0.0.1:5285'
try {
    # Launch profile ke Development overrides use nahi karne.
    if ($SkipBuild) {
        # Apphost executable optional hai; verified compiled DLL seedha run karo.
        $dll=Join-Path (Split-Path $api) "bin/$Configuration/net10.0/fyp_Humrah.dll"
        Push-Location (Split-Path $api)
        try { dotnet $dll } finally { Pop-Location }
    } else {
        dotnet run --project $api --configuration $Configuration --no-launch-profile
    }
    if ($LASTEXITCODE -ne 0) { throw 'Test API exited with error.' }
}
finally {
    Remove-Item Env:ConnectionStrings__DefaultConnection `
        -ErrorAction SilentlyContinue
    Remove-Item Env:ASPNETCORE_ENVIRONMENT -ErrorAction SilentlyContinue
    Remove-Item Env:DOTNET_ENVIRONMENT -ErrorAction SilentlyContinue
    Remove-Item Env:ASPNETCORE_URLS -ErrorAction SilentlyContinue
    Remove-Item Env:Jwt__Key,Env:Jwt__Issuer,Env:Jwt__Audience,Env:HUMRAH_TEST_JWT_KEY `
        -ErrorAction SilentlyContinue
}


