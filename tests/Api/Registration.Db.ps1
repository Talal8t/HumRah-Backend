Add-Type -AssemblyName System.Data
function Read-RegistrationSql($Sql, $Values = @{}) {
    # Sirf parameterized read. Hash sirf in-memory verifier ko milta hai.
    $db = [System.Data.SqlClient.SqlConnection]::new($env:HUMRAH_TEST_CONNECTION)
    try {
        $db.Open()
        if ($db.Database -ne 'fyp_Humrah_Test') { throw 'Unexpected catalog.' }
        $cmd = $db.CreateCommand()
        $cmd.CommandText = $Sql
        foreach ($key in $Values.Keys) {
            $v = $Values[$key]
            if ($null -eq $v) { $v = [DBNull]::Value }
            $null = $cmd.Parameters.AddWithValue("@$key", $v)
        }
        $reader = $cmd.ExecuteReader()
        try {
            while ($reader.Read()) {
                $row = @{}
                for ($i = 0; $i -lt $reader.FieldCount; $i++) {
                    $row[$reader.GetName($i)] = if ($reader.IsDBNull($i)) { $null } else { $reader.GetValue($i) }
                }
                $row
            }
        } finally { $reader.Dispose(); $cmd.Dispose() }
    } finally { $db.Dispose() }
}
function Assert-RegistrationIsolation {
    $null = Assert-TestListener
    $proof = Read-RegistrationSql "SELECT DB_NAME() AS Catalog, ORIGINAL_LOGIN() AS LoginName, ISNULL(HAS_DBACCESS('fyp_Humrah'),0) AS OriginalAccess, IS_SRVROLEMEMBER('sysadmin') AS Administrator"
    if ($proof.Catalog -ne 'fyp_Humrah_Test' -or $proof.LoginName -ne 'humrah_test_user' -or $proof.OriginalAccess -ne 0 -or $proof.Administrator -ne 0) {
        throw 'SQL isolation not verified.'
    }
}
function Get-RegistrationCounts {
    Read-RegistrationSql 'SELECT (SELECT COUNT(*) FROM dbo.[User]) AS Users, (SELECT COUNT(*) FROM dbo.EmergencyContact) AS Contacts'
}
function Find-RegistrationUser($Body) {
    $email = $Body.emailAddress
    if ($email) { $email = $email.Trim().ToUpperInvariant() }
    $phone = $Body.phoneNumber
    if ($phone) {
        $phone = $phone.Trim() -replace '[ -]', ''
        if ($phone -match '^03[0-9]{9}$') { $phone = '+92' + $phone.Substring(1) }
    }
    Read-RegistrationSql 'SELECT UserId, UserName, Email, NormalizedEmail, PhoneNumber, EmailConfirmed, PhoneNumberConfirmed, CurrentMode, DriverVerified, FullName, Gender FROM dbo.[User] WHERE NormalizedEmail=@email OR PhoneNumber=@phone' @{email=$email;phone=$phone}
}
function Get-RegistrationContacts($Id) {
    Read-RegistrationSql 'SELECT ContactName, PhoneNumber, Relationship, IsPrimary, IsActive FROM dbo.EmergencyContact WHERE UserId=@id ORDER BY ContactId' @{id=$Id}
}
