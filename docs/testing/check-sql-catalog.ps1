$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '..\..\fyp_Humrah'
$base = Get-Content -Raw (Join-Path $project 'appsettings.json') | ConvertFrom-Json
$development = Get-Content -Raw (Join-Path $project 'appsettings.Development.json') | ConvertFrom-Json
$connection = $development.ConnectionStrings.DefaultConnection
if (-not $connection) { $connection = $base.ConnectionStrings.DefaultConnection }
$options = [System.Data.SqlClient.SqlConnectionStringBuilder]::new($connection)
if ($options.InitialCatalog -ne 'fyp_Humrah') { throw 'Unexpected database; audit stopped.' }
$options['Connect Timeout'] = 5
$hostName = (($options.DataSource -replace '^tcp:', '') -split '[\\,]')[0]
try {
    $resolution = [System.Net.Dns]::GetHostAddressesAsync($hostName)
    if (-not $resolution.Wait(4000)) { throw 'DNS timed out.' }
    Write-Output 'SQL host DNS resolution succeeded.'
} catch { Write-Output 'SQL host DNS resolution failed or timed out.' }
$db = [System.Data.SqlClient.SqlConnection]::new($options.ConnectionString)
try {
    $db.Open()
    $cmd = $db.CreateCommand()
    $cmd.CommandTimeout = 5
    $cmd.CommandText = "SELECT DB_NAME() AS DatabaseName, HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'VIEW DEFINITION') AS CanViewDefinition; SELECT TABLE_NAME, COLUMN_NAME, DATA_TYPE, IS_NULLABLE FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME IN ('RideShare','RideLiveStatus','RideSeat','RideRequest','RideBooking','Stopover','RideEvent','RideCostCalculation'); SELECT OBJECT_NAME(object_id) AS TableName, name, is_unique FROM sys.indexes WHERE OBJECT_NAME(object_id) IN ('RideShare','RideLiveStatus','RideSeat','RideBooking','RideCostCalculation'); SELECT OBJECT_NAME(parent_object_id) AS TableName, name, definition FROM sys.check_constraints WHERE OBJECT_NAME(parent_object_id) IN ('RideShare','RideLiveStatus','RideSeat','RideRequest','RideBooking','Stopover','RideEvent','RideCostCalculation'); SELECT OBJECT_NAME(parent_object_id) AS TableName, name FROM sys.foreign_keys WHERE OBJECT_NAME(parent_object_id) IN ('RideShare','RideLiveStatus','RideSeat','RideRequest','RideBooking','Stopover','RideEvent','RideCostCalculation'); SELECT DISTINCT RideStatus FROM dbo.RideShare; SELECT DISTINCT BookingStatus FROM dbo.RideBooking; SELECT DISTINCT ParticipantRole, TravelStatus FROM dbo.RideLiveStatus;"
    $table = [System.Data.DataSet]::new()
    $adapter = [System.Data.SqlClient.SqlDataAdapter]::new($cmd)
    $null = $adapter.Fill($table)
    foreach ($result in $table.Tables) { $result | Format-Table -AutoSize }
} catch [System.Data.SqlClient.SqlException] {
    Write-Output ('SQL connection or catalog query failed. Error number: ' + $_.Exception.Number)
    exit 1
} finally { $db.Dispose() }
