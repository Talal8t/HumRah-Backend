# Is script mein dono booking IDs actual acceptance endpoints se aati hain.
$tr="/api/rides/$rid/tracking"
Check 'Multi-passenger driver sharing' 200 (Api PUT "$tr/sharing" @{enabled=$true} $dt).Status
$gps=@{latitude=$p.latitude;longitude=$p.longitude;accuracyMeters=8;capturedAt=[DateTimeOffset]::UtcNow.ToString('o')}
Check 'Multi-passenger accurate driver fix' 200 (Api POST "$tr/location" $gps $dt).Status
foreach($party in @(@{Id=$bid;Token=$rt;Other=$secondBooking},@{Id=$secondBooking;Token=$yt;Other=$bid})){
    Check 'Passenger opts into own booking tracking' 200 (Api PUT "$tr/sharing" @{enabled=$true;bookingId=$party.Id} $party.Token).Status
    $gps.bookingId=$party.Id;$gps.capturedAt=[DateTimeOffset]::UtcNow.ToString('o')
    Check 'Persist passenger GPS for booked seat' 200 (Api POST "$tr/location" $gps $party.Token).Status
    $shown=Api GET $tr $null $party.Token
    Check 'Rider payload exposes only own booking location' 200 $shown.Status (@($shown.Data.riders).Count -eq 1 -and @($shown.Data.riders)[0].bookingId -eq $party.Id)
    Check 'Cross-booking message read denied' 404 (Api GET "/api/messages/rides/$rid/bookings/$($party.Other)" $null $party.Token).Status
}
$eta=Api POST "$tr/pickup-eta/refresh" $null $dt
$etaRows=@(Read-RegistrationSql 'SELECT DriverDistanceToPickupKm FROM dbo.BookingPickupEstimate WHERE BookingId IN (@a,@b)' @{a=$bid;b=$secondBooking})
Check 'Two pickup ETA rows persist near shared pickup' 200 $eta.Status ($etaRows.Count -eq 2 -and @($etaRows|Where-Object {$null -ne $_.DriverDistanceToPickupKm -and $_.DriverDistanceToPickupKm -ge 0 -and $_.DriverDistanceToPickupKm -lt 0.25}).Count -eq 2)
for($i=0;$i -lt 6;$i++){
    $state=(Api GET $life $null $dt).Data
    $next=$null;$action=$null
    foreach($option in 'arrive','pickup','drop-off'){
        $field=@{arrive='canArrive';pickup='canPickup';'drop-off'='canDropoff'}[$option]
        $next=$state.passengers|Where-Object {$_.$field}|Select-Object -First 1
        if($next){$action=$option;break}
    }
    if(!$next){Check 'Next ordered passenger step exists' $true $false;break}
    $step=Api POST "$life/bookings/$($next.bookingId)/$action" $null $dt
    Check "Ordered multi-passenger $action" 200 $step.Status
    if($step.Status -ne 200){break}
    if($action -eq 'drop-off'){
        $token=if($next.bookingId -eq $bid){$rt}else{$yt}
        Check 'Completed passenger switches while overall journey active' 204 (Api PUT '/api/profile/mode' @{mode='Driver'} $token).Status ((Read-RegistrationSql 'SELECT RideStatus FROM dbo.RideShare WHERE RideShareId=@r' @{r=$rid}).RideStatus -eq 'InProgress')
    }
}
Check 'Complete two-passenger group journey' 200 (Api POST "$life/complete" $null $dt).Status
$cost=Read-RegistrationSql 'SELECT RouteDistanceKm,JourneyCost FROM dbo.RideShare WHERE RideShareId=@r' @{r=$rid}
$passengers=@(Read-RegistrationSql @'
SELECT rr.PickupRouteKm,rr.DropoffRouteKm,rr.RequestedSeats,c.LockedAmount,c.MaximumAcceptedAmount,c.FinalAmount
FROM dbo.RideBooking b JOIN dbo.RideRequest rr ON rr.RequestId=b.RequestId
JOIN dbo.RideCostCalculation c ON c.RequestId=rr.RequestId
WHERE b.RideShareId=@r AND b.BookingStatus='Completed'
'@ @{r=$rid})
if($passengers.Count -eq 2){
    # Published road segments ka independent decimal calculation.
    $bounds=@(0,$cost.RouteDistanceKm)+@($passengers.PickupRouteKm)+@($passengers.DropoffRouteKm)
    $bounds=@($bounds|Sort-Object -Unique)
    $allGood=$true;$paid=[decimal]0
    foreach($person in $passengers){
        $expected=[decimal]0
        for($j=1;$j -lt $bounds.Count;$j++){
            $a=[decimal]$bounds[$j-1];$b=[decimal]$bounds[$j]
            if($person.PickupRouteKm -le $a -and $person.DropoffRouteKm -ge $b){
                $occupancy=1+($passengers|Where-Object {$_.PickupRouteKm -le $a -and $_.DropoffRouteKm -ge $b}|Measure-Object RequestedSeats -Sum).Sum
                $expected+=(($b-$a)*[decimal]$cost.JourneyCost/[decimal]$cost.RouteDistanceKm)*$person.RequestedSeats/$occupancy
            }
        }
        $cap=[math]::Min([decimal]$person.LockedAmount,[decimal]$person.MaximumAcceptedAmount)
        $expected=[math]::Floor([math]::Min($expected,$cap)*100)/100
        $allGood=$allGood -and $null -ne $person.FinalAmount -and $person.FinalAmount -eq $expected
        $paid+=[decimal]$person.FinalAmount
    }
    Check 'Independent segment formula matches both persisted payments' $true ($allGood -and $paid -le $cost.JourneyCost)
}else{Check 'Two completed passengers with fare rows' 2 $passengers.Count}
