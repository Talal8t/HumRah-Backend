param([switch]$IsolationVerified)
$ErrorActionPreference='Stop';. "$PSScriptRoot/Common.ps1";. "$PSScriptRoot/Registration.Db.ps1"
if(!$IsolationVerified){throw 'Isolation required'};Assert-RegistrationIsolation
$sec=ConvertTo-SecureString ((Get-Content -Raw "$PSScriptRoot/../.local/message-fixture.dpapi").Trim());$f=([PSCredential]::new('fixture',$sec).GetNetworkCredential().Password)|ConvertFrom-Json
foreach($a in $f.accounts){$login=Invoke-TestApi -Method POST -Path '/api/auth/login' -Body @{identifier=$a.email;password=$a.password};if($login.Status -ne 200){throw 'Fixture auth failed'};$f.($a.role+'Token')=$login.Data.accessToken}
$dt=$f.driverToken;$rt=$f.riderToken;$r=@{id=$f.riderUserId};$waiting=@{token=$f.outsiderToken}
$book=Read-RegistrationSql "SELECT TOP(1) b.BookingId,b.RideShareId FROM dbo.RideBooking b JOIN dbo.RideShare s ON s.RideShareId=b.RideShareId WHERE s.DriverUserId=@d AND b.RiderUserId=@r AND b.BookingStatus='Confirmed' AND s.RideStatus='Scheduled' ORDER BY b.BookingId DESC" @{d=$f.driverUserId;r=$f.riderUserId}
if(!$book){throw 'Open authorized messaging fixture required; do not bypass terminal rules'}
$chat="/api/messages/rides/$($book.RideShareId)/bookings/$($book.BookingId)"
$out="$PSScriptRoot/../Reports/FinalSignalR-$([DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')).csv"
function Api($m,$p,$b=$null,$t=''){Invoke-TestApi -Method $m -Path $p -Body $b -Token $t}
function Check($n,$e,$a,[bool]$proof=$true){[pscustomobject]@{Scenario=$n;Expected=$e;Actual=$a;Status=$(if("$e" -eq "$a" -and $proof){'PASS'}else{'FAIL'})}|Export-Csv $out -Append -NoTypeInformation}
. "$PSScriptRoot/Batch07-SignalR.ps1"
$rows=Import-Csv $out;$rows|Group-Object Status|Select-Object Name,Count;if($rows.Status -contains 'FAIL'){exit 1}
