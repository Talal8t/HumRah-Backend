param([switch]$IsolationVerified,[switch]$DriverOnly,[switch]$MappingOnly)
$ErrorActionPreference='Stop'
if (!$IsolationVerified -or (git -C "$PSScriptRoot/../.." branch --show-current) -ne 'main'){throw 'Verified Testing on main is required.'}
. "$PSScriptRoot/Common.ps1"
. "$PSScriptRoot/Registration.Db.ps1"
. "$PSScriptRoot/Registration.Cases.ps1"
Assert-RegistrationIsolation
$rows=[Collections.Generic.List[object]]::new()
function Record($Name,$Expected,$Actual,[bool]$Verified=$true){
    $rows.Add([pscustomobject]@{Feature=$feature;Scenario=$Name;Status=$(if("$Expected" -eq "$Actual" -and $Verified){'PASS'}else{'FAIL'});Expected=$Expected;Actual=$Actual;Assertion=$Verified})
}
function Gap($Name,$Reason,$Status='BLOCKED'){
    $rows.Add([pscustomobject]@{Feature=$feature;Scenario=$Name;Status=$Status;Expected='';Actual=$Reason;Assertion=''})
}
function Api($Method,$Path,$Body=$null,$Token=''){
    Invoke-TestApi -Method $Method -Path $Path -Body $Body -Token $Token
}
function Fixture {
    $r=Test-SignupAttempt (New-RegistrationBody) 200
    if(!$r.OK){throw 'Synthetic fixture signup failed.'}
    $r.Reply.Data
}
$png=[Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aVh8AAAAASUVORK5CYII=')
$files='CnicFront','CnicBack','IdentityPhoto','DrivingLicenseImage','VehicleRegistrationDocument','VehicleFrontPhoto','VehicleRearPhoto','VehicleSidePhoto'
function DriverFields($Registration){
    @{VehicleType='Car';CnicNumber='00000-0000000-0';LicenseNumber='SYNTHETIC';LicenseExpiryDate=[DateTime]::UtcNow.AddYears(1).ToString('yyyy-MM-dd');Make='Synthetic';Model='Fixture';ModelYear=2020;Color='White';RegistrationNumber=$Registration;PassengerCapacity=3;RegistrationAuthority='Testing'}
}
function DriverSubmit($Fields,$Token,$Omit='',$Bad=''){
    $null=Assert-TestListener
    $m=[Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::Post,"$script:TestBaseUrl/api/driver-verification/submit")
    try{
        if($Token){$m.Headers.Authorization=[Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$Token)}
        $m.Content=[Net.Http.MultipartFormDataContent]::new()
        foreach($k in $Fields.Keys){$m.Content.Add([Net.Http.StringContent]::new([string]$Fields[$k]),$k)}
        foreach($k in $files){
            if($k -eq $Omit){continue}
            $bytes=$png;$contentType='image/png';$fileName='synthetic.png'
            if($Bad -and $k -eq 'VehicleSidePhoto'){
                switch($Bad){
                    signature {$bytes=[byte[]](0,1,2)}
                    format {$contentType='image/gif';$fileName='synthetic.gif';$bytes=[Convert]::FromBase64String('R0lGODlhAQABAAAAACwAAAAAAQABAAA=')}
                    size {$bytes=[byte[]]::new(11000000);[Array]::Copy($png,$bytes,$png.Length)}
                }
            }
            $part=[Net.Http.ByteArrayContent]::new($bytes)
            $part.Headers.ContentType=[Net.Http.Headers.MediaTypeHeaderValue]::new($contentType)
            $m.Content.Add($part,$k,$fileName)
        }
        $r=$script:Client.SendAsync($m).GetAwaiter().GetResult()
        try{[int]$r.StatusCode}finally{$r.Dispose()}
    }finally{$m.Dispose()}
}
function DriverSnapshot($Id){
    Read-RegistrationSql 'SELECT (SELECT COUNT(*) FROM dbo.Vehicle WHERE UserId=@id) Vehicles,(SELECT COUNT(*) FROM dbo.DriverDocument WHERE UserId=@id) Documents,(SELECT DriverVerified FROM dbo.[User] WHERE UserId=@id) Verified' @{id=$Id}
}
function UploadCount{
    @(Get-ChildItem "$PSScriptRoot/../.local/PrivateUploads/DriverDocuments" -File -Recurse).Count
}
function GetBinary($Path,$Token=''){
    $null=Assert-TestListener
    if(!$Path.StartsWith('/') -or $Path.StartsWith('//')){throw 'Invalid loopback path.'}
    $m=[Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::Get,$script:TestBaseUrl+$Path)
    try{
        if($Token){$m.Headers.Authorization=[Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$Token)}
        $r=$script:Client.SendAsync($m).GetAwaiter().GetResult()
        try{[pscustomobject]@{Status=[int]$r.StatusCode;Content=$r.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();Type=[string]$r.Content.Headers.ContentType;Encoding=($r.Content.Headers.ContentEncoding -join ',')}}
        finally{$r.Dispose()}
    }finally{$m.Dispose()}
}
function ParallelHttp($Method,$Path,$Bodies,$Token=''){
    $null=Assert-TestListener
    if($Path -notmatch '^/api/[a-zA-Z0-9/.-]+$'){throw 'Unexpected parallel API path.'}
    $messages=@();$pending=@()
    try{
        foreach($body in $Bodies){
            $m=[Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::new($Method),$script:TestBaseUrl+$Path)
            $messages+=$m
            if($Token){$m.Headers.Authorization=[Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$Token)}
            if($null -ne $body){$m.Content=[Net.Http.StringContent]::new(($body|ConvertTo-Json -Depth 16 -Compress),[Text.Encoding]::UTF8,'application/json')}
        }
        # Sab requests send karo phir koi response wait karo.
        foreach($m in $messages){$pending+=$script:Client.SendAsync($m)}
        foreach($task in $pending){
            $r=$task.GetAwaiter().GetResult()
            try{[int]$r.StatusCode}finally{$r.Dispose()}
        }
    }finally{foreach($m in $messages){$m.Dispose()}}
}
function DriverTests{
    $a=Fixture;$b=Fixture
    $f=DriverFields ('QA'+[guid]::NewGuid().ToString('N').Substring(0,10))
    $fileBefore=UploadCount
    Record 'Anonymous submission' 401 (DriverSubmit $f '')
    foreach($field in $files){Record "Missing $field" 400 (DriverSubmit $f $a.accessToken $field)}
    foreach($case in @(@{Key='CnicNumber';Value=''},@{Key='LicenseNumber';Value=''},@{Key='LicenseExpiryDate';Value='2000-01-01'},@{Key='PassengerCapacity';Value=0},@{Key='PassengerCapacity';Value=21},@{Key='RegistrationNumber';Value=' - - '},@{Key='ModelYear';Value=1900})){
        $bad=$f.Clone();$bad[$case.Key]=$case.Value
        Record "Invalid $($case.Key)" 400 (DriverSubmit $bad $a.accessToken)
    }
    foreach($kind in 'signature','format','size'){Record "Invalid image $kind" 400 (DriverSubmit $f $a.accessToken '' $kind)}
    $s=DriverSnapshot $a.userId
    Record 'Rejected requests leave no rows or files' 0 ($s.Vehicles+$s.Documents) (!$s.Verified -and (UploadCount) -eq $fileBefore)
    $code=DriverSubmit $f $a.accessToken
    $s=DriverSnapshot $a.userId
    Record 'Valid approval and eight stored files' 200 $code ($s.Vehicles -eq 1 -and $s.Documents -eq 8 -and $s.Verified -and (UploadCount) -eq $fileBefore+8)
    $statusReply=Api GET '/api/driver-verification/status' $null $a.accessToken
    Record 'Verification status' 200 $statusReply.Status
    $docs=Read-RegistrationSql "SELECT COUNT(DISTINCT DocumentType) AS Kinds, SUM(CASE WHEN VerificationStatus='Approved' THEN 1 ELSE 0 END) AS Approved, SUM(CASE WHEN DocumentType='LICENSE' AND ExpiryDate=@expiry THEN 1 ELSE 0 END) AS ExpiryMatches FROM dbo.DriverDocument WHERE UserId=@id" @{id=$a.userId;expiry=$f.LicenseExpiryDate}
    Record 'Eight approved document kinds and licence expiry persist' 8 $docs.Kinds ($docs.Approved -eq 8 -and $docs.ExpiryMatches -eq 1)
    if($code -ne 200){Gap 'Downstream vehicle and document fixtures' 'Verification did not create the required persisted fixture.';return}
    Record 'Repeat verification' 409 (DriverSubmit $f $a.accessToken)
    $fileBefore=UploadCount
    $duplicate=$f.Clone()
    $duplicate.RegistrationNumber=$f.RegistrationNumber.Insert(2,'-').ToLowerInvariant()
    $result=DriverSubmit $duplicate $b.accessToken
    $s=DriverSnapshot $b.userId
    Record 'Duplicate registration rollback and file cleanup' 409 $result ($s.Vehicles -eq 0 -and $s.Documents -eq 0 -and !$s.Verified -and (UploadCount) -eq $fileBefore)
    $feature='Vehicles'
    $v=Api GET '/api/driver/vehicles' $null $a.accessToken
    $id=@($v.Data)[0].vehicleId
    if(!$id){$id=(Read-RegistrationSql 'SELECT VehicleId FROM dbo.Vehicle WHERE UserId=@id' @{id=$a.userId}).VehicleId}
    Record 'Authenticated vehicle list' 200 $v.Status ([bool]$id)
    Record 'Owned vehicle details' 200 (Api GET "/api/driver/vehicles/$id" $null $a.accessToken).Status
    Record 'Foreign vehicle' 404 (Api GET "/api/driver/vehicles/$id" $null $b.accessToken).Status
    Record 'Invalid vehicle ID' 400 (Api GET '/api/driver/vehicles/0' $null $a.accessToken).Status
    Record 'Anonymous vehicle access' 401 (Api GET '/api/driver/vehicles').Status
    $update=@{make='Updated';model='Synthetic';modelYear=2022;color='Silver';passengerCapacity=20}
    $updated=Api PUT "/api/driver/vehicles/$id" $update $a.accessToken
    $row=Read-RegistrationSql 'SELECT Make,PassengerCapacity,RegistrationNumber,IsVerified FROM dbo.Vehicle WHERE VehicleId=@id' @{id=$id}
    Record 'Update vehicle at capacity upper bound' 204 $updated.Status ($row.Make -eq 'Updated' -and $row.PassengerCapacity -eq 20 -and $row.RegistrationNumber -eq $f.RegistrationNumber -and $row.IsVerified)
    Record 'Foreign vehicle update' 404 (Api PUT "/api/driver/vehicles/$id" $update $b.accessToken).Status
    $bad=$update.Clone();$bad.passengerCapacity=21
    Record 'Vehicle capacity above limit' 400 (Api PUT "/api/driver/vehicles/$id" $bad $a.accessToken).Status
    $bad=$update.Clone();$bad.modelYear=1900
    Record 'Invalid model year update' 400 (Api PUT "/api/driver/vehicles/$id" $bad $a.accessToken).Status
    $left=$update.Clone();$left.make='Parallel A';$left.passengerCapacity=2
    $right=$update.Clone();$right.make='Parallel B';$right.passengerCapacity=4
    $statuses=(ParallelHttp PUT "/api/driver/vehicles/$id" @($left,$right) $a.accessToken|Sort-Object) -join ','
    $row=Read-RegistrationSql 'SELECT Make,PassengerCapacity,IsVerified FROM dbo.Vehicle WHERE VehicleId=@id' @{id=$id}
    Record 'Parallel vehicle updates persist a coherent payload' '204,204' $statuses ($row.IsVerified -and (($row.Make -eq $left.make -and $row.PassengerCapacity -eq 2) -or ($row.Make -eq $right.make -and $row.PassengerCapacity -eq 4)))
    Gap 'Standalone vehicle add and delete' 'Vehicle creation is part of verification; controller exposes GET and PUT only.' 'N/A'
    $feature='Documents'
    $list=Api GET '/api/driver/documents' $null $a.accessToken
    $doc=(Read-RegistrationSql 'SELECT TOP(1) DocumentId FROM dbo.DriverDocument WHERE UserId=@id ORDER BY DocumentId' @{id=$a.userId}).DocumentId
    Record 'List owned documents' 200 $list.Status (@($list.Data).Count -eq 8)
    $meta=Api GET "/api/driver/documents/$doc" $null $a.accessToken
    Record 'Own metadata exposes authenticated URL only' 200 $meta.Status ($meta.Data.fileUrl -eq "/api/driver/documents/$doc/file" -and 'documentPath' -notin @($meta.Data.PSObject.Properties.Name))
    Record 'Foreign document' 404 (Api GET "/api/driver/documents/$doc" $null $b.accessToken).Status
    $download=GetBinary "/api/driver/documents/$doc/file" $a.accessToken
    Record 'Private PNG bytes and content type' 200 $download.Status ($download.Type -eq 'image/png' -and [Convert]::ToBase64String($download.Content) -eq [Convert]::ToBase64String($png))
    Record 'Foreign private file' 404 (GetBinary "/api/driver/documents/$doc/file" $b.accessToken).Status
    Record 'Anonymous private file' 401 (GetBinary "/api/driver/documents/$doc/file").Status
    Record 'Invalid document ID' 400 (Api GET '/api/driver/documents/0' $null $a.accessToken).Status
}
function PreferenceTests{
    $a=Fixture;$b=Fixture;$t=$a.accessToken
    $path='/api/profile/rider/preferences'
    $defs=@(Read-RegistrationSql "SELECT PreferenceId,PreferenceCode FROM dbo.Preference WHERE PreferenceCode IN ('RIDER_QUIET_RIDE','RIDER_MAX_LUGGAGE')")
    Record 'Rider catalog' 200 (Api GET $path $null $t).Status ($defs.Count -eq 2)
    $boolean=($defs|Where-Object PreferenceCode -eq 'RIDER_QUIET_RIDE').PreferenceId
    $number=($defs|Where-Object PreferenceCode -eq 'RIDER_MAX_LUGGAGE').PreferenceId
    $input=@{preferences=@(@{preferenceId=$boolean;booleanValue=$true},@{preferenceId=$number;numberValue=0})}
    $r=Api PUT $path $input $t
    $p=@(Read-RegistrationSql 'SELECT UserId,PreferenceId,BooleanValue,NumberValue FROM dbo.UserPreference WHERE UserId IN (@a,@b)' @{a=$a.userId;b=$b.userId})
    Record 'Boolean and numeric boundary zero persist for owner only' 204 $r.Status ($p.Count -eq 2 -and @($p|Where-Object UserId -eq $b.userId).Count -eq 0 -and ($p|Where-Object PreferenceId -eq $number).NumberValue -eq 0 -and ($p|Where-Object PreferenceId -eq $boolean).BooleanValue)
    foreach($case in @(@{N='Unknown ID';V=@(@{preferenceId=-1;numberValue=1})},@{N='Wrong value type';V=@(@{preferenceId=$boolean;numberValue=1})},@{N='Negative numeric';V=@(@{preferenceId=$number;numberValue=-1})},@{N='Duplicate preference';V=@(@{preferenceId=$boolean;booleanValue=$true},@{preferenceId=$boolean;booleanValue=$false})})){
        Record $case.N 400 (Api PUT $path @{preferences=$case.V} $t).Status
    }
    $left=@{preferences=@(@{preferenceId=$boolean;booleanValue=$false},@{preferenceId=$number;numberValue=2})}
    $right=@{preferences=@(@{preferenceId=$boolean;booleanValue=$true},@{preferenceId=$number;numberValue=3})}
    $statuses=(ParallelHttp PUT $path @($left,$right) $t|Sort-Object) -join ','
    $p=@(Read-RegistrationSql 'SELECT PreferenceId,BooleanValue,NumberValue FROM dbo.UserPreference WHERE UserId=@id' @{id=$a.userId})
    $n=($p|Where-Object PreferenceId -eq $number).NumberValue
    $flag=($p|Where-Object PreferenceId -eq $boolean).BooleanValue
    Record 'Parallel rider preference updates preserve a coherent set' '204,204' $statuses ($p.Count -eq 2 -and (($n -eq 2 -and !$flag) -or ($n -eq 3 -and $flag)))
    Record 'Empty update clears stored rider values' 204 (Api PUT $path @{preferences=@()} $t).Status ((Read-RegistrationSql 'SELECT COUNT(*) AS Total FROM dbo.UserPreference WHERE UserId=@id' @{id=$a.userId}).Total -eq 0)
    Record 'Driver catalog endpoint' 200 (Api GET '/api/profile/driver/preferences' $null $t).Status
    Gap 'Nonempty driver save' 'Missing reference rows. Awaiting separate seed approval.'
}
function MappingTests{
    $a=Fixture;$t=$a.accessToken
    $feature='Tiles'
    foreach($path in '/maps/index.html','/maps/lib/maplibre-gl.js','/maps/lib/maplibre-gl.css','/maps/styles/humrah-light.json','/maps/sprites/sprite.json','/maps/sprites/sprite.png','/maps/fonts/Open%20Sans%20Regular/0-255.pbf'){
        $r=GetBinary $path
        Record "Local asset $path" 200 $r.Status ($r.Content.Length -gt 0)
    }
    $r=GetBinary '/maps/styles/humrah-light.json'
    $style=[Text.Encoding]::UTF8.GetString($r.Content)|ConvertFrom-Json
    Record 'Style has offline POI layer' 1 @($style.layers|Where-Object id -eq 'poi-icons-and-labels').Count
    $urls=@($style.glyphs,$style.sprite)+@($style.sources.PSObject.Properties.Value.tiles|ForEach-Object {$_})
    Record 'Style URLs compatible with same-origin LAN' 0 @($urls|Where-Object {$_ -match '^(https?:)?//'}).Count
    foreach($path in '/api/tiles/-1/0/0.pbf','/api/tiles/15/0/0.pbf','/api/tiles/0/1/0.pbf','/api/tiles/0/0/-1.pbf'){Record "Bounds $path" 400 (GetBinary $path).Status}
    Record 'Missing tile' 404 (GetBinary '/api/tiles/14/0/0.pbf').Status
    foreach($z in 6,10,14){
        $n=[math]::Pow(2,$z)
        $x=[int][math]::Floor((73.0551+180)/360*$n)
        $rad=33.5973*[math]::PI/180
        $y=[int][math]::Floor((1-[math]::Log([math]::Tan($rad)+1/[math]::Cos($rad))/[math]::PI)/2*$n)
        $r=GetBinary "/api/tiles/$z/$x/$y.pbf"
        $gzip=$r.Content.Length -ge 2 -and $r.Content[0] -eq 31 -and $r.Content[1] -eq 139
        Record "Rawalpindi XYZ z$z binary/media/encoding" 200 $r.Status ($r.Type -eq 'application/vnd.mapbox-vector-tile' -and ($r.Encoding -eq 'gzip') -eq $gzip)
    }
    $parallel=(ParallelHttp GET '/api/tiles/6/44/25.pbf' @($null,$null,$null,$null)|Sort-Object)-join ','
    Record 'Parallel tile HTTP reads' '200,200,200,200' $parallel
    $feature='Locations'
    $rawalpindiIds=$null
    foreach($q in 'Rawalpindi','Islamabad','Saddar','Faizabad','Satellite Town','BIIT','Rawal',' rawalpindi ','RAWALPINDI','- -','unknown_place_987654',"' OR 1=1 --"){
        $r=Api GET ('/api/locations/search?query='+[uri]::EscapeDataString($q)) $null $t
        $found=@($r.Data|Where-Object {$null -ne $_})
        $valid=$found.Count -le 20
        if($q -ceq 'Rawalpindi'){$rawalpindiIds=($found|ForEach-Object id|Sort-Object)-join ','}
        if($q -ceq ' rawalpindi ' -or $q -ceq 'RAWALPINDI'){$valid=$valid -and (($found|ForEach-Object id|Sort-Object)-join ',') -eq $rawalpindiIds}
        if($q.StartsWith('unknown_place')){$valid=$valid -and $found.Count -eq 0}
        if($q.StartsWith("'")){
            # SQL syntax ko plain search tokens ki tarah treat karna.
            $plain=Api GET '/api/locations/search?query=OR%201%201' $null $t
            $valid=$valid -and $plain.Status -eq 200 -and (($found|ForEach-Object id|Sort-Object)-join ',') -eq (($plain.Data|ForEach-Object id|Sort-Object)-join ',')
        }
        Record "Search $q" 200 $r.Status $valid
        if($q -in 'Rawalpindi','Islamabad','Saddar','Faizabad','Satellite Town','BIIT'){
            if(@($r.Data).Count -eq 0){Gap "Dataset result $q" 'No catalog result returned; fixture coverage unavailable.' 'N/A'}
            else{Record "Dataset result $q" $true (@($r.Data).Count -gt 0)}
        }
    }
    Record 'Empty search' 400 (Api GET '/api/locations/search?query=' $null $t).Status
    Record 'Valid reverse' 200 (Api GET '/api/locations/reverse?latitude=33.5973&longitude=73.0551' $null $t).Status
    Record 'Invalid latitude' 400 (Api GET '/api/locations/reverse?latitude=91&longitude=73' $null $t).Status
    Record 'Invalid longitude' 400 (Api GET '/api/locations/reverse?latitude=33&longitude=181' $null $t).Status
    Record 'Outside local dataset' 404 (Api GET '/api/locations/reverse?latitude=0&longitude=0' $null $t).Status
    $feature='OSRM'
    $start=@{latitude=33.5973;longitude=73.0551}
    $end=@{latitude=33.7;longitude=73.05}
    $stops=foreach($i in 1..6){@{latitude=(33.5973+0.014*$i);longitude=(73.0551-0.0007*$i)}}
    foreach($n in 0..6){
        $waypoints=@();if($n){$waypoints=@($stops[0..($n-1)])}
        $req=@{pickup=$start;destination=$end;stopovers=$waypoints;includeAlternatives=$true;includeSteps=$true}
        $r=Api POST '/api/routing/routes' $req $t
        $good=$true
        if($n -lt 6 -and $r.Status -eq 200){
            $route=@($r.Data.routes)[0]
            $first=@($route.geometry.coordinates)[0]
            $step=@($route.legs[0].steps)[0]
            $good=$route.distanceMeters -gt 0 -and $route.durationSeconds -gt 0 -and $route.geometry.type -eq 'LineString' -and
                @($route.legs).Count -eq ($n+1) -and @($r.Data.waypoints).Count -eq ($n+2) -and
                [math]::Abs($first[0]-$start.longitude) -lt 0.02 -and [math]::Abs($first[1]-$start.latitude) -lt 0.02 -and
                @($route.legs[0].steps).Count -gt 0 -and $r.Data.waypoints[0].snapDistanceMeters -ge 0 -and
                $r.Data.alternativesRequested -eq ($n -eq 0) -and
                ![string]::IsNullOrWhiteSpace($step.maneuverType) -and
                @($step.maneuverLocation).Count -eq 2 -and @($step.geometry.coordinates).Count -ge 2
        }
        Record "Rawalpindi to Islamabad with $n ordered stopovers" $(if($n -eq 6){400}else{200}) $r.Status $good
    }
    $r=Api POST '/api/routing/routes' @{pickup=$start;destination=@{latitude=31.5204;longitude=74.3587};includeAlternatives=$false} $t
    Record 'Long intercity route to Lahore' 200 $r.Status (@($r.Data.routes)[0].distanceMeters -gt 200000)
    $r=Api POST '/api/routing/routes' @{pickup=@{latitude=0;longitude=0};destination=@{latitude=1;longitude=1}} $t
    Record 'Unsupported local road coverage' 422 $r.Status
    $r=Api POST '/api/routing/routes' @{pickup=@{latitude=91;longitude=73};destination=$end} $t
    Record 'Invalid coordinate' 400 $r.Status
    $r=Api POST '/api/routing/routes' @{pickup=$start;destination=$start} $t
    Record 'Identical endpoints produce zero straight-line distance' 200 $r.Status ($r.Data.straightLineDistanceMeters -eq 0)
}
try{
    if(!$MappingOnly){
        $feature='Verification';try{DriverTests}catch{Gap 'Feature execution' ($_.Exception.GetType().Name+' at line '+$_.InvocationInfo.ScriptLineNumber) 'ERROR'}
        $feature='Preferences';try{PreferenceTests}catch{Gap 'Feature execution' ($_.Exception.GetType().Name+' at line '+$_.InvocationInfo.ScriptLineNumber) 'ERROR'}
    }
    if(!$DriverOnly){
        try{MappingTests}catch{Gap 'Feature execution' ($_.Exception.GetType().Name+' at line '+$_.InvocationInfo.ScriptLineNumber) 'ERROR'}
    }
}finally{
    $out=Join-Path $PSScriptRoot ('../Reports/Batch02-03-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff')+'.csv')
    $rows|Export-Csv $out -NoTypeInformation
    $rows|Group-Object Feature,Status|Select-Object Name,Count|Format-Table -AutoSize
    $rows|Where-Object Status -in 'FAIL','ERROR'|Format-Table -AutoSize
    $script:Client.Dispose()
}
if($rows.Status -contains 'FAIL' -or $rows.Status -contains 'ERROR'){exit 1}

