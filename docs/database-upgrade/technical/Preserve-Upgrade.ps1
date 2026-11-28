$ErrorActionPreference='Stop'
$cp=(Get-Content tests/.local/main-upgrade-current.txt).Trim()
# Roman Urdu: sirf checkpoint folders mein copies; koi asal file delete nahin karni.
$files=@(git ls-files --cached --others --exclude-standard)|Where-Object {$_ -notmatch '(^|/)(node_modules|bin|obj|\.local|\.git)/' -and (Test-Path -LiteralPath $_ -PathType Leaf)}
Add-Type -AssemblyName System.IO.Compression
$zip=[IO.Compression.ZipFile]::Open((Join-Path $cp 'source-config.zip'),[IO.Compression.ZipArchiveMode]::Create)
try{foreach($file in $files){[IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,(Join-Path (Get-Location) $file),$file,[IO.Compression.CompressionLevel]::Fastest)|Out-Null}}finally{$zip.Dispose()}
git rev-parse HEAD|Set-Content (Join-Path $cp 'head.txt');git status --porcelain|Set-Content (Join-Path $cp 'status.txt')
Get-ChildItem fyp_Humrah -Directory -Recurse | Where-Object {$_.Name -match 'PrivateUploads|Uploads' -and $_.FullName -notmatch '\\(obj|bin)\\'} | Select-Object FullName | ConvertTo-Json|Set-Content (Join-Path $cp 'storage-paths.json')
$storage=Get-ChildItem fyp_Humrah -Recurse -File -Filter '*Storage*.cs'|Select-String 'Root|Private|ContentRoot|Path.Combine'|Select-Object -First 25
$storage|ForEach-Object {$_.Line}|Write-Output
$backup='C:\Users\UC\HumRah-main-preupgrade-'+(Get-Date -Format yyyyMMdd-HHmmss)+'.bak'
Set-Content (Join-Path $cp 'backup-path.txt') $backup
$sql="IF EXISTS(SELECT 1 FROM sys.dm_exec_sessions WHERE session_id=71 AND open_transaction_count>0) THROW 50000,'SSMS has open transaction; stop.',1; IF EXISTS(SELECT 1 FROM sys.dm_exec_sessions WHERE session_id=71 AND database_id=DB_ID('fyp_Humrah') AND program_name LIKE 'Microsoft SQL Server Management Studio%') KILL 71; BACKUP DATABASE [fyp_Humrah] TO DISK=N'$backup' WITH COPY_ONLY,CHECKSUM; RESTORE VERIFYONLY FROM DISK=N'$backup' WITH CHECKSUM; RESTORE HEADERONLY FROM DISK=N'$backup';"
$sql|Set-Content (Join-Path $cp 'backup.sql')
& sqlcmd -S '(localdb)\MSSQLLocalDB' -E -l 5 -t 120 -b -i (Join-Path $cp 'backup.sql') -o (Join-Path $cp 'backup-evidence.txt')
if($LASTEXITCODE){throw 'Backup or verification failed'}
Write-Output 'PASS: source/config checkpoint, idle main SSMS connection stopped, fresh COPY_ONLY/CHECKSUM backup and VERIFYONLY.'
