#Requires -RunAsAdministrator
$ErrorActionPreference = 'Stop'
$appcmd = Join-Path $env:windir 'System32\inetsrv\appcmd.exe'
$pool = 'HumRahAPI'
$root = 'D:\HumRahPublished'
$config = Join-Path $root 'appsettings.Production.json'

function Get-IisValue([string]$object, [string]$name, [string]$field) {
    $value = & $appcmd list $object $name "/text:$field"
    if ($LASTEXITCODE -ne 0 -or -not $value) { throw "Cannot read IIS $object $name." }
    return ($value -join '').Trim()
}

function Restart-HumRahPool {
    & $appcmd recycle apppool $pool
    if ($LASTEXITCODE -ne 0) { throw 'HumRahAPI pool recycle failed.' }
}

if ((Get-IisValue 'app' 'HumRahAPI/' 'applicationPool') -ne $pool -or
    (Get-IisValue 'vdir' 'HumRahAPI/' 'physicalPath').TrimEnd('\') -ne $root -or
    (Get-IisValue 'apppool' $pool 'processModel.identityType') -ne 'ApplicationPoolIdentity' -or
    (Get-IisValue 'apppool' $pool 'processModel.loadUserProfile') -ne 'true') {
    throw 'IIS path, application pool identity or profile setting differs from the expected deployment.'
}

# Pehle shared instance aur existing database verify karo.
& sqlcmd -S '(localdb)\.\HumRahShared' -E -d fyp_Humrah -l 5 -t 5 -b -Q 'SET NOCOUNT ON; SELECT DB_NAME() AS DatabaseName;'
if ($LASTEXITCODE -ne 0) { throw 'Shared LocalDB query failed. Production configuration was not changed.' }

$json = Get-Content -LiteralPath $config -Raw | ConvertFrom-Json
if (-not $json.Jwt.Key) { throw 'Production JWT key is missing.' }
if (-not $json.ConnectionStrings) {
    $json | Add-Member -NotePropertyName ConnectionStrings -NotePropertyValue ([pscustomobject]@{})
}
$json.ConnectionStrings | Add-Member -NotePropertyName DefaultConnection -Force -NotePropertyValue 'Server=(localdb)\.\HumRahShared;Database=fyp_Humrah;Trusted_Connection=True;TrustServerCertificate=True;'

# Backup user ke local profile mein rakho, IIS site folder mein nahi.
$backupDir = Join-Path $env:LOCALAPPDATA 'HumRah-IIS-backups'
New-Item -ItemType Directory -Path $backupDir -Force | Out-Null
$backup = Join-Path $backupDir ([guid]::NewGuid().ToString('N') + '.Production.json')
Copy-Item -LiteralPath $config -Destination $backup
$IisBackup = 'HumRah-before-LocalDB-' + [guid]::NewGuid().ToString('N')
& $appcmd add backup $IisBackup
if ($LASTEXITCODE -ne 0) { throw 'IIS configuration backup failed.' }

try {
    [System.IO.File]::WriteAllText($config, ($json | ConvertTo-Json -Depth 32), [System.Text.UTF8Encoding]::new($false))
    Restart-HumRahPool
    $probe = @{
        Uri = 'http://localhost:8081/api/auth/login'
        Method = 'POST'
        ContentType = 'application/json'
        Body = '{"identifier":"humrah-iis-deployment-check@example.invalid","password":"Invalid-test-only"}'
        TimeoutSec = 30
        UseBasicParsing = $true
    }
    try {
        $status = [int](Invoke-WebRequest @probe).StatusCode
    } catch {
        if (-not $_.Exception.Response) { throw }
        $status = [int]$_.Exception.Response.StatusCode
    }
    if ($status -ne 401) { throw "IIS login probe returned HTTP $status; expected 401." }
    Write-Output 'PASS: IIS invalid login returned HTTP 401 using the shared alias.'
} catch {
    $failure = $_
    Copy-Item -LiteralPath $backup -Destination $config -Force
    Restart-HumRahPool
    throw $failure
}
