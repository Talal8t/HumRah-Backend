param([switch]$IsolationVerified, [ValidateSet('Login','JWT','Profile','Contacts','Modes')][string[]]$Only)
$ErrorActionPreference='Stop'
if (!$IsolationVerified -or (git -C (Join-Path $PSScriptRoot '../..') branch --show-current) -ne 'main') { throw 'Verified Testing environment and main branch required.' }
. (Join-Path $PSScriptRoot 'Common.ps1')
. (Join-Path $PSScriptRoot 'Registration.Db.ps1')
. (Join-Path $PSScriptRoot 'Registration.Cases.ps1')
$root=(Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$rows=[Collections.Generic.List[object]]::new()
$prefix='/api/profile'
function Check($Name, $Expected, $Actual, [bool]$Persistence=$true) {
    # Expected status pehle tay hota hai. SQL check bhi pass hona zaroori hai.
    $rows.Add([pscustomobject]@{Feature=$feature;Case=$Name;Status=$(if ("$Expected" -ceq "$Actual" -and $Persistence) {'PASS'} else {'FAIL'});Expected="$Expected";Actual="$Actual";Database=$Persistence})
}
function Skip($Name,$Status,$Reason) {
    $rows.Add([pscustomobject]@{Feature=$feature;Case=$Name;Status=$Status;Expected='';Actual=$Reason;Database=''})
}
function Api($Method,$Path,$Body=$null,$Token='') {
    Invoke-TestApi -Method $Method -Path $Path -Body $Body -Token $Token
}
function SignIn($Identifier,$Password) {
    Api POST '/api/auth/login' @{identifier=$Identifier;password=$Password}
}
function Fixture([switch]$PhoneOnly,[switch]$WithPhone) {
    $b=New-RegistrationBody
    if ($PhoneOnly) { $b.emailAddress=$null }
    if ($PhoneOnly -or $WithPhone) { $b.phoneNumber=New-RegistrationPhone }
    $r=Test-SignupAttempt $b 200
    if (!$r.OK) { throw 'Synthetic fixture signup failed.' }
    [pscustomobject]@{Id=$r.Reply.Data.userId;Token=$r.Reply.Data.accessToken;Body=$b}
}
function UserRow($Id) {
    Read-RegistrationSql 'SELECT UserId,FullName,Gender,Email,NormalizedEmail,PhoneNumber,EmailConfirmed,PhoneNumberConfirmed,DriverVerified,CurrentMode,ProfileImageUrl,AccessFailedCount,LockoutEnd FROM dbo.[User] WHERE UserId=@id' @{id=[int]$Id}
}
function ContactRows($Id) {
    @(Read-RegistrationSql 'SELECT ContactId,ContactName,PhoneNumber,Relationship,IsPrimary,IsActive FROM dbo.EmergencyContact WHERE UserId=@id ORDER BY ContactId' @{id=[int]$Id})
}
function ContactBody($Name,$Phone) { @{contactName=$Name;phoneNumber=$Phone;relationship='Sibling'} }
function BatchHttp($Items) {
    $null=Assert-TestListener
    # Barrier dono requests ko tayyar hone deta hai phir unhein saath release karta hai.
    if (!('HumRahAccountDispatch' -as [type])) {
        Add-Type -ReferencedAssemblies ([Net.Http.HttpClient].Assembly.Location) -TypeDefinition @'
using System.Net.Http;
using System.Threading.Tasks;
public static class HumRahAccountDispatch
{
    public static Task<HttpResponseMessage>[] Start(HttpClient client, HttpRequestMessage[] requests)
    {
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var tasks = new Task<HttpResponseMessage>[requests.Length];
        for (int i = 0; i < requests.Length; i++) tasks[i] = Send(client, requests[i], gate.Task);
        gate.SetResult(true);
        return tasks;
    }
    private static async Task<HttpResponseMessage> Send(HttpClient client, HttpRequestMessage request, Task gate)
    {
        await gate.ConfigureAwait(false);
        return await client.SendAsync(request).ConfigureAwait(false);
    }
}
'@
    }
    $messages=@()
    try {
        foreach($item in $Items) {
            if ($item.Path -notmatch '^/api/[A-Za-z0-9/-]+$') { throw 'Unsafe test path.' }
            $m=[Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::new($item.Method),$script:TestBaseUrl+$item.Path)
            $messages+=$m
            if ($item.Token) {$m.Headers.Authorization=[Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$item.Token)}
            if ($null -ne $item.Body) {$m.Content=[Net.Http.StringContent]::new($item.Body,[Text.Encoding]::UTF8,'application/json')}
        }
        foreach($task in [HumRahAccountDispatch]::Start($script:Client,[Net.Http.HttpRequestMessage[]]$messages)) {
            $r=$task.GetAwaiter().GetResult()
            try { [int]$r.StatusCode } finally { $r.Dispose() }
        }
    } finally { foreach($m in $messages){$m.Dispose()} }
}
function Photo($Method,$Token,$Bytes,$Type,$Name) {
    $null=Assert-TestListener
    $m=[Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::new($Method),"$script:TestBaseUrl/api/profile/photo")
    try {
        if($Token){$m.Headers.Authorization=[Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$Token)}
        if($Method -eq 'PUT'){
            $m.Content=[Net.Http.MultipartFormDataContent]::new()
            $content=[Net.Http.ByteArrayContent]::new($Bytes)
            $content.Headers.ContentType=[Net.Http.Headers.MediaTypeHeaderValue]::new($Type)
            $m.Content.Add($content,'image',$Name)
        }
        $r=$script:Client.SendAsync($m).GetAwaiter().GetResult()
        try { [pscustomobject]@{Status=[int]$r.StatusCode;Bytes=$r.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();Cache=[string]$r.Headers.CacheControl} }
        finally { $r.Dispose() }
    } finally { $m.Dispose() }
}
function Base64Url([byte[]]$Bytes) { [Convert]::ToBase64String($Bytes).TrimEnd('=').Replace('+','-').Replace('/','_') }
function SignedToken($Claims) {
    $h=Base64Url ([Text.Encoding]::UTF8.GetBytes('{"alg":"HS256","typ":"JWT"}'))
    $p=Base64Url ([Text.Encoding]::UTF8.GetBytes(($Claims | ConvertTo-Json -Compress)))
    $mac=[Security.Cryptography.HMACSHA256]::new([Convert]::FromBase64String($env:HUMRAH_TEST_JWT_KEY))
    try { $h+'.'+$p+'.'+(Base64Url ($mac.ComputeHash([Text.Encoding]::ASCII.GetBytes("$h.$p")))) }
    finally {$mac.Dispose()}
}
function TestLogin {
    $a=Fixture -WithPhone
    $pw=$a.Body.password
    $email=$a.Body.emailAddress
    foreach($item in @(@{N='Email';V=$email},@{N='Phone';V=$a.Body.phoneNumber},@{N='Normalized email';V=" $($email.ToUpperInvariant()) "},@{N='Normalized phone';V=('+92 '+$a.Body.phoneNumber.Substring(1))})){
        $r=SignIn $item.V $pw
        Check $item.N 200 $r.Status ($r.Data.userId -eq $a.Id -and [bool]$r.Data.accessToken -and (UserRow $a.Id).AccessFailedCount -eq 0)
    }
    $r=SignIn $email $pw
    Check 'Public response fields only' 'accessToken,message,tokenType,userId' (($r.Data.PSObject.Properties.Name | Sort-Object) -join ',')
    Check 'Wrong password' 401 (SignIn $email ($pw+'wrong')).Status ((UserRow $a.Id).AccessFailedCount -eq 1)
    Check 'Unregistered account' 401 (SignIn ([guid]::NewGuid().ToString('N')+'@example.test') $pw).Status
    Check 'Empty credentials' 400 (SignIn '' '').Status
    Check 'Wrong JSON types' 400 (Api POST '/api/auth/login' @{identifier=@{bad=1};password=$pw}).Status
    Check 'Password hash verified by Identity' 200 (SignIn $email $pw).Status ((UserRow $a.Id).AccessFailedCount -eq 0)
    $statuses=foreach($i in 1..5){(SignIn $email ($pw+'wrong')).Status}
    $lock=UserRow $a.Id
    Check 'Five failures trigger lockout' '401,401,401,401,401' ($statuses -join ',') ($null -ne $lock.LockoutEnd -and ([DateTimeOffset]$lock.LockoutEnd -gt [DateTimeOffset]::UtcNow))
    Check 'Correct password while locked' 401 (SignIn $email $pw).Status
    $legacy=Fixture -PhoneOnly
    $local=$legacy.Body.phoneNumber
    $setLegacy=Read-RegistrationSql @'
IF DB_NAME() <> N'fyp_Humrah_Test' OR ORIGINAL_LOGIN() <> N'humrah_test_user'
   OR ISNULL(HAS_DBACCESS(N'fyp_Humrah'),0) <> 0
    THROW 50000, 'Invalid test fixture target.', 1;
UPDATE dbo.[User] SET PhoneNumber=@local
WHERE UserId=@id AND PhoneNumber=@canonical AND Email IS NULL;
SELECT @@ROWCOUNT AS Changed;
'@ @{id=$legacy.Id;local=$local;canonical=('+92'+$local.Substring(1))}
    $legacyLogin=SignIn $local $legacy.Body.password
    Check 'Legacy local-format account remains accessible' 200 $legacyLogin.Status ($setLegacy.Changed -eq 1 -and $legacyLogin.Data.userId -eq $legacy.Id)
    $duplicate=New-RegistrationBody
    $duplicate.phoneNumber=$local
    $blocked=Test-SignupAttempt $duplicate 409
    Check 'Legacy local-format phone cannot be registered twice' 409 (($blocked.Actual -split ' ')[0]) $blocked.OK
    Skip 'Inactive account' 'N/A' 'No active-account flag in the Identity user mapping; Identity lockout tested separately.'
}
function TestJwt {
    $a=Fixture
    $b=Fixture
    $me='/api/auth/me'
    $r=Api GET $me $null $a.Token
    Check 'Valid token and correct identity' 200 $r.Status ($r.Data.userId -eq [string]$a.Id)
    Check 'Missing token' 401 (Api GET $me).Status
    Check 'Malformed token' 401 (Api GET $me $null 'invalid-token').Status
    $parts=$a.Token.Split('.')
    $parts[2]=$(if($parts[2][0] -eq 'A'){'B'}else{'A'}) + $parts[2].Substring(1)
    Check 'Modified signature' 401 (Api GET $me $null ($parts -join '.')).Status
    $foreign=@(Api GET "$prefix/emergency-contacts" $null $b.Token | ForEach-Object {$_.Data})[0].contactId
    Check 'Cross-user contact update' 404 (Api PUT "$prefix/emergency-contacts/$foreign" (ContactBody 'Unauthorized' '03000000006') $a.Token).Status (@(ContactRows $b.Id)[0].ContactName -ne 'Unauthorized')
    if(!$env:HUMRAH_TEST_JWT_KEY){
        foreach($name in 'Expired','Incorrect issuer','Incorrect audience','Missing subject','Malformed subject','Unknown subject'){Skip $name 'BLOCKED' 'Current listener key is intentionally unavailable. Run with a fresh isolated test key.'}
    } else {
        $now=[DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
        $claims=@{sub=[string]$a.Id;iss='HumRah.Testing';aud='HumRah.Testing';iat=$now-600;nbf=$now-600;exp=$now+600}
        $signed=Api GET $me $null (SignedToken $claims)
        Check 'Controlled signed token matches listener' 200 $signed.Status
        if($signed.Status -eq 200){
            foreach($name in 'Expired','Incorrect issuer','Incorrect audience','Missing subject','Malformed subject','Unknown subject'){
                $c=$claims.Clone()
                switch($name){
                    'Expired' {$c.exp=$now-120}
                    'Incorrect issuer' {$c.iss='HumRah.Wrong'}
                    'Incorrect audience' {$c.aud='HumRah.Wrong'}
                    'Missing subject' {$c.Remove('sub')}
                    'Malformed subject' {$c.sub='not-a-user-id'}
                    'Unknown subject' {$c.sub='2147483647'}
                }
                Check $name 401 (Api GET $me $null (SignedToken $c)).Status
            }
        }
    }
    if(Get-Command Invoke-BatchRestart -ErrorAction SilentlyContinue){
        Invoke-BatchRestart
        Check 'Previous token after test key rotation' 401 (Api GET $me $null $a.Token).Status
        $fresh=SignIn $a.Body.emailAddress $a.Body.password
        Check 'Fresh token after restart' 200 (Api GET $me $null $fresh.Data.accessToken).Status ((UserRow $a.Id).UserId -eq $a.Id)
    } else {Skip 'API restart and key rotation' 'BLOCKED' 'Run with the managed isolated listener to test restart.'}
}
function TestProfile {
    $a=Fixture
    $b=Fixture -PhoneOnly
    $pw=$a.Body.password
    $t=$a.Token
    $me=Api GET "$prefix/me" $null $t
    Check 'Profile retrieval' 200 $me.Status ($me.Data.userId -eq $a.Id)
    Check 'Profile without JWT' 401 (Api GET "$prefix/me").Status
    Check 'Completion with missing phone' 80 $me.Data.profileCompletion.percentage ($me.Data.profileCompletion.missingFields -contains 'phoneNumber')
    Check 'Personal information update' 204 (Api PUT "$prefix/personal" @{fullName='Updated Synthetic';gender='Female'} $t).Status ((UserRow $a.Id).FullName -eq 'Updated Synthetic' -and (UserRow $a.Id).Gender -eq 'Female')
    Check 'Invalid name' 400 (Api PUT "$prefix/personal" @{fullName=' ';gender='Male'} $t).Status ((UserRow $a.Id).FullName -eq 'Updated Synthetic')
    Check 'Gender length above SQL limit' 400 (Api PUT "$prefix/personal" @{fullName='Updated Synthetic';gender=('g'*21)} $t).Status ((UserRow $a.Id).Gender -eq 'Female')
    $newEmail=[guid]::NewGuid().ToString('N')+'@example.test'
    Check 'Add email on phone account' 204 (Api POST "$prefix/email" @{newEmail=$newEmail;currentPassword=$b.Body.password} $b.Token).Status ((UserRow $b.Id).Email -eq $newEmail)
    Check 'Add email already present' 409 (Api POST "$prefix/email" @{newEmail=$newEmail;currentPassword=$pw} $t).Status
    Check 'Duplicate email update' 409 (Api PUT "$prefix/email" @{newEmail=$newEmail;currentPassword=$pw} $t).Status ((UserRow $a.Id).Email -eq $a.Body.emailAddress)
    $longEmail=('a'*63)+'@'+('b'*63)+'.'+('c'*63)+'.'+('d'*60)+'.test'
    Check 'Oversized profile email' 400 (Api PUT "$prefix/email" @{newEmail=$longEmail;currentPassword=$pw} $t).Status ((UserRow $a.Id).Email -eq $a.Body.emailAddress)
    $changedEmail=[guid]::NewGuid().ToString('N')+'@example.test'
    Check 'Update email persists normalized identity' 204 (Api PUT "$prefix/email" @{newEmail=$changedEmail;currentPassword=$pw} $t).Status ((UserRow $a.Id).NormalizedEmail -ceq $changedEmail.ToUpperInvariant())
    Check 'Login after email update' 200 (SignIn $changedEmail $pw).Status
    $phone=New-RegistrationPhone
    Check 'Add phone in canonical form' 204 (Api POST "$prefix/phone" @{newPhoneNumber=$phone;currentPassword=$pw} $t).Status ((UserRow $a.Id).PhoneNumber -eq ('+92'+$phone.Substring(1)))
    Check 'Duplicate normalized signup phone' 409 (Api PUT "$prefix/phone" @{newPhoneNumber=$b.Body.phoneNumber;currentPassword=$pw} $t).Status ((UserRow $a.Id).PhoneNumber -eq ('+92'+$phone.Substring(1)))
    $updatedPhone=New-RegistrationPhone
    Check 'Update phone in canonical form' 204 (Api PUT "$prefix/phone" @{newPhoneNumber=$updatedPhone;currentPassword=$pw} $t).Status ((UserRow $a.Id).PhoneNumber -eq ('+92'+$updatedPhone.Substring(1)))
    Check 'Login after phone update' 200 (SignIn $updatedPhone $pw).Status
    Check 'Invalid phone' 400 (Api PUT "$prefix/phone" @{newPhoneNumber='123';currentPassword=$pw} $t).Status
    Check 'Completion with both contact methods' 100 (Api GET "$prefix/me" $null $t).Data.profileCompletion.percentage
    $next='Bb8!'+[guid]::NewGuid().ToString('N')
    Check 'Incorrect current password' 400 (Api PUT "$prefix/password" @{currentPassword=$next;newPassword=$next;confirmPassword=$next} $t).Status
    Check 'Weak new password' 400 (Api PUT "$prefix/password" @{currentPassword=$pw;newPassword='weakword';confirmPassword='weakword'} $t).Status
    Check 'Password change' 204 (Api PUT "$prefix/password" @{currentPassword=$pw;newPassword=$next;confirmPassword=$next} $t).Status
    Check 'Old password rejected' 401 (SignIn $changedEmail $pw).Status
    Check 'New password accepted' 200 (SignIn $changedEmail $next).Status
    $png=[Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aVh8AAAAASUVORK5CYII=')
    Check 'Upload PNG' 200 (Photo PUT $t $png 'image/png' 'pixel.png').Status ([bool](UserRow $a.Id).ProfileImageUrl)
    $r=Photo GET $t
    Check 'Retrieve exact private photo' 200 $r.Status ([Convert]::ToBase64String($r.Bytes) -eq [Convert]::ToBase64String($png) -and $r.Cache -eq 'no-store')
    Check 'Anonymous private photo' 401 (Photo GET '').Status
    Check 'Another user cannot read owner photo' 404 (Photo GET $b.Token).Status
    Check 'Invalid image type' 400 (Photo PUT $t ([byte[]](0,1,2)) 'text/plain' 'bad.txt').Status
    $large=[byte[]]::new(2097153);[Array]::Copy($png,$large,$png.Length)
    Check 'Image larger than 2 MiB' 400 (Photo PUT $t $large 'image/png' 'large.png').Status
    $riderPref=Read-RegistrationSql "SELECT PreferenceId FROM dbo.Preference WHERE PreferenceCode='RIDER_QUIET_RIDE'"
    if($riderPref){
        $riderSave=Api PUT "$prefix/rider/preferences" @{preferences=@(@{preferenceId=$riderPref.PreferenceId;booleanValue=$true})} $t
        $saved=Read-RegistrationSql 'SELECT BooleanValue FROM dbo.UserPreference WHERE UserId=@id AND PreferenceId=@pref' @{id=$a.Id;pref=$riderPref.PreferenceId}
        Check 'Rider preference value persists' 204 $riderSave.Status ($saved.BooleanValue -eq $true)
    }
    $driverPref=Read-RegistrationSql "SELECT TOP (1) PreferenceId FROM dbo.Preference WHERE PreferenceCode IN ('DRIVER_MUSIC_ALLOWED','DRIVER_PETS_ALLOWED')"
    if($driverPref){
        $driverSave=Api PUT "$prefix/driver/preferences" @{preferences=@(@{preferenceId=$driverPref.PreferenceId;booleanValue=$true})} $t
        $saved=Read-RegistrationSql 'SELECT BooleanValue FROM dbo.UserPreference WHERE UserId=@id AND PreferenceId=@pref' @{id=$a.Id;pref=$driverPref.PreferenceId}
        Check 'Driver preference value persists' 204 $driverSave.Status ($saved.BooleanValue -eq $true)
    }else{Skip 'Driver preference value persistence' 'BLOCKED' 'Approved reference seed has no driver preference definitions.'}
    foreach($mode in 'rider','driver'){
        $path="$prefix/$mode/preferences"
        Check "$mode preference retrieval" 200 (Api GET $path $null $t).Status
        Check "$mode invalid preference identifier" 400 (Api PUT $path @{preferences=@(@{preferenceId=-1;booleanValue=$true})} $t).Status
        Check "$mode preference empty save" 204 (Api PUT $path @{preferences=@()} $t).Status
        Check "$mode activity" 200 (Api GET "$prefix/$mode/activity" $null $t).Status
    }
}
function TestContacts {
    $a=Fixture
    $b=Fixture
    $t=$a.Token
    $path="$prefix/emergency-contacts"
    $initial=@(ContactRows $a.Id)[0].ContactId
    Check 'Retrieve sole active contact' 200 (Api GET $path $null $t).Status (@(ContactRows $a.Id).Count -eq 1)
    Check 'Reject deleting mandatory contact' 409 (Api DELETE "$path/$initial" $null $t).Status (@(ContactRows $a.Id)[0].IsActive)
    $added=Api POST $path (ContactBody 'Second' '03000000002') $t
    $second=$added.Data.contactId
    Check 'Add contact' 201 $added.Status ((ContactRows $a.Id | Where-Object ContactId -eq $second).ContactName -eq 'Second')
    Check 'Duplicate contact' 409 (Api POST $path (ContactBody 'Dup' '+92 300-0000002') $t).Status (@(ContactRows $a.Id).Count -eq 2)
    Check 'Edit contact' 204 (Api PUT "$path/$second" (ContactBody 'Updated' '03000000003') $t).Status ((ContactRows $a.Id | Where-Object ContactId -eq $second).PhoneNumber -eq '+923000000003')
    Check 'Set primary' 204 (Api PATCH "$path/$second/primary" $null $t).Status ((ContactRows $a.Id | Where-Object IsPrimary).ContactId -eq $second)
    Check 'Cross-user delete' 404 (Api DELETE "$path/$second" $null $b.Token).Status ((ContactRows $a.Id | Where-Object ContactId -eq $second).IsActive)
    Check 'Cross-user primary update' 404 (Api PATCH "$path/$second/primary" $null $b.Token).Status
    Check 'Delete primary and reassign' 204 (Api DELETE "$path/$second" $null $t).Status ((ContactRows $a.Id | Where-Object IsPrimary).ContactId -eq $initial -and !(ContactRows $a.Id | Where-Object ContactId -eq $second).IsActive)
    Check 'Blank contact phone' 400 (Api POST $path (ContactBody 'Blank' '') $t).Status
    Check 'Nonblank malformed contact phone' 400 (Api POST $path (ContactBody 'Malformed' 'not-a-phone') $t).Status
    $null=Api POST $path (ContactBody 'Third' '03000000004') $t
    $dual=foreach($i in 10..17){
        @{Path=$path;Method='POST';Token=$t;Body=(ContactBody "Race $i" "030000000$i"|ConvertTo-Json -Compress)}
    }
    $statuses=(BatchHttp $dual | Sort-Object) -join ','
    $active=@(ContactRows $a.Id | Where-Object IsActive)
    Check 'Concurrent additions competing for final slot' '201,409,409,409,409,409,409,409' $statuses ($active.Count -eq 3)
    Check 'Maximum three contacts' 409 (Api POST $path (ContactBody 'Too many' '03000000007') $t).Status (@(ContactRows $a.Id | Where-Object IsActive).Count -eq 3)
    $dual=foreach($c in $active[1..2]) { @{Path="$path/$($c.ContactId)/primary";Method='PATCH';Token=$t;Body=$null} }
    $statuses=(BatchHttp $dual | Sort-Object) -join ','
    Check 'Concurrent primary updates' '204,204' $statuses (@(ContactRows $a.Id | Where-Object IsPrimary).Count -eq 1)
}
function TestModes {
    $a=Fixture
    $t=$a.Token
    $before=Get-RegistrationCounts
    Check 'Rider resources from same account' 200 (Api GET '/api/rider/trip-plans' $null $t).Status
    Check 'Driver read resource from same account' 200 (Api GET '/api/driver/rides' $null $t).Status
    Check 'Anonymous driver operation' 401 (Api GET '/api/driver/rides').Status
    $me=Api GET '/api/auth/me' $null $t
    Check 'Same identity with both resources' 200 $me.Status ($me.Data.userId -eq [string]$a.Id -and (Get-RegistrationCounts).Users -eq $before.Users)
    $ride=@{
        vehicleId=1;origin='Synthetic pickup';destination='Synthetic destination'
        pickup=@{latitude=33.5973;longitude=73.0551}
        dropOff=@{latitude=33.6087;longitude=73.0699}
        departureTime=[DateTimeOffset]::UtcNow.AddHours(2).ToString('o')
        selectedRouteCoordinates=@(@(73.0551,33.5973),@(73.0699,33.6087))
        availableSeats=1
    }
    Check 'Unverified driver publish rejected' 403 (Api POST '/api/driver/rides' $ride $t).Status ((Read-RegistrationSql 'SELECT COUNT(*) AS Total FROM dbo.RideShare WHERE DriverUserId=@id' @{id=$a.Id}).Total -eq 0)
    Check 'Anonymous publish rejected' 401 (Api POST '/api/driver/rides' $ride).Status
    # Sirf isi run ke synthetic user aur vehicle ko eligibility fixture banana.
    $fixture=Read-RegistrationSql @'
IF DB_NAME() <> N'fyp_Humrah_Test' OR ORIGINAL_LOGIN() <> N'humrah_test_user'
   OR ISNULL(HAS_DBACCESS(N'fyp_Humrah'),0) <> 0
    THROW 50000, 'Invalid test fixture target.', 1;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
UPDATE dbo.[User] SET CurrentMode='Driver', DriverVerified=1
WHERE UserId=@id AND NormalizedEmail=@email AND DriverVerified=0 AND CurrentMode IS NULL;
IF @@ROWCOUNT <> 1 THROW 50000, 'Synthetic account fixture not found.', 1;
INSERT dbo.Vehicle(UserId, Make, Model, RegistrationNumber, PassengerCapacity, IsVerified)
VALUES (@id, 'Synthetic', 'Test', @registration, 3, 1);
COMMIT TRANSACTION;
SELECT 1 AS Ready;
'@ @{id=$a.Id;email=$a.Body.emailAddress.ToUpperInvariant();registration=('QA'+[guid]::NewGuid().ToString('N').Substring(0,20))}
    $profile=Api GET "$prefix/me" $null $t
    Check 'Verified driver with verified vehicle is eligible' 200 $profile.Status ($fixture.Ready -eq 1 -and $profile.Data.driverEligibility.canPublishRide -and (UserRow $a.Id).DriverVerified)
    Check 'Verified driver can read driver resources' 200 (Api GET '/api/driver/rides' $null $t).Status ((UserRow $a.Id).CurrentMode -eq 'Driver')
    Check 'Verified driver retains rider access and same identity' 200 (Api GET '/api/rider/trip-plans' $null $t).Status ($profile.Data.userId -eq $a.Id -and (Get-RegistrationCounts).Users -eq $before.Users)
    Skip 'Persistent mode switching' 'BLOCKED' 'No dedicated mode-switch endpoint or CurrentMode writer found.'
    Skip 'Active-ride mode switching restriction' 'BLOCKED' 'No server-side switching workflow to exercise.'
    Skip 'Verified-driver mode switching' 'BLOCKED' 'Dedicated mode-switch endpoint absent.'
}
Assert-RegistrationIsolation
if (!$Only) {$Only=@('Login','JWT','Profile','Contacts','Modes')}
try{
    foreach($feature in $Only){
        try { & "Test$feature" }
        catch { Skip 'Feature execution' 'ERROR' ($_.Exception.GetType().Name + ' at script line ' + $_.InvocationInfo.ScriptLineNumber) }
    }
} finally {
    $file=Join-Path $root ('tests/Reports/Batch01-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff')+'.csv')
    $rows | Export-Csv -LiteralPath $file -NoTypeInformation
    $rows | Format-Table Feature,Case,Status,Expected,Actual,Database -AutoSize
    $script:Client.Dispose()
}
if($rows.Status -contains 'FAIL' -or $rows.Status -contains 'ERROR'){exit 1}

