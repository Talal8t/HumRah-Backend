param([switch]$IsolationVerified, [string]$FixtureName = "final-vehicle-fixture.dpapi")
$ErrorActionPreference='Stop';. "$PSScriptRoot/Common.ps1";. "$PSScriptRoot/Registration.Db.ps1";. "$PSScriptRoot/Registration.Cases.ps1"
if(!$IsolationVerified){throw 'Isolation required'};Assert-RegistrationIsolation
$out="$PSScriptRoot/../Reports/FinalVehicle-$([DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')).csv"
function Check($n,$e,$a,[bool]$proof=$true){[pscustomobject]@{Scenario=$n;Expected=$e;Actual=$a;Status=$(if("$e" -eq "$a" -and $proof){'PASS'}else{'FAIL'})}|Export-Csv $out -Append -NoTypeInformation}
function Api($m,$p,$b=$null,$t=''){Invoke-TestApi -Method $m -Path $p -Body $b -Token $t}
$tokens=$null;$errors=$null;$ast=[Management.Automation.Language.Parser]::ParseFile("$PSScriptRoot/Batch02-03-Verification.ps1",[ref]$tokens,[ref]$errors)
foreach($fn in $ast.FindAll({param($n)$n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -in 'DriverFields','DriverSubmit'},$false)){. ([scriptblock]::Create($fn.Extent.Text))}
$png=[Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aVh8AAAAASUVORK5CYII=');$files='CnicFront','CnicBack','IdentityPhoto','DrivingLicenseImage','VehicleRegistrationDocument','VehicleFrontPhoto','VehicleRearPhoto','VehicleSidePhoto'
$fixture="$PSScriptRoot/../.local/$FixtureName"
if(Test-Path $fixture){$sec=ConvertTo-SecureString ((Get-Content -Raw $fixture).Trim());$f=([PSCredential]::new('fixture',$sec).GetNetworkCredential().Password)|ConvertFrom-Json}else{
 $body=New-RegistrationBody;$a=Api POST '/api/auth/signup' $body;$bbody=New-RegistrationBody;$b=Api POST '/api/auth/signup' $bbody
 if($a.Status -ne 200 -or $b.Status -ne 200){throw 'Synthetic signup failed'};$f=@{body=$body;otherBody=$bbody;user=$a.Data;other=$b.Data};$f|ConvertTo-Json -Depth 12 -Compress|ConvertTo-SecureString -AsPlainText -Force|ConvertFrom-SecureString|Set-Content $fixture
}
$t=$f.user.accessToken;$xt=$f.other.accessToken;$uid=$f.user.userId
Check 'Driver mode before verification' 204 (Api PUT '/api/profile/mode' @{mode='Driver'} $t).Status
$initial=Read-RegistrationSql 'SELECT COUNT(*) N FROM dbo.Vehicle WHERE UserId=@u' @{u=$uid}
if($initial.N -eq 0){Check 'Personal and first typed vehicle verification' 200 (DriverSubmit (DriverFields ('QA'+[Guid]::NewGuid().ToString('N').Substring(0,10))) $t)}
$vehicles=(Api GET '/api/driver/vehicles' $null $t).Data;$first=@($vehicles)[0];if(!$first.vehicleId){throw 'Initial verification missing'}
$base='/api/driver/vehicles'
function Register($type,$capacity){$plate='QA'+[Guid]::NewGuid().ToString('N').Substring(0,10);Api POST $base @{vehicleType=$type;make='Synthetic';model='Fixture';modelYear=2023;color='Black';registrationNumber=$plate;passengerCapacity=$capacity} $t}
$car=Register 'Car' 4;Check 'Additional car registration' 200 $car.Status
$bike=Register 'Motorcycle' 1;Check 'Additional motorcycle registration' 200 $bike.Status
if(!$car.Data.vehicleId -or !$bike.Data.vehicleId){throw 'Additional registration failed'}
Check 'Multiple vehicle listing' 200 ($all=Api GET $base $null $t).Status (@($all.Data).Count -ge 3)
Check 'New car initially unverified' $false $car.Data.isVerified
Check 'Motorcycle capacity two rejected' 400 (Register 'Motorcycle' 2).Status
Check 'Car capacity zero rejected' 400 (Register 'Car' 0).Status
Check 'Car capacity 21 rejected' 400 (Register 'Car' 21).Status
$duplicate=@{vehicleType='Car';make='Synthetic';model='Fixture';modelYear=2023;color='Black';registrationNumber=(' '+$car.Data.registrationNumber.ToLowerInvariant().Insert(2,'-')+' ');passengerCapacity=4}
Check 'Normalized duplicate registration rejected' 409 (Api POST $base $duplicate $t).Status
Check 'Cross-owner duplicate registration rejected' 409 (Api POST $base $duplicate $xt).Status
Check 'Other user cannot retrieve vehicle' 404 (Api GET "$base/$($car.Data.vehicleId)" $null $xt).Status
$edit=@{vehicleType='Car';make='Synthetic';model='Fixture';modelYear=2023;color='Blue';passengerCapacity=4;rowVersion=$car.Data.rowVersion}
Check 'Owner edits vehicle with rowversion' 204 (Api PUT "$base/$($car.Data.vehicleId)" $edit $t).Status
Check 'Stale edit rejected' 409 (Api PUT "$base/$($car.Data.vehicleId)" $edit $t).Status
function State($v,$action){$read=Api GET "$base/$v" $null $t;Api POST "$base/$v/$action" @{rowVersion=$read.Data.rowVersion} $t}
Check 'Incomplete vehicle reverification rejected' 409 (State $car.Data.vehicleId 'reverify').Status
function Upload($v,$type,$number=$null,$token=$t){
 $m=[Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::Post,"$script:TestBaseUrl$base/$v/documents");$m.Headers.Authorization=[Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$token);$m.Content=[Net.Http.MultipartFormDataContent]::new()
 try{$m.Content.Add([Net.Http.StringContent]::new($type),'DocumentType');if($number){$m.Content.Add([Net.Http.StringContent]::new($number),'DocumentNumber')};$bytes=[Net.Http.ByteArrayContent]::new($png);$bytes.Headers.ContentType=[Net.Http.Headers.MediaTypeHeaderValue]::new('image/png');$m.Content.Add($bytes,'File','synthetic.png');$reply=$script:Client.SendAsync($m).GetAwaiter().GetResult();try{[pscustomobject]@{Status=[int]$reply.StatusCode;Data=($reply.Content.ReadAsStringAsync().GetAwaiter().GetResult()|ConvertFrom-Json)}}finally{$reply.Dispose()}}finally{$m.Dispose()}
}
Check 'Other user cannot upload vehicle document' 404 (Upload $car.Data.vehicleId 'VEHICLE_FRONT' $null $xt).Status
Check 'Personal document cannot be vehicle-linked' 400 (Upload $car.Data.vehicleId 'CNIC_FRONT').Status
Check 'Mismatched registration document rejected' 400 (Upload $car.Data.vehicleId 'VEHICLE_REGISTRATION' 'DIFFERENT').Status
foreach($v in $car.Data,$bike.Data){foreach($type in 'VEHICLE_REGISTRATION','VEHICLE_FRONT','VEHICLE_REAR','VEHICLE_SIDE'){Check "$type linked to $($v.vehicleId)" 200 (Upload $v.vehicleId $type $v.registrationNumber).Status}}
Check 'Car verified after complete document set' $true (Api GET "$base/$($car.Data.vehicleId)" $null $t).Data.isVerified
Check 'Motorcycle independently verified' $true (Api GET "$base/$($bike.Data.vehicleId)" $null $t).Data.isVerified
$documents=Api GET "$base/$($car.Data.vehicleId)/documents" $null $t
Check 'Exactly owned document set returned' 200 $documents.Status (@($documents.Data).Count -eq 4 -and @($documents.Data|Where-Object vehicleId -ne $car.Data.vehicleId).Count -eq 0)
$doc=@($documents.Data)[0];Check 'Owner reads private document file' 200 (Api GET $doc.fileUrl $null $t).Status
Check 'Other user cannot read private file' 404 (Api GET $doc.fileUrl $null $xt).Status
Check 'Document replacement retains history' 200 (Upload $car.Data.vehicleId 'VEHICLE_FRONT').Status ((Read-RegistrationSql "SELECT COUNT(*) N FROM dbo.DriverDocument WHERE VehicleId=@v AND DocumentType='VEHICLE_FRONT'" @{v=$car.Data.vehicleId}).N -eq 2)
Check 'Personal documents remain independent' 4 (Read-RegistrationSql "SELECT COUNT(*) N FROM dbo.DriverDocument WHERE UserId=@u AND VehicleId IS NULL AND DocumentType IN('CNIC_FRONT','CNIC_BACK','IDENTITY_PHOTO','LICENSE')" @{u=$uid}).N
Check 'Deactivate first vehicle' 200 (State $first.vehicleId 'deactivate').Status
Check 'Deactivate car' 200 (State $car.Data.vehicleId 'deactivate').Status
Check 'Another eligible vehicle preserves driver verification' $true (Read-RegistrationSql 'SELECT DriverVerified FROM dbo.[User] WHERE UserId=@u' @{u=$uid}).DriverVerified
Check 'Remove final eligible motorcycle' 200 (State $bike.Data.vehicleId 'remove').Status
Check 'No eligible vehicle revokes driver verification' $false (Read-RegistrationSql 'SELECT DriverVerified FROM dbo.[User] WHERE UserId=@u' @{u=$uid}).DriverVerified
Check 'Current mode not silently changed' 'Driver' (Read-RegistrationSql 'SELECT CurrentMode FROM dbo.[User] WHERE UserId=@u' @{u=$uid}).CurrentMode
$replacement=Register 'Car' 2;Check 'Unverified account can register replacement' 200 $replacement.Status
Check 'Reactivate verified car restores eligibility' 200 (State $car.Data.vehicleId 'reactivate').Status ((Read-RegistrationSql 'SELECT DriverVerified FROM dbo.[User] WHERE UserId=@u' @{u=$uid}).DriverVerified)
$removed=(Api GET "$base/$($bike.Data.vehicleId)" $null $t).Data
$again=Api POST $base @{vehicleType='Motorcycle';make='Synthetic';model='Fixture';modelYear=2023;color='Black';registrationNumber=$bike.Data.registrationNumber;passengerCapacity=1;rowVersion=$removed.rowVersion} $t
Check 'Removed owned registration reuses identity' 200 $again.Status ($again.Data.vehicleId -eq $bike.Data.vehicleId -and !$again.Data.isVerified)
Check 'Explicit complete reverify restores motorcycle' 200 (State $bike.Data.vehicleId 'reverify').Status
$f|Add-Member -NotePropertyName carId -NotePropertyValue $car.Data.vehicleId -Force;$f|Add-Member -NotePropertyName bikeId -NotePropertyValue $bike.Data.vehicleId -Force;$f|Add-Member -NotePropertyName firstId -NotePropertyValue $first.vehicleId -Force;$f|ConvertTo-Json -Depth 12 -Compress|ConvertTo-SecureString -AsPlainText -Force|ConvertFrom-SecureString|Set-Content $fixture
$rows=Import-Csv $out;$rows|Group-Object Status|Select-Object Name,Count;$rows|Where-Object Status -eq 'FAIL'|Format-Table;if($rows.Status -contains 'FAIL'){exit 1}
