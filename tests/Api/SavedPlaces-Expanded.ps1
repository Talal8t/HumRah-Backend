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
$out=Join-Path $PSScriptRoot ('../Reports/SavedPlaces-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')+'.csv')
function Check($Name,$Expected,$Actual,[bool]$Proof=$true){
[pscustomobject]@{Scenario=$Name;Expected=$Expected;Actual=$Actual;Status=$(if("$Expected" -eq "$Actual" -and $Proof){'PASS'}else{'FAIL'});SQL=$Proof}|Export-Csv $out -Append -NoTypeInformation
}
function Api($M,$P,$B=$null,$T=''){Invoke-TestApi -Method $M -Path $P -Body $B -Token $T}
$a=(Test-SignupAttempt (New-RegistrationBody) 200).Reply.Data
$b=(Test-SignupAttempt (New-RegistrationBody) 200).Reply.Data
if(!$a.accessToken -or !$b.accessToken){throw 'Signup fixture failed'}
$t=$a.accessToken
foreach($kind in 'saved-locations','saved-routes'){
$path="/api/profile/$kind"
$isRoute=$kind -eq 'saved-routes'
$table=if($isRoute){'SavedRoute'}else{'SavedLocation'}
$key=$table+'Id'
$body=if($isRoute){@{routeName='Synthetic';origin='Origin';destination='Destination';originLatitude=33.6;originLongitude=73.05;destinationLatitude=33.7;destinationLongitude=73.1;stopovers=@()}}else{@{label='Synthetic';address='Address';latitude=33.6;longitude=73.05}}
Check "$kind anonymous" 401 (Api GET $path).Status
foreach($mode in 'Rider','Driver'){
Check "$kind select $mode" 204 (Api PUT '/api/profile/mode' @{mode=$mode} $t).Status
Check "$kind list in $mode" 200 (Api GET $path $null $t).Status
}
$field=if($isRoute){'originLatitude'}else{'latitude'}
$bad=$body.Clone();$bad.Remove($field)
Check "$kind missing coordinate" 400 (Api POST $path $bad $t).Status
$bad=$body.Clone();$bad[$field]=91
Check "$kind invalid coordinate" 400 (Api POST $path $bad $t).Status
$field=if($isRoute){'routeName'}else{'label'}
foreach($value in ' ',('x'*101)){
$bad=$body.Clone();$bad[$field]=$value
Check "$kind invalid label" 400 (Api POST $path $bad $t).Status
}
if($isRoute){
$bad=$body.Clone();$bad.stopovers=@{bad=1}
Check 'Malformed stopovers' 400 (Api POST $path $bad $t).Status
$bad=$body.Clone();$bad.stopovers=@(1..6|ForEach-Object {@{locationName="Stop $_";latitude=33.6;longitude=73.05}})
Check 'Six stopovers' 400 (Api POST $path $bad $t).Status
}
$first=Api POST $path $body $t
$id=$first.Data.$key
Check "$kind create" 201 $first.Status ([bool]$id)
if(!$id){throw 'Saved fixture failed'}
Check "$kind own retrieve" 200 (Api GET "$path/$id" $null $t).Status
foreach($method in 'GET','PUT','DELETE'){
Check "$kind foreign $method" 404 (Api $method "$path/$id" $(if($method -eq 'PUT'){$body}else{$null}) $b.accessToken).Status
}
if($isRoute){
foreach($n in 1,5){
$body.stopovers=@(1..$n|ForEach-Object {@{locationName="Stop $_";latitude=33.6;longitude=73.05}})
$r=Api PUT "$path/$id" $body $t
Check "Route $n stop order" 200 $r.Status (($r.Data.stopovers.locationName -join ',') -eq (($body.stopovers.locationName)-join ','))
}
}
$messages=1..2|ForEach-Object {@{Method='POST';Path=$path;Token=$t;Body=($body|ConvertTo-Json -Depth 10 -Compress)}}
$statuses=(BatchHttp $messages|Sort-Object)-join ','
$count=Read-RegistrationSql "SELECT COUNT(*) AS N FROM dbo.$table WHERE UserId=@u" @{u=$a.userId}
Check "$kind final-slot concurrency" '201,409' $statuses ($count.N -eq 2)
Check "$kind limit rejection" 409 (Api POST $path $body $t).Status
Check "$kind delete" 204 (Api DELETE "$path/$id" $null $t).Status ((Read-RegistrationSql "SELECT COUNT(*) AS N FROM dbo.$table WHERE $key=@id" @{id=$id}).N -eq 0)
}
Check 'Authentication smoke' 200 (Api GET '/api/auth/me' $null $t).Status
Check 'Profile smoke' 200 (Api GET '/api/profile/me' $null $t).Status
$side=Read-RegistrationSql 'SELECT (SELECT COUNT(*) FROM dbo.RideShare WHERE DriverUserId=@u) AS Rides,(SELECT COUNT(*) FROM dbo.RideRequest WHERE RiderUserId=@u) AS Requests,(SELECT COUNT(*) FROM dbo.RideBooking WHERE RiderUserId=@u) AS Bookings' @{u=$a.userId}
Check 'Saved writes create no journey commitments' 0 ($side.Rides+$side.Requests+$side.Bookings)
$rows=Import-Csv $out;$rows|Group-Object Status|Select-Object Name,Count
$rows|Where-Object Status -eq 'FAIL'|Format-Table
$script:Client.Dispose()
if($rows.Status -contains 'FAIL'){exit 1}
