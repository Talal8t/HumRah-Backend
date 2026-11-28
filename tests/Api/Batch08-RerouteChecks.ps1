# Driver, ride aur booking parent script ke verified HTTP fixture se aate hain.
$tr="/api/rides/$rid/tracking"
$nav="$tr/navigation"
$cfg=(Get-Content "$PSScriptRoot/../../fyp_Humrah/appsettings.json" -Raw|ConvertFrom-Json).Navigation
Check 'Group driver enables GPS sharing' 200 (Api PUT "$tr/sharing" @{enabled=$true} $dt).Status
function SendFix($Lat,$Lon){
    $gps=@{latitude=$Lat;longitude=$Lon;accuracyMeters=8;capturedAt=[DateTimeOffset]::UtcNow.ToString('o')}
    Api POST "$tr/location" $gps $dt
}
$point=@(@($osrm.Data.routes)[0].geometry.coordinates)[0]
Check 'Store group driver on-road GPS' 200 (SendFix $point[1] $point[0]).Status
$initial=Api POST "$nav/process" $null $dt
$initialId=$initial.Data.routeId
Check 'Initial navigation route has an ID and usable geometry' 200 $initial.Status ([bool]$initialId -and $initial.Data.isRouteUsable)
if($initialId){
    # Point aur segments ka nearest fasla independent flat local calculation se check karna.
    function MinDistance($Lat,$Lon,$Line){
        $mx=111195*[math]::Cos($Lat*[math]::PI/180);$my=111195
        $best=[double]::PositiveInfinity
        for($i=1;$i -lt $Line.Count;$i++){
            $ax=($Line[$i-1][0]-$Lon)*$mx;$ay=($Line[$i-1][1]-$Lat)*$my
            $dx=($Line[$i][0]-$Lon)*$mx-$ax;$dy=($Line[$i][1]-$Lat)*$my-$ay
            $length=$dx*$dx+$dy*$dy
            $t=if($length -gt 0){[math]::Clamp(-($ax*$dx+$ay*$dy)/$length,0,1)}else{0}
            $best=[math]::Min($best,[math]::Sqrt([math]::Pow($ax+$t*$dx,2)+[math]::Pow($ay+$t*$dy,2)))
        }
        $best
    }
    $state=Read-RegistrationSql 'SELECT LastAttemptAt FROM dbo.RideNavigationState WHERE RideShareId=@id' @{id=$rid}
    $original=Read-RegistrationSql 'SELECT RouteGeometryJson,RowVersion FROM dbo.RideShare WHERE RideShareId=@id' @{id=$rid}
    $locked=(Read-RegistrationSql 'SELECT LockedAmount FROM dbo.RideCostCalculation WHERE RequestId=@id' @{id=$req}).LockedAmount
    $candidate=$null
    foreach($offset in @(@(0,-0.004),@(-0.004,0),@(0,0.004),@(0.004,0))){
        $probe=Api POST '/api/routing/routes' @{pickup=@{latitude=$point[1]+$offset[0];longitude=$point[0]+$offset[1]};destination=$q;includeAlternatives=$false} $dt
        $w=@($probe.Data.waypoints)[0]
        if($probe.Status -eq 200 -and $w -and (MinDistance $w.latitude $w.longitude $initial.Data.route.geometry.coordinates) -gt $cfg.OffRouteMeters+35){$candidate=$w;break}
    }
    Check 'Find valid road point outside navigation corridor' $true ([bool]$candidate)
    if($candidate){
        for($i=1;$i -le $cfg.RequiredOffRouteFixes;$i++){
            Check "Send distinct off-route sample $i" 200 (SendFix $candidate.latitude $candidate.longitude).Status
            $probe=Api POST "$nav/process" $null $dt
            if($i -lt $cfg.RequiredOffRouteFixes){
                Check "Deviation sample $i does not replace route" 200 $probe.Status ([string](Read-RegistrationSql 'SELECT RouteId FROM dbo.RideNavigationState WHERE RideShareId=@id' @{id=$rid}).RouteId -eq $initialId -and $probe.Data.consecutiveOffRoute -eq $i)
            }
            if($i -eq 1){
                $repeat=Api POST "$nav/process" $null $dt
                Check 'Reprocessing same sample does not increment count' 200 $repeat.Status ($repeat.Data.consecutiveOffRoute -eq 1)
            }
        }
        $stored=(Read-RegistrationSql 'SELECT RouteId FROM dbo.RideNavigationState WHERE RideShareId=@id' @{id=$rid}).RouteId
        if([string]$stored -eq $initialId){
            Check 'Cooldown suppresses immediate rerouting' 200 $probe.Status ($probe.Data.consecutiveOffRoute -eq $cfg.RequiredOffRouteFixes)
            if($state.LastAttemptAt){
                $until=[DateTime]::SpecifyKind($state.LastAttemptAt,[DateTimeKind]::Utc).AddSeconds($cfg.RerouteCooldownSeconds)
                $delay=($until-[DateTime]::UtcNow).TotalMilliseconds
                if($delay -gt 0){Start-Sleep -Milliseconds ([int]$delay+150)}
            }
            Check 'Fresh off-route sample after cooldown' 200 (SendFix $candidate.latitude $candidate.longitude).Status
            $probe=Api POST "$nav/process" $null $dt
        }
        $after=Read-RegistrationSql 'SELECT RouteGeometryJson,RowVersion FROM dbo.RideShare WHERE RideShareId=@id' @{id=$rid}
        $newState=Read-RegistrationSql 'SELECT RouteId,RideVersion FROM dbo.RideNavigationState WHERE RideShareId=@id' @{id=$rid}
        Check 'OSRM reroute installs a different persisted usable route' 200 $probe.Status ($probe.Data.routeId -ne $initialId -and $probe.Data.isRouteUsable -and [string]$newState.RouteId -eq $probe.Data.routeId)
        Check 'Reroute preserves number of remaining route legs' @($initial.Data.route.legs).Count @($probe.Data.route.legs).Count
        Check 'Reroute preserves published geometry, ride version and locked fare' $true ($original.RouteGeometryJson -ceq $after.RouteGeometryJson -and [Convert]::ToBase64String($original.RowVersion) -eq [Convert]::ToBase64String($after.RowVersion) -and $locked -eq (Read-RegistrationSql 'SELECT LockedAmount FROM dbo.RideCostCalculation WHERE RequestId=@id' @{id=$req}).LockedAmount)
    }
}
Check 'Driver can opt out of tracking' 200 (Api PUT "$tr/sharing" @{enabled=$false} $dt).Status
Check 'Opt-out removes usable navigation route' $false ((Api GET $nav $null $dt).Data.isRouteUsable)
