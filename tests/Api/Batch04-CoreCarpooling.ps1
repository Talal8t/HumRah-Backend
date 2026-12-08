param([switch]$IsolationVerified)
$ErrorActionPreference='Stop'
if(!$IsolationVerified -or (git -C "$PSScriptRoot/../.." branch --show-current) -ne 'main'){throw 'Verified Testing on main required.'}
. "$PSScriptRoot/Common.ps1"
. "$PSScriptRoot/Registration.Db.ps1"
. "$PSScriptRoot/Registration.Cases.ps1"
Assert-RegistrationIsolation
$file=Join-Path $PSScriptRoot ('../Reports/Batch04-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')+'.csv')
function Check($Case,$Expected,$Actual,[bool]$Assert=$true){
    # Har HTTP aur SQL assertion foran save karo.
    [pscustomobject]@{Scenario=$Case;Status=$(if("$Expected" -eq "$Actual" -and $Assert){'PASS'}else{'FAIL'});Expected=$Expected;Actual=$Actual;Assertion=$Assert} | Export-Csv $file -Append -NoTypeInformation
}
function Api($M,$P,$B=$null,$T=''){Invoke-TestApi -Method $M -Path $P -Body $B -Token $T}
$a=(Test-SignupAttempt (New-RegistrationBody) 200).Reply.Data
$b=(Test-SignupAttempt (New-RegistrationBody) 200).Reply.Data
$t=$a.accessToken
if(!$t -or !$b.accessToken){throw 'Synthetic fixture signup failed.'}
$q=Api GET '/api/locations/search?query=%27%20OR%201%3D1%20--' $null $t
$plain=Api GET '/api/locations/search?query=OR%201%201' $null $t
Check 'Location literal tokenizer' '200,200' "$($q.Status),$($plain.Status)" ((($q.Data|ForEach-Object id|Sort-Object)-join ',') -eq (($plain.Data|ForEach-Object id|Sort-Object)-join ','))
$defs=@(Read-RegistrationSql 'SELECT PreferenceId,PreferenceCode FROM dbo.Preference')
$quiet=($defs|Where-Object PreferenceCode -eq 'RIDER_QUIET_RIDE').PreferenceId
$num=($defs|Where-Object PreferenceCode -eq 'RIDER_MAX_LUGGAGE').PreferenceId
$smoke=($defs|Where-Object PreferenceCode -eq 'JOURNEY_SMOKING_ALLOWED').PreferenceId
function Pref($flag,$n){@{preferences=@(@{preferenceId=$quiet;booleanValue=$flag},@{preferenceId=$num;numberValue=$n})}}
$pref='/api/profile/rider/preferences'
Check 'Preference setup' 204 (Api PUT $pref (Pref $true 0) $t).Status
$messages=@()
try{
    foreach($payload in @((Pref $false 2),(Pref $true 3))){
        $m=[Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::Put,"$script:TestBaseUrl$pref")
        $messages+=$m
        $m.Headers.Authorization=[Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$t)
        $m.Content=[Net.Http.StringContent]::new(($payload|ConvertTo-Json -Depth 10),[Text.Encoding]::UTF8,'application/json')
    }
    $tasks=foreach($m in $messages){$script:Client.SendAsync($m)}
    $codes=foreach($task in $tasks){$r=$task.GetAwaiter().GetResult();try{[int]$r.StatusCode}finally{$r.Dispose()}}
    $p=@(Read-RegistrationSql 'SELECT PreferenceId,BooleanValue,NumberValue FROM dbo.UserPreference WHERE UserId=@id' @{id=$a.userId})
    $v=($p|Where-Object PreferenceId -eq $quiet).BooleanValue
    $n=($p|Where-Object PreferenceId -eq $num).NumberValue
    Check 'Parallel preference SQL consistency' '204,204' ($codes -join ',') ($p.Count -eq 2 -and (($v -and $n -eq 3) -or (!$v -and $n -eq 2)))
}finally{foreach($m in $messages){$m.Dispose()}}
Check 'Clear preferences' 204 (Api PUT $pref @{preferences=@()} $t).Status ((Read-RegistrationSql 'SELECT COUNT(*) N FROM dbo.UserPreference WHERE UserId=@id' @{id=$a.userId}).N -eq 0)
$pick=@{latitude=33.5973;longitude=73.0551};$drop=@{latitude=33.7;longitude=73.05}
$r=Api POST '/api/routing/routes' @{pickup=$pick;destination=$drop} $t
Check 'Local OSRM route' 200 $r.Status (@($r.Data.routes)[0].distanceMeters -gt 0)
$start=[DateTimeOffset]::UtcNow.AddHours(2)
$ride=@{vehicleId=1;origin='Synthetic pickup';destination='Synthetic destination';pickup=$pick;dropOff=$drop;departureTime=$start.ToString('o');selectedRouteCoordinates=@(@(73.0551,33.5973),@(73.05,33.7));availableSeats=1}
Check 'Anonymous publish' 401 (Api POST '/api/driver/rides' $ride).Status
Check 'Unverified publish' 403 (Api POST '/api/driver/rides' $ride $t).Status ((Read-RegistrationSql 'SELECT COUNT(*) N FROM dbo.RideShare WHERE DriverUserId=@id' @{id=$a.userId}).N -eq 0)
$path='/api/rider/trip-plans'
$plan=@{origin='Synthetic pickup';destination='Synthetic destination';pickup=$pick;dropOff=$drop;tripMode='Scheduled';departureWindowStart=$start.ToString('o');departureWindowEnd=$start.AddMinutes(30).ToString('o');requiredSeats=2;luggageBags=1;preferences=@(@{preferenceId=$smoke;booleanValue=$false;allowCompromise=$false})}
Check 'Anonymous plan' 401 (Api POST $path $plan).Status
foreach($case in @(@{K='requiredSeats';V=0},@{K='luggageBags';V=-1},@{K='origin';V=''},@{K='dropOff';V=$pick},@{K='departureWindowEnd';V=$start.AddMinutes(-1).ToString('o')})){
    $bad=$plan.Clone();$bad[$case.K]=$case.V
    Check "Invalid $($case.K)" 400 (Api POST $path $bad $t).Status
}
$r=Api POST $path $plan $t
$id=$r.Data.tripPlanId
Check 'Create scheduled plan' 201 $r.Status ([bool]$id)
if($id){
    $row=Read-RegistrationSql 'SELECT RequiredSeats,LuggageBags FROM dbo.RiderTripPlan WHERE TripPlanId=@id AND UserId=@u' @{id=$id;u=$a.userId}
    Check 'Scheduled plan SQL' '2,1' "$($row.RequiredSeats),$($row.LuggageBags)"
    Check 'Read own plan' 200 (Api GET "$path/$id" $null $t).Status
    Check 'Read foreign plan' 404 (Api GET "$path/$id" $null $b.accessToken).Status
    Check 'Foreign persisted plan editing is disabled' 403 (Api PUT "$path/$id" $plan $b.accessToken).Status
    $plan.luggageBags=2
    # Persisted plan edit nahi hona chahiye; pehli luggage value barqarar rahe.
    Check 'Own persisted plan editing is disabled' 403 (Api PUT "$path/$id" $plan $t).Status ((Read-RegistrationSql 'SELECT LuggageBags FROM dbo.RiderTripPlan WHERE TripPlanId=@id' @{id=$id}).LuggageBags -eq 1)
    Check 'Foreign matching access' 404 (Api GET "/api/matching/rider/$id/rides" $null $b.accessToken).Status
    $matches=Api GET "/api/matching/rider/$id/rides" $null $t
    $available=Read-RegistrationSql "SELECT COUNT(*) AS N FROM dbo.RideShare WHERE RideStatus='Published'"
    Check 'Owner matching returns an empty list when no rides are published' '200,0' "$($matches.Status),$(@($matches.Data.matches|Where-Object {$null -ne $_}).Count)" ($available.N -eq 0)
    Check 'Driver matching missing ride' 404 (Api GET '/api/matching/driver/2147483647/riders' $null $t).Status
    Check 'Cancel foreign plan' 404 (Api PATCH "$path/$id/cancel" $null $b.accessToken).Status
    Check 'Cancel own plan' 200 (Api PATCH "$path/$id/cancel" $null $t).Status ((Read-RegistrationSql 'SELECT PlanStatus FROM dbo.RiderTripPlan WHERE TripPlanId=@id' @{id=$id}).PlanStatus -eq 'Cancelled')
}
$plan.tripMode='Instant';$plan.Remove('departureWindowStart');$plan.Remove('departureWindowEnd')
$r=Api POST $path $plan $t
Check 'Create instant plan' 201 $r.Status ([bool]$r.Data.tripPlanId)
Check 'Anonymous acceptance' 401 (Api POST '/api/bookings/requests/2147483647/accept' @{}).Status
Check 'Booking list' 200 (Api GET '/api/bookings' $null $t).Status
Check 'Missing booking' 404 (Api GET '/api/bookings/2147483647' $null $t).Status
Check 'Anonymous request list' 401 (Api GET '/api/ride-requests').Status
Check 'Missing request' 404 (Api GET '/api/ride-requests/2147483647' $null $t).Status
$results=Import-Csv $file
$results|Group-Object Status|Select-Object Name,Count
$script:Client.Dispose()
if($results.Status -contains 'FAIL'){exit 1}
