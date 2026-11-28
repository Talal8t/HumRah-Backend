param([switch]$IsolationVerified, [string[]]$Only)
$ErrorActionPreference='Stop'
if (!$IsolationVerified -or !$env:HUMRAH_TEST_CONNECTION) { throw 'Test connection and verified isolation required.' }
. (Join-Path $PSScriptRoot 'Common.ps1')
. (Join-Path $PSScriptRoot 'Registration.Db.ps1')
$root=(Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
if ((git -C $root branch --show-current) -ne 'main') { throw 'main required.' }

function Invoke-BatchRestart {
    $listener=@(Get-NetTCPConnection -LocalPort 5285 -State Listen -ErrorAction SilentlyContinue)
    if ($listener.Count) {
        # Unknown process ko kabhi stop nahi karna.
        $evidence=Assert-TestListener
        $before=$evidence.Pid
        Stop-Process -Id $before
        Wait-Process -Id $before -Timeout 15 -ErrorAction SilentlyContinue
    }
    $env:HUMRAH_TEST_JWT_KEY=[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(64))
    $launcher=Join-Path $PSScriptRoot 'Start-TestApi.ps1'
    $engine=(Get-Process -Id $PID).Path
    $process=Start-Process -FilePath $engine -ArgumentList @('-NoProfile','-File',('"' + $launcher + '"'),'-IsolationVerified','-UseProvidedSigningKey') -WorkingDirectory $root -PassThru -WindowStyle Hidden
    $deadline=[DateTime]::UtcNow.AddSeconds(90)
    do {
        if ($process.HasExited) { throw 'Testing launcher exited.' }
        try {
            Assert-RegistrationIsolation
            return
        } catch { Start-Sleep -Milliseconds 700 }
    } while ([DateTime]::UtcNow -lt $deadline)
    throw 'Timed out waiting for isolated Testing listener.'
}
try {

    Invoke-BatchRestart
    $batchParameters=@{IsolationVerified=$true}
    if ($Only) { $batchParameters.Only=$Only }
    & (Join-Path $PSScriptRoot 'Batch01-AccountManagement.ps1') @batchParameters
    exit $LASTEXITCODE
} finally {
    Remove-Item Env:HUMRAH_TEST_JWT_KEY -ErrorAction SilentlyContinue
    $script:Client.Dispose()
}

