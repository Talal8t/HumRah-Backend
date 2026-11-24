param([string]$StagePath = 'D:\fyp_Humrah\fyp_Humrah\bin\HumRahIisStage')
$ErrorActionPreference = 'Stop'
$live = 'D:\HumRahPublished'
$pool = 'HumRahAPI'
$appcmd = Join-Path $env:windir 'System32\inetsrv\appcmd.exe'

function Invoke-AppCmd {
    param([string[]]$Arguments)
    $output = & $appcmd @Arguments
    if ($LASTEXITCODE -ne 0) { throw "AppCmd failed: $($Arguments -join ' ')" }
    return $output
}
function Get-Status {
    param([string]$Route, [string]$Method = 'Get', [string]$Body)
    $request = @{ Uri = "http://localhost:8081$Route"; Method = $Method; UseBasicParsing = $true; TimeoutSec = 8 }
    if ($Body) { $request.Body = $Body; $request.ContentType = 'application/json' }
    try { return [int](Invoke-WebRequest @request).StatusCode }
    catch { if ($_.Exception.Response) { return [int]$_.Exception.Response.StatusCode }; throw }
}

$principal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if (!$principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Open PowerShell as Administrator and run this script again.'
}
$physicalPath = (Invoke-AppCmd @('list','vdir',"$pool/",'/text:physicalPath')).Trim()
$physicalPath = [Environment]::ExpandEnvironmentVariables($physicalPath)
if ([IO.Path]::GetFullPath($physicalPath).TrimEnd('\') -ne $live) { throw 'Unexpected IIS physical path.' }
$boundPool = (Invoke-AppCmd @('list','app',"$pool/",'/text:applicationPool')).Trim()
if ($boundPool -ne $pool) { throw 'Unexpected IIS application pool.' }
if ((Invoke-AppCmd @('list','apppool',$pool,'/text:state')).Trim() -ne 'Started') { throw 'Expected an already-running pool.' }

$dll = Join-Path $StagePath 'fyp_Humrah.dll'
foreach ($name in @('fyp_Humrah.dll','fyp_Humrah.deps.json','fyp_Humrah.runtimeconfig.json')) {
    if (!(Test-Path -LiteralPath (Join-Path $StagePath $name) -PathType Leaf)) { throw "Missing staged file: $name" }
}
if (![Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes($dll)).Contains('RideHistoryController')) {
    throw 'Staged assembly is missing RideHistoryController.'
}

# Site ki settings aur uploads ko touch kiye baghair sirf badle hue runtime files copy karo.
$files = @(Get-ChildItem -LiteralPath $StagePath -File | Where-Object {
    $_.Extension -eq '.dll' -or $_.Name -in @('fyp_Humrah.deps.json','fyp_Humrah.runtimeconfig.json')
} | Where-Object {
    $target = Join-Path $live $_.Name
    !(Test-Path -LiteralPath $target -PathType Leaf) -or
        (Get-FileHash -LiteralPath $_.FullName).Hash -ne (Get-FileHash -LiteralPath $target).Hash
})
$stamp = 'HumRah-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff')
$backup = Join-Path 'D:\HumRahDeploymentBackups' $stamp
New-Item -ItemType Directory -Path $backup | Out-Null
Invoke-AppCmd @('add','backup',$stamp) | Out-Null
foreach ($file in $files) {
    $target = Join-Path $live $file.Name
    if (Test-Path -LiteralPath $target -PathType Leaf) { Copy-Item -LiteralPath $target -Destination $backup }
}
$files.Name | Set-Content -LiteralPath (Join-Path $backup 'deployment-files.txt')

$stopped = $false
$changed = New-Object 'System.Collections.Generic.List[string]'
try {
    if ($files.Count -gt 0) {
        Invoke-AppCmd @('stop','apppool',"/apppool.name:$pool") | Out-Null
        $stopped = $true
        foreach ($file in $files) {
            $changed.Add($file.Name)
            Copy-Item -LiteralPath $file.FullName -Destination (Join-Path $live $file.Name) -Force
        }
        Invoke-AppCmd @('start','apppool',"/apppool.name:$pool") | Out-Null
        $stopped = $false
    }
    Invoke-AppCmd @('recycle','apppool',"/apppool.name:$pool") | Out-Null
    $deadline = (Get-Date).AddSeconds(45)
    do {
        try {
            $rider = Get-Status '/api/rider/ride-history'
            $driver = Get-Status '/api/driver/ride-history'
            $invalidLogin = Get-Status '/api/auth/login' Post '{"identifier":"humrah-deploy-smoke@example.invalid","password":"invalid-smoke-test"}'
            if ($rider -eq 401 -and $driver -eq 401 -and $invalidLogin -eq 401) {
                Write-Output "PASS: new routes require authentication and invalid login returns 401. Backup: $backup"
                return
            }
        } catch { Write-Verbose 'IIS is still starting.' }
        Start-Sleep -Seconds 2
    } while ((Get-Date) -lt $deadline)
    throw 'Release smoke tests failed.'
} catch {
    $deploymentError = $_
    if ($changed.Count -gt 0) {
        if (!$stopped) { Invoke-AppCmd @('stop','apppool',"/apppool.name:$pool") | Out-Null; $stopped = $true }
        foreach ($name in $changed) {
            $saved = Join-Path $backup $name
            $target = Join-Path $live $name
            if (Test-Path -LiteralPath $saved -PathType Leaf) {
                Copy-Item -LiteralPath $saved -Destination $target -Force
            } elseif (Test-Path -LiteralPath $target -PathType Leaf) {
                Remove-Item -LiteralPath $target -Force
            }
        }
    }
    if ($stopped) { Invoke-AppCmd @('start','apppool',"/apppool.name:$pool") | Out-Null }
    throw "Deployment failed: $deploymentError. Backup: $backup"
}
