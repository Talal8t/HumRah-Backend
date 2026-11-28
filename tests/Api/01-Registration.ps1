param([switch]$IsolationVerified)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
if (-not $IsolationVerified) {
    throw 'Lecture 60 isolation must be verified again.'
}
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
if ((git -C $root branch --show-current).Trim() -ne 'main') {
    throw 'Stop: main branch required.'
}
. (Join-Path $PSScriptRoot 'Common.ps1')
. (Join-Path $PSScriptRoot 'Registration.Db.ps1')
. (Join-Path $PSScriptRoot 'Registration.Cases.ps1')

# Har run ki alag identity; purane users ko delete nahi karna.
$runId = [Guid]::NewGuid().ToString('N')
$results = New-Object 'System.Collections.Generic.List[object]'
$dir = Join-Path $root 'tests\Reports'
New-Item -ItemType Directory -Path $dir -Force | Out-Null

function Add-RegistrationResult {
    param([string]$Id, [string]$Status,
          [string]$Expected, [string]$Actual)
    # Report mein secret, raw body ya private data nahi.
    $results.Add([pscustomobject]@{
        RunId = $runId; Scenario = $Id; Status = $Status
        Expected = $Expected; Actual = $Actual
    })
}

$runLock = $null
try {
    # Aik waqt mein aik runner, warna whole-table deltas bharosemand nahi.
    $runLock = [IO.File]::Open((Join-Path $root "tests/.local/registration.lock"),
        [IO.FileMode]::OpenOrCreate, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None)
    # Database name, principal aur listener ka actual proof.
    Assert-RegistrationIsolation
    $cases = @(Get-RegistrationCases -RunId $runId)
    if ($cases.Count -eq 0) { throw 'No cases generated.' }
    $ids = @($cases | ForEach-Object { $_.Id })
    if (@($ids | Select-Object -Unique).Count -ne $ids.Count) {
        throw 'Duplicate scenario IDs.'
    }
    $requiredIds = 1..28 | ForEach-Object { "R{0:D2}" -f $_ }
    foreach ($id in $requiredIds) {
        if ($id -notin $ids) { throw "Missing scenario: $id" }
    }
    foreach ($case in $cases) {
        try {
            # Arrange, Act, Assert: case apna fixture khud banaye.
            $outcome = & $case.Execute $case.Id
            if ($null -eq $outcome -or
                @($outcome).Count -ne 1 -or
                $outcome.Status -notin @(
                    'PASS','FAIL','ERROR','BLOCKED','N/A')) {
                throw 'Invalid scenario result.'
            }
            Add-RegistrationResult $case.Id $outcome.Status `
                $outcome.Expected $outcome.Actual
        }
        catch {
            # Exception ka type safe hai; message mein secret ho sakta hai.
            Add-RegistrationResult $case.Id 'ERROR' 'Scenario executes' `
                ('Exception: ' + $_.Exception.GetType().Name)
        }
    }
}
catch {
    Add-RegistrationResult 'RUN' 'BLOCKED' 'Verified setup and cases' `
        ('Preflight failed: ' + $_.Exception.GetType().Name)
}
finally {
    if ($runLock) { $runLock.Dispose() }
    $file = Join-Path $dir "Lecture61-$runId.csv"
    $results | Export-Csv -Path $file -NoTypeInformation
    $results | Format-Table Scenario, Status, Expected, Actual -AutoSize
    # Existing Common.ps1 client disposal contract inspect karna.
    if ($null -ne (Get-Variable Client -Scope Script `
        -ErrorAction SilentlyContinue)) {
        if ($null -ne $script:Client) { $script:Client.Dispose() }
    }
}
if ($results.Count -eq 0 -or @($results | Where-Object {
        $_.Status -in @('FAIL','ERROR','BLOCKED')
    }).Count -gt 0) {
    throw 'Registration has unresolved results. Review sanitized report.'
}

