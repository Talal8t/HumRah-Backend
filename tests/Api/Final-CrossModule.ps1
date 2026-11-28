param([switch]$IsolationVerified,[switch]$AfterRestart)
$ErrorActionPreference='Stop';. "$PSScriptRoot/Common.ps1";. "$PSScriptRoot/Registration.Db.ps1"
if(!$IsolationVerified){throw 'Isolation required'};Assert-RegistrationIsolation
$fixture="$PSScriptRoot/../.local/final-cross-module.dpapi";$out="$PSScriptRoot/../Reports/FinalCrossModule-$([bool]$AfterRestart)-$([DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')).csv"
function Check($n,$e,$a,[bool]$proof=$true){[pscustomobject]@{Scenario=$n;Expected=$e;Actual=$a;Status=$(if("$e" -eq "$a" -and $proof){'PASS'}else{'FAIL'})}|Export-Csv $out -Append -NoTypeInformation}
function Api($m,$p,$b=$null,$t=''){Invoke-TestApi -Method $m -Path $p -Body $b -Token $t}
if($AfterRestart){
 $sec=ConvertTo-SecureString ((Get-Content -Raw $fixture).Trim());$f=([PSCredential]::new('fixture',$sec).GetNetworkCredential().Password)|ConvertFrom-Json
 Check 'Same access JWT after final restart' 200 (Api GET '/api/auth/me' $null $f.accessToken).Status
 Check 'Saved location persists after restart' 200 ($saved=Api GET '/api/profile/saved-locations' $null $f.accessToken).Status ($f.locationId -in $saved.Data.savedLocationId)
 Check 'Saved route persists after restart' 200 ($saved=Api GET '/api/profile/saved-routes' $null $f.accessToken).Status ($f.routeId -in $saved.Data.savedRouteId)
 Check 'Share token works after actual restart' 200 (Api POST '/api/safety/shared-journeys/read' @{token=$f.shareToken}).Status
 Check 'Owned vehicle persists after restart' 200 (Api GET "/api/driver/vehicles/$($f.vehicleId)" $null $f.accessToken).Status
 Check 'Revoke persisted share' 204 (Api DELETE "/api/safety/shares/$($f.shareRideId)" $null $f.accessToken).Status
 Check 'Revoked persisted share unavailable' 410 (Api POST '/api/safety/shared-journeys/read' @{token=$f.shareToken}).Status
}else{
 $sec=ConvertTo-SecureString ((Get-Content -Raw "$PSScriptRoot/../.local/final-vehicle-fixture.dpapi").Trim());$v=([PSCredential]::new('fixture',$sec).GetNetworkCredential().Password)|ConvertFrom-Json
 $a=Api POST '/api/auth/login' @{identifier=$v.body.emailAddress;password=$v.body.password};$t=$a.Data.accessToken
 Check 'Final valid login with session' 200 $a.Status ([bool]$a.Data.refreshToken)
 Check 'Retrieve authenticated profile' 200 (Api GET '/api/profile/me' $null $t).Status
 Check 'Emergency contacts available' 200 ($contacts=Api GET '/api/profile/emergency-contacts' $null $t).Status (@($contacts.Data).Count -ge 1)
 $music=(Read-RegistrationSql "SELECT PreferenceId FROM dbo.Preference WHERE PreferenceCode='DRIVER_MUSIC_ALLOWED'").PreferenceId
 Check 'Driver preference persists through enabled modules' 204 (Api PUT '/api/profile/driver/preferences' @{preferences=@(@{preferenceId=$music;booleanValue=$true})} $t).Status ((Read-RegistrationSql 'SELECT BooleanValue FROM dbo.UserPreference WHERE UserId=@u AND PreferenceId=@p' @{u=$a.Data.userId;p=$music}).BooleanValue)
 $loc=Api POST '/api/profile/saved-locations' @{label='Final preservation';address='Synthetic LAN';latitude=33.6;longitude=73.05} $t
 Check 'Create saved location' 201 $loc.Status
 $route=Api POST '/api/profile/saved-routes' @{routeName='Final preservation';origin='Synthetic pickup';destination='Synthetic drop-off';originLatitude=33.6;originLongitude=73.05;destinationLatitude=33.7;destinationLongitude=73.1;stopovers=@()} $t
 Check 'Create saved route' 201 $route.Status
 $spec=Get-Content -Raw "$PSScriptRoot/../.local/final-luggage-fixture.json"|ConvertFrom-Json
 $link=Api POST "/api/safety/rides/$($spec.RideId)/shares" @{expiresMinutes=60;includeOwnLocation=$false} $t
 Check 'Create persistent local driver share' 200 $link.Status
 $raw=($link.Data.relativeUrl -split '#token=')[1]
 Check 'Explicit no-location consent hides GPS' 200 ($view=Api POST '/api/safety/shared-journeys/read' @{token=$raw}).Status ($null -eq $view.Data.latitude)
 Check 'Local PBF tile is served' 200 (Api GET '/api/tiles/0/0/0.pbf').Status
 # Completed synthetic participants already exist from real lifecycle APIs in this batch.
 $sec=ConvertTo-SecureString ((Get-Content -Raw "$PSScriptRoot/../.local/message-fixture.dpapi").Trim());$m=([PSCredential]::new('fixture',$sec).GetNetworkCredential().Password)|ConvertFrom-Json
 $driverAccount=@($m.accounts|Where-Object role -eq 'driver')[0];$riderAccount=@($m.accounts|Where-Object role -eq 'rider')[0]
 $d=Api POST '/api/auth/login' @{identifier=$driverAccount.email;password=$driverAccount.password};$rider=Api POST '/api/auth/login' @{identifier=$riderAccount.email;password=$riderAccount.password}
 $booking=Read-RegistrationSql "SELECT TOP(1) b.BookingId FROM dbo.RideBooking b JOIN dbo.RideShare r ON r.RideShareId=b.RideShareId WHERE r.DriverUserId=@d AND b.RiderUserId=@r AND b.BookingStatus='Completed' AND r.RideStatus='Completed' ORDER BY b.BookingId DESC" @{d=$m.driverUserId;r=$m.riderUserId}
 if($booking){
  Check 'Driver history API' 200 (Api GET '/api/profile/driver/activity' $null $d.Data.accessToken).Status
  Check 'Rider history API' 200 (Api GET '/api/profile/rider/activity' $null $rider.Data.accessToken).Status
  $rating=Api POST "/api/ratings/bookings/$($booking.BookingId)" @{score=5;reviewText='Synthetic final regression';feedbackTags=@()} $rider.Data.accessToken
  Check 'Rider rates completed participation' $true ($rating.Status -in 201,409) ((Read-RegistrationSql 'SELECT COUNT(*) N FROM dbo.Rating WHERE BookingId=@b AND ReviewerUserId=@u' @{b=$booking.BookingId;u=$m.riderUserId}).N -eq 1)
  $rating=Api POST "/api/ratings/bookings/$($booking.BookingId)" @{score=5;reviewText='Synthetic final driver regression';feedbackTags=@()} $d.Data.accessToken
  Check 'Driver rates completed rider' $true ($rating.Status -in 201,409) ((Read-RegistrationSql 'SELECT COUNT(*) N FROM dbo.Rating WHERE BookingId=@b AND ReviewerUserId=@u' @{b=$booking.BookingId;u=$m.driverUserId}).N -eq 1)
 }else{Check 'Completed actual rating fixture exists' $true $false}
 @{accessToken=$t;locationId=$loc.Data.savedLocationId;routeId=$route.Data.savedRouteId;shareToken=$raw;shareRideId=$link.Data.shareRideId;vehicleId=$v.carId}|ConvertTo-Json|ConvertTo-SecureString -AsPlainText -Force|ConvertFrom-SecureString|Set-Content $fixture
}
$rows=Import-Csv $out;$rows|Group-Object Status|Select-Object Name,Count;$rows|Where-Object Status -eq 'FAIL'|Format-Table;if($rows.Status -contains 'FAIL'){exit 1}
