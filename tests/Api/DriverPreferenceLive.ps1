param([switch]$IsolationVerified)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/Common.ps1"
. "$PSScriptRoot/Registration.Db.ps1"
. "$PSScriptRoot/Registration.Cases.ps1"
if(!$IsolationVerified){throw 'Isolation required'};Assert-RegistrationIsolation
$tokens=$null;$errors=$null
$ast=[Management.Automation.Language.Parser]::ParseFile("$PSScriptRoot/Batch01-AccountManagement.ps1",[ref]$tokens,[ref]$errors)
$fn=$ast.Find({param($n)$n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq 'BatchHttp'},$false)
. ([scriptblock]::Create($fn.Extent.Text))
$out=Join-Path $PSScriptRoot ('../Reports/DriverPreferenceLive-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')+'.csv')
function Check($Name,$Expected,$Actual,$Proof=$true){[pscustomobject]@{Scenario=$Name;Expected=$Expected;Actual=$Actual;Status=$(if("$Expected" -eq "$Actual" -and $Proof){'PASS'}else{'FAIL'})}|Export-Csv $out -Append -NoTypeInformation}
function Api($M,$P,$B=$null,$T=''){Invoke-TestApi -Method $M -Path $P -Body $B -Token $T}
$b=New-RegistrationBody;$a=(Test-SignupAttempt $b 200).Reply.Data;$other=(Test-SignupAttempt (New-RegistrationBody) 200).Reply.Data;$t=$a.accessToken
if(!$t -or !$other.accessToken){throw 'Signup failed'}
$path='/api/profile/driver/preferences'
$get=Api GET $path $null $t
Check 'Driver catalog and unspecified defaults' 200 $get.Status (@($get.Data).Count -eq 2 -and @($get.Data|Where-Object {$null -ne $_.booleanValue}).Count -eq 0)
$music=(Read-RegistrationSql "SELECT PreferenceId FROM dbo.Preference WHERE PreferenceCode='DRIVER_MUSIC_ALLOWED'").PreferenceId
$pets=(Read-RegistrationSql "SELECT PreferenceId FROM dbo.Preference WHERE PreferenceCode='DRIVER_PETS_ALLOWED'").PreferenceId
foreach($id in $music,$pets){foreach($value in $true,$false){
$r=Api PUT $path @{preferences=@(@{preferenceId=$id;booleanValue=$value})} $t
$stored=Read-RegistrationSql 'SELECT BooleanValue FROM dbo.UserPreference WHERE UserId=@u AND PreferenceId=@p' @{u=$a.userId;p=$id}
Check "Boolean $id $value persisted" 204 $r.Status ($stored.BooleanValue -eq $value)
}}
$both=@{preferences=@(@{preferenceId=$music;booleanValue=$true},@{preferenceId=$pets;booleanValue=$false})}
Check 'Save both driver preferences' 204 (Api PUT $path $both $t).Status
$rider=(Read-RegistrationSql "SELECT PreferenceId FROM dbo.Preference WHERE PreferenceCode='RIDER_QUIET_RIDE'").PreferenceId
Check 'Save rider preference independently' 204 (Api PUT '/api/profile/rider/preferences' @{preferences=@(@{preferenceId=$rider;booleanValue=$true})} $t).Status
foreach($bad in @(@{preferences=@(@{preferenceId=-1;booleanValue=$true})},@{preferences=@(@{preferenceId=$music;numberValue=1})},@{preferences=@(@{preferenceId=$music})})){
Check 'Invalid ID/type/missing value' 400 (Api PUT $path $bad $t).Status
}
$second=@{preferences=@(@{preferenceId=$music;booleanValue=$false},@{preferenceId=$pets;booleanValue=$true})}
$jobs=foreach($body in $both,$second){@{Method='PUT';Path=$path;Token=$t;Body=($body|ConvertTo-Json -Depth 6 -Compress)}}
$codes=(BatchHttp $jobs|Sort-Object)-join ','
$stored=@(Read-RegistrationSql 'SELECT PreferenceId,BooleanValue FROM dbo.UserPreference WHERE UserId=@u AND PreferenceId IN(@a,@b)' @{u=$a.userId;a=$music;b=$pets})
$m=($stored|Where-Object PreferenceId -eq $music).BooleanValue;$p=($stored|Where-Object PreferenceId -eq $pets).BooleanValue
Check 'Concurrent replacement keeps coherent pair' '204,204' $codes ($stored.Count -eq 2 -and $m -ne $p)
Check 'Other account remains unspecified' 200 (Api GET $path $null $other.accessToken).Status ((Read-RegistrationSql 'SELECT COUNT(*) N FROM dbo.UserPreference WHERE UserId=@u' @{u=$other.userId}).N -eq 0)
$login=Api POST '/api/auth/login' @{identifier=$b.emailAddress;password=$b.password}
Check 'Fresh login retains selections' 200 (Api GET $path $null $login.Data.accessToken).Status ($login.Data.userId -eq $a.userId)
Check 'Clear driver selections retains rider preference' 204 (Api PUT $path @{preferences=@()} $t).Status ((Read-RegistrationSql 'SELECT COUNT(*) N FROM dbo.UserPreference WHERE UserId=@u' @{u=$a.userId}).N -eq 1)
Check 'Profile save creates no journey preferences' 0 (Read-RegistrationSql 'SELECT COUNT(*) N FROM dbo.JourneyPreference jp JOIN dbo.RideShare r ON r.RideShareId=jp.RideShareId WHERE r.DriverUserId=@u' @{u=$a.userId}).N
Import-Csv $out|Format-Table

