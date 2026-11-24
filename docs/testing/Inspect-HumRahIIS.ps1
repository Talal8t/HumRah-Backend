$ErrorActionPreference = 'Stop'
$principal = [Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent())
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) { throw 'Run this diagnostic in Administrator PowerShell.' }
# Sirf IIS identity aur profile settings parho; secret values print nahi hoti.
$appcmd = Join-Path $env:windir 'System32/inetsrv/appcmd.exe'
& $appcmd list site HumRahAPI
& $appcmd list apppool HumRahAPI /text:processModel.identityType
& $appcmd list apppool HumRahAPI /text:processModel.loadUserProfile
& $appcmd list vdir 'HumRahAPI/' /text:physicalPath
sqllocaldb info MSSQLLocalDB
Get-WinEvent -FilterHashtable @{LogName='Application';StartTime=(Get-Date).AddMinutes(-20)} -MaxEvents 100 | Where-Object { $_.ProviderName -match 'IIS|ASP.NET|.NET Runtime' } | Select-Object TimeCreated,ProviderName,Id,LevelDisplayName
