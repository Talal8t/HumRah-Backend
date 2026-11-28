function New-RegistrationBody {
    $password = 'Aa9!' + [Guid]::NewGuid().ToString('N')
    @{
        emailAddress = ([Guid]::NewGuid().ToString('N') + '@example.test')
        phoneNumber = $null
        password = $password
        confirmPassword = $password
        fullName = 'Synthetic Signup'
        gender = 'Male'
        emergencyContacts = @(@{contactName='Synthetic Contact';phoneNumber='03000000000';relationship='Sibling'})
    }
}
function New-RegistrationPhone {
    '0300' + ([Security.Cryptography.RandomNumberGenerator]::GetInt32(10000000)).ToString('D7')
}
function Set-RegistrationPassword($Body, $Value) {
    $Body.password = $Value
    $Body.confirmPassword = $Value
}
function Test-SignupAttempt($Body, [int]$Expected, [switch]$Raw, [switch]$Quiet) {
    # Arrange: request se pehle user aur linked contacts ka snapshot.
    $before = Get-RegistrationCounts
    $targetBefore = if (!$Raw) { @(Find-RegistrationUser $Body) }
    # Act: HTTP response aur database dono ko alag verify karna.
    $reply = if ($Raw) { (Invoke-RegistrationRaw @($Body))[0] } else {
        Invoke-TestApi -Method POST -Path '/api/auth/signup' -Body $Body
    }
    $after = Get-RegistrationCounts
    $target = if (!$Raw) { @(Find-RegistrationUser $Body) }
    $dbOk = $false
    if ($Expected -eq 200) {
        $user = @($target | Where-Object { $reply.Status -eq 200 -and $reply.Data -and $_.UserId -eq $reply.Data.PSObject.Properties['userId'].Value })
        if (@($target).Count -eq 1 -and $user.Count -eq 1) {
            $u = $user[0]
            $contacts = @(Get-RegistrationContacts $u.UserId)
            $dbOk = $after.Users -eq ($before.Users + 1) -and
                $after.Contacts -eq ($before.Contacts + $Body.emergencyContacts.Count) -and
                $contacts.Count -eq $Body.emergencyContacts.Count -and
                $u.FullName -ceq $Body.fullName.Trim() -and $u.Gender -ceq $Body.gender.Trim() -and
                $u.Email -ceq $(if ($Body.emailAddress) { $Body.emailAddress.Trim() }) -and
                $u.NormalizedEmail -ceq $(if ($Body.emailAddress) { $Body.emailAddress.Trim().ToUpperInvariant() }) -and
                $u.PhoneNumber -ceq $(if ($Body.phoneNumber) { '+92' + (($Body.phoneNumber -replace '[ -]', '') -replace '^(\+92|0)', '') }) -and
                $u.EmailConfirmed -eq [bool]$Body.emailAddress -and $u.PhoneNumberConfirmed -eq [bool]$Body.phoneNumber -and
                !$u.DriverVerified -and $null -eq $u.CurrentMode -and $u.UserName -match '^humrah_[0-9a-f]{32}$'
            for ($i=0; $dbOk -and $i -lt $contacts.Count; $i++) {
                $c=$contacts[$i]; $expectedContact=$Body.emergencyContacts[$i]
                $dbOk = $c.IsPrimary -eq ($i -eq 0) -and $c.IsActive -and
                    $c.ContactName -ceq $expectedContact.contactName.Trim() -and
                    $c.PhoneNumber -ceq ('+92' + (($expectedContact.phoneNumber -replace '[ -]', '') -replace '^(\+92|0)', '')) -and
                    $c.Relationship -ceq $expectedContact.relationship.Trim()
            }
        }
        $dbOk = $dbOk -and $reply.Status -eq 200 -and $reply.Data -and $reply.Data.accessToken -and $reply.Data.tokenType -eq 'Bearer'
    } else {
        $dbOk = $before.Users -eq $after.Users -and $before.Contacts -eq $after.Contacts
        if (!$Raw) {
            $dbOk = $dbOk -and (ConvertTo-Json -InputObject @($targetBefore) -Compress) -ceq (ConvertTo-Json -InputObject @($target) -Compress)
        }
    }
    [pscustomobject]@{ OK=($reply.Status -eq $Expected -and [bool]$dbOk); Expected=$Expected; Actual="$($reply.Status) (DB=$([bool]$dbOk))"; Reply=$reply }
}
function Invoke-RegistrationRaw($Bodies) {
    $null = Assert-TestListener
    if (-not ('HumRahRegistrationDispatch' -as [type])) {
        Add-Type -ReferencedAssemblies ([Net.Http.HttpClient].Assembly.Location) -TypeDefinition @'
using System.Net.Http;
using System.Threading.Tasks;
public static class HumRahRegistrationDispatch
{
    public static Task<HttpResponseMessage>[] Start(HttpClient client, HttpRequestMessage[] messages)
    {
        // Barrier: sab requests ready hon, phir aik saath dispatch karo.
        var start = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var tasks = new Task<HttpResponseMessage>[messages.Length];
        for (int i = 0; i < messages.Length; i++)
            tasks[i] = Send(client, messages[i], start.Task);
        start.SetResult(true);
        return tasks;
    }
    private static async Task<HttpResponseMessage> Send(HttpClient client, HttpRequestMessage request, Task start)
    {
        await start.ConfigureAwait(false);
        return await client.SendAsync(request).ConfigureAwait(false);
    }
}
'@
    }
    $requests = @()
    try {
        # Har request ka apna message; responses ka intezar batch dispatch ke baad.
        foreach ($body in $Bodies) {
            $request = [Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::Post, "$script:TestBaseUrl/api/auth/signup")
            $requests += $request
            if ($null -ne $body) { $request.Content = [Net.Http.StringContent]::new($body,[Text.Encoding]::UTF8,'application/json') }
        }
        $tasks = [HumRahRegistrationDispatch]::Start($script:Client, [Net.Http.HttpRequestMessage[]]$requests)
        foreach ($task in $tasks) {
            $reply = $task.GetAwaiter().GetResult()
            try {
                $data = $null
                try { $data = $reply.Content.ReadAsStringAsync().GetAwaiter().GetResult() | ConvertFrom-Json } catch {}
                [pscustomobject]@{ Status=[int]$reply.StatusCode; Data=$data }
            } finally { $reply.Dispose() }
        }
    } finally { foreach ($request in $requests) { $request.Dispose() } }
}
function New-RegistrationOutcome([bool]$Passed, [string]$Expected, [string]$Actual) {
    # Assert: expected aur actual ko compare karna, sirf safe values record karna.
    [pscustomobject]@{Status=$(if ($Passed) {'PASS'} else {'FAIL'});Expected=$Expected;Actual=$Actual}
}
function Invoke-RegistrationCase($Id) {
    $b=New-RegistrationBody
    $runs=@()
    switch ($Id) {
        R01 { $runs += Test-SignupAttempt $b 200 }
        R02 { $b.emailAddress=$null; $b.phoneNumber=New-RegistrationPhone; $runs+=Test-SignupAttempt $b 200 }
        R03 { $b.phoneNumber=New-RegistrationPhone; $runs+=Test-SignupAttempt $b 200 }
        R04 { $b.emailAddress=$null; $runs+=Test-SignupAttempt $b 400 }
        R05 { $b.emailAddress='bad.example.test'; $runs+=Test-SignupAttempt $b 400 }
        R06 { $b.phoneNumber='123'; $runs+=Test-SignupAttempt $b 400 }
        R07 { $b.fullName=' '; $runs+=Test-SignupAttempt $b 400 }
        { $_ -in 'R08','R20' } { return [pscustomobject]@{Status='N/A';Expected='Server-generated username';Actual='No username request field'} }
        R09 { Set-RegistrationPassword $b 'Aa1!xyz'; $runs+=Test-SignupAttempt $b 400 }
        R10 { $b.Remove('password'); $runs+=Test-SignupAttempt $b 400 }
        R11 {
            foreach($pw in 'NoDigits!','lowercase1!','UPPERCASE1!','NoSymbol123') {
                $f=New-RegistrationBody; Set-RegistrationPassword $f $pw; $runs+=Test-SignupAttempt $f 400
            }
        }
        R12 {
            Set-RegistrationPassword $b 'Aa1!xyzz'; $runs+=Test-SignupAttempt $b 200
            $f=New-RegistrationBody; Set-RegistrationPassword $f 'Aa1!xyz'; $runs+=Test-SignupAttempt $f 400
        }
        R13 {
            foreach($n in 0,1) {
                $status=if ($n) {400} else {200}
                foreach ($field in 'fullName','gender','emailAddress','contactName','phoneNumber','relationship') {
                    $f=New-RegistrationBody
                    switch ($field) {
                        fullName {$f.fullName='n'*(100+$n)}
                        gender {$f.gender='g'*(20+$n)}
                        emailAddress {
                            $prefix=[Guid]::NewGuid().ToString('N')
                            $f.emailAddress=$prefix+('a'*31)+'@'+('b'*63)+'.'+('c'*63)+'.'+('d'*(59+$n))+'.test'
                        }
                        contactName {$f.emergencyContacts[0].contactName='n'*(100+$n)}
                        phoneNumber {$f.emergencyContacts[0].phoneNumber='03000000000'+(' '*(19+$n))}
                        relationship {$f.emergencyContacts[0].relationship='r'*(50+$n)}
                    }
                    $runs+=Test-SignupAttempt $f $status
                }
            }
        }
        R14 { $b.emergencyContacts=@(); $runs+=Test-SignupAttempt $b 400 }
        R15 { foreach($field in 'contactName','phoneNumber','relationship') { $f=New-RegistrationBody; $f.emergencyContacts[0][$field]=' '; $runs+=Test-SignupAttempt $f 400 } }
        R16 {
            $b.emergencyContacts[0].isPrimary=$true
            $b.emergencyContacts+=@{contactName='Other Contact';phoneNumber='03000000001';relationship='Sibling';isPrimary=$true}
            $runs+=Test-SignupAttempt $b 200
        }
        { $_ -in 'R17','R18','R19' } {
            if ($Id -eq 'R19') { $b.phoneNumber=New-RegistrationPhone }
            $runs+=Test-SignupAttempt $b 200
            if ($runs[0].OK) {
                $f=New-RegistrationBody
                if ($Id -eq 'R19') { $f.phoneNumber='+92 '+$b.phoneNumber.Substring(1) }
                elseif ($Id -eq 'R18') { $f.emailAddress=$b.emailAddress.ToUpperInvariant() }
                else { $f.emailAddress=$b.emailAddress }
                $runs+=Test-SignupAttempt $f 409
            }
        }
        R21 {
            $r=Test-SignupAttempt $b 200
            if (!$r.OK) { return New-RegistrationOutcome $false '200 + hash verified' $r.Actual }
            $env:HUMRAH_REGISTRATION_HASH_USER_ID=[string]$r.Reply.Data.userId
            $env:HUMRAH_REGISTRATION_HASH_PASSWORD=$b.password
            try {
                $null = & dotnet test "$root/tests/HumRah.Tests/HumRah.Tests.csproj" --no-build --no-restore --filter 'FullyQualifiedName~SignupPasswordHashTests' 2>&1
                return New-RegistrationOutcome ($LASTEXITCODE -eq 0) '200 + Identity hash verification' "$($r.Actual); targeted xUnit exit $LASTEXITCODE"
            } finally { Remove-Item Env:HUMRAH_REGISTRATION_HASH_USER_ID,Env:HUMRAH_REGISTRATION_HASH_PASSWORD }
        }
        R22 {
            $r=Test-SignupAttempt $b 200
            if (!$r.OK) { return New-RegistrationOutcome $false '200 signup then 200 same user' $r.Actual }
            $me=Invoke-TestApi -Method GET -Path '/api/auth/me' -Token $r.Reply.Data.accessToken
            $same=$me.Status -eq 200 -and $me.Data.userId -eq [string]$r.Reply.Data.userId
            return New-RegistrationOutcome $same '200 signup then 200 same user' "$($r.Actual); /me=$($me.Status); same user=$same"
        }
        R23 {
            $b.userId=-42; $b.driverVerified=$true; $b.role='Admin'; $b.currentMode='Driver'; $b.userName='admin'
            $runs+=Test-SignupAttempt $b 200
        }
        R24 { $runs+=Test-SignupAttempt '{' 400 -Raw; $runs+=Test-SignupAttempt '' 400 -Raw }
        R25 {
            $f=New-RegistrationBody; $f.emailAddress=$b.emailAddress
            $f.emergencyContacts[0].contactName='Other contender'
            $before=Get-RegistrationCounts
            $replies=@(Invoke-RegistrationRaw @((ConvertTo-Json $b -Depth 10 -Compress),(ConvertTo-Json $f -Depth 10 -Compress)))
            $statuses=($replies | ForEach-Object Status | Sort-Object) -join ','
            $after=Get-RegistrationCounts
            $u=@(Find-RegistrationUser $b)
            $db=$false
            if ($u.Count -eq 1 -and $statuses -eq '200,409') {
                $index=if ($replies[0].Status -eq 200) {0} else {1}
                $winner=@($b,$f)[$index]
                $c=@(Get-RegistrationContacts $u[0].UserId)
                $db=$c.Count -eq 1 -and $c[0].ContactName -eq $winner.emergencyContacts[0].contactName -and
                    $c[0].IsPrimary -and $c[0].IsActive -and $u[0].UserId -eq $replies[$index].Data.userId -and
                    $after.Users -eq ($before.Users+1) -and $after.Contacts -eq ($before.Contacts+1)
            }
            return New-RegistrationOutcome ($db -and $statuses -eq '200,409') '200,409; one winner and its contacts' "$statuses (DB=$db)"
        }
        R26 {
            $before=Get-RegistrationCounts
            $null = & dotnet test "$root/tests/HumRah.Tests/HumRah.Tests.csproj" --no-build --no-restore --filter 'FullyQualifiedName~SignupRollbackTests' 2>&1
            $testExit=$LASTEXITCODE
            $after=Get-RegistrationCounts
            $unchanged=$after.Users -eq $before.Users -and $after.Contacts -eq $before.Contacts
            return New-RegistrationOutcome ($testExit -eq 0 -and $unchanged) 'Inserted user rolled back on contact save fault' "Targeted xUnit exit $testExit; unchanged DB=$unchanged"
        }
        R27 {
            $runs+=Test-SignupAttempt $b 200
            $runs+=Test-SignupAttempt (New-RegistrationBody) 200
            if ($runs[0].OK -and $runs[1].OK -and $runs[0].Reply.Data.userId -eq $runs[1].Reply.Data.userId) {
                return New-RegistrationOutcome $false 'Two distinct accounts' 'Same account returned'
            }
        }
        R28 {
            $r=Test-SignupAttempt $b 200
            if (!$r.OK) { return New-RegistrationOutcome $false '200 and public fields only' $r.Actual }
            $public=(@($r.Reply.Data.PSObject.Properties.Name | Sort-Object) -join ',') -ceq 'accessToken,message,tokenType,userId'
            $scalar=@($r.Reply.Data.PSObject.Properties | Where-Object { $_.Value -isnot [string] -and $_.Value -isnot [ValueType] }).Count -eq 0
            return New-RegistrationOutcome ($public -and $scalar) '200 and public scalar fields only' "$($r.Actual); public scalar fields=$($public -and $scalar)"
        }
    }
    return New-RegistrationOutcome (@($runs | Where-Object { !$_.OK }).Count -eq 0) ($runs.Expected -join ',') ($runs.Actual -join '; ')
}
function Get-RegistrationCases($RunId) {
    foreach ($number in 1..28) {
        $id = 'R{0:D2}' -f $number
        [pscustomobject]@{Id=$id; Execute={ param($caseId) Invoke-RegistrationCase $caseId }}
    }
}

