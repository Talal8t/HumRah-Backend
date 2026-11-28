param([switch]$IsolationVerified)
$ErrorActionPreference='Stop';. "$PSScriptRoot/Common.ps1";. "$PSScriptRoot/Registration.Db.ps1";. "$PSScriptRoot/Registration.Cases.ps1"
if(!$IsolationVerified){throw 'Isolation required'};Assert-RegistrationIsolation
$tokens=$null;$errors=$null;$ast=[Management.Automation.Language.Parser]::ParseFile("$PSScriptRoot/Batch02-03-Verification.ps1",[ref]$tokens,[ref]$errors)
foreach($fn in $ast.FindAll({param($n)$n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -in 'DriverFields','DriverSubmit'},$false)){. ([scriptblock]::Create($fn.Extent.Text))}
$png=[Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aVh8AAAAASUVORK5CYII=')
$files='CnicFront','CnicBack','IdentityPhoto','DrivingLicenseImage','VehicleRegistrationDocument','VehicleFrontPhoto','VehicleRearPhoto','VehicleSidePhoto'
function Api($m,$p,$b=$null,$t=''){Invoke-TestApi -Method $m -Path $p -Body $b -Token $t}
$cases=@();$fixture=@()
$prior="$PSScriptRoot/../.local/coordinator-fixtures.dpapi"
if(Test-Path $prior){
 $secure=ConvertTo-SecureString ((Get-Content -Raw $prior).Trim());$fixture=@(([PSCredential]::new('fixture',$secure).GetNetworkCredential().Password)|ConvertFrom-Json)
 foreach($a in $fixture){$active=Read-RegistrationSql "SELECT TOP(1) RideShareId FROM dbo.RideShare WHERE DriverUserId=@u AND RideStatus='InProgress' ORDER BY RideShareId DESC" @{u=$a.tokens.userId};if($active){$cases+=@{rideId=$active.RideShareId;userId=$a.tokens.userId;token=$a.tokens.accessToken}}}
}
if($cases.Count -ne 2){
foreach($i in 1,2){
 $body=New-RegistrationBody;$a=Api POST '/api/auth/signup' $body;if($a.Status -ne 200){throw 'Synthetic signup failed'};$token=$a.Data.accessToken
 $fixture+=@{body=$body;tokens=$a.Data};$fixture|ConvertTo-Json -Depth 12 -Compress|ConvertTo-SecureString -AsPlainText -Force|ConvertFrom-SecureString|Set-Content "$PSScriptRoot/../.local/coordinator-fixtures.dpapi"
 if((Api PUT '/api/profile/mode' @{mode='Driver'} $token).Status -ne 204){throw 'Mode failed'}
 if((DriverSubmit (DriverFields ('QA'+[Guid]::NewGuid().ToString('N').Substring(0,10))) $token) -ne 200){throw 'Verification failed'}
 $v=(Read-RegistrationSql 'SELECT VehicleId FROM dbo.Vehicle WHERE UserId=@u AND IsVerified=1' @{u=$a.Data.userId}).VehicleId
 $pickup=@{latitude=33.5973;longitude=73.0551};$drop=@{latitude=33.6087;longitude=73.0699}
 $route=Api POST '/api/routing/routes' @{pickup=$pickup;destination=$drop;includeAlternatives=$false} $token
 $smoke=(Read-RegistrationSql "SELECT PreferenceId FROM dbo.Preference WHERE PreferenceCode='JOURNEY_SMOKING_ALLOWED'").PreferenceId
 $ride=Api POST '/api/driver/rides' @{vehicleId=$v;origin='Synthetic performance origin';destination='Synthetic performance destination';pickup=$pickup;dropOff=$drop;departureTime=[DateTimeOffset]::UtcNow.AddMinutes(4).ToString('o');selectedRouteCoordinates=@($route.Data.routes)[0].geometry.coordinates;availableSeats=1;preferences=@(@{preferenceId=$smoke;booleanValue=$false})} $token
 if($ride.Status -ne 201){throw 'Publish failed'};$id=$ride.Data.rideShareId
 if((Api POST "/api/rides/$id/lifecycle/start" $null $token).Status -ne 200){throw 'Start failed'}
 if((Api PUT "/api/rides/$id/tracking/sharing" @{enabled=$true} $token).Status -ne 200){throw 'Consent failed'}
 $cases+=@{rideId=$id;userId=$a.Data.userId;token=$token}
}
}
Add-Type -ReferencedAssemblies @([Net.Http.HttpClient].Assembly.Location,[Diagnostics.Stopwatch].Assembly.Location,[Net.HttpStatusCode].Assembly.Location) -TypeDefinition @"
using System;using System.Diagnostics;using System.Net.Http;using System.Threading.Tasks;
public class HumrahTimedResult {public int Status;public long Milliseconds;}
public static class HumrahTimedDispatch {
 public static Task<HumrahTimedResult>[] Start(HttpClient c,HttpRequestMessage[] requests){var gate=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);var tasks=new Task<HumrahTimedResult>[requests.Length];for(int i=0;i<tasks.Length;i++)tasks[i]=Send(c,requests[i],gate.Task);gate.SetResult(true);return tasks;}
 static async Task<HumrahTimedResult> Send(HttpClient c,HttpRequestMessage request,Task gate){await gate;var watch=Stopwatch.StartNew();using(var response=await c.SendAsync(request)){await response.Content.ReadAsByteArrayAsync();return new HumrahTimedResult{Status=(int)response.StatusCode,Milliseconds=watch.ElapsedMilliseconds};}}
}
"@
$results=@();$wall=[Diagnostics.Stopwatch]::StartNew()
foreach($round in 1..10){
 $requests=@()
 try{
  foreach($c in $cases){
   # Synthetic route-linked GPS; no real user's position is altered.
   $payload=@{latitude=33.5973;longitude=73.0551;accuracyMeters=10;capturedAt=[DateTimeOffset]::UtcNow.ToString('o');speedKmh=0}|ConvertTo-Json -Compress
   $m=[Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::Post,"$script:TestBaseUrl/api/rides/$($c.rideId)/tracking/location")
   $m.Headers.Authorization=[Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$c.token);$m.Content=[Net.Http.StringContent]::new($payload,[Text.Encoding]::UTF8,'application/json');$requests+=$m
  }
  foreach($task in [HumrahTimedDispatch]::Start($script:Client,[Net.Http.HttpRequestMessage[]]$requests)){$r=$task.GetAwaiter().GetResult();$results+=[pscustomobject]@{Round=$round;Status=$r.Status;Milliseconds=$r.Milliseconds}}
 }finally{foreach($r in $requests){$r.Dispose()}}
}
$wall.Stop();$out="$PSScriptRoot/../Reports/CoordinatorTracking-$([DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')).csv";$results|Export-Csv $out -NoTypeInformation
foreach($c in $cases){
 $stored=Read-RegistrationSql 'SELECT Latitude,Longitude,LocationCapturedAt FROM dbo.RideLiveStatus WHERE RideShareId=@r AND UserId=@u AND BookingId IS NULL' @{r=$c.rideId;u=$c.userId}
 if($stored.Latitude -ne 33.5973 -or $stored.Longitude -ne 73.0551 -or !$stored.LocationCapturedAt){throw 'Location persistence failed'}
 if((Api POST "/api/rides/$($c.rideId)/lifecycle/complete" $null $c.token).Status -ne 200){throw 'Completion failed'}
}
$sorted=@($results.Milliseconds|Sort-Object);$metric=[pscustomobject]@{Requests=$results.Count;Successes=@($results|Where-Object Status -eq 200).Count;WallMilliseconds=$wall.ElapsedMilliseconds;MaxMilliseconds=$sorted[-1];P95Milliseconds=$sorted[[int][Math]::Ceiling($sorted.Count*.95)-1]}
$metric|ConvertTo-Json|Tee-Object -FilePath "$PSScriptRoot/../.local/coordinator-tracking-metrics.json"
if($metric.Successes -ne 20){throw 'Unexpected tracking response; inspect preserved CSV'}

