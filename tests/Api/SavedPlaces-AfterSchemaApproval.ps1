param([switch]$IsolationVerified,[switch]$SchemaApproved)
$ErrorActionPreference='Stop'
if(!$IsolationVerified -or !$SchemaApproved){throw 'Approved saved-place schema and verified Testing API required.'}
. "$PSScriptRoot/Common.ps1"
. "$PSScriptRoot/Registration.Db.ps1"
. "$PSScriptRoot/Registration.Cases.ps1"
Assert-RegistrationIsolation
$proof=Read-RegistrationSql "SELECT CASE WHEN OBJECT_ID('dbo.SavedLocation','U') IS NOT NULL AND OBJECT_ID('dbo.SavedRoute','U') IS NOT NULL THEN 1 ELSE 0 END AS Ready"
if($proof.Ready -ne 1){throw 'Approved schema missing.'}
$fixture=(Test-SignupAttempt (New-RegistrationBody) 200).Reply.Data
$other=(Test-SignupAttempt (New-RegistrationBody) 200).Reply.Data
if(!$fixture.accessToken -or !$other.accessToken){throw 'Synthetic fixtures required.'}
foreach($kind in 'saved-locations','saved-routes'){
    $path="/api/profile/$kind"
    $body=if($kind -eq 'saved-locations'){
        @{label='Synthetic';address='Synthetic local address';latitude=33.6;longitude=73.05}
    }else{
        @{routeName='Synthetic';origin='Pickup';destination='Drop-off';originLatitude=33.6;originLongitude=73.05;destinationLatitude=33.7;destinationLongitude=73.1;stopovers=@()}
    }
    $result=Invoke-TestApi -Method POST -Path $path -Body $body -Token $fixture.accessToken
    if($result.Status -ne 201){throw 'Create did not return 201.'}
    $id=if($kind -eq 'saved-locations'){$result.Data.savedLocationId}else{$result.Data.savedRouteId}
    if(!$id){throw 'Missing saved identifier.'}
    $table=if($kind -eq 'saved-locations'){'SavedLocation'}else{'SavedRoute'}
    $key=if($kind -eq 'saved-locations'){'SavedLocationId'}else{'SavedRouteId'}
    $count=Read-RegistrationSql "SELECT COUNT(*) AS N FROM dbo.$table WHERE $key=@id AND UserId=@u" @{id=$id;u=$fixture.userId}
    if($count.N -ne 1){throw 'SQL ownership persistence failed.'}
    if((Invoke-TestApi -Method GET -Path "$path/$id" -Token $other.accessToken).Status -ne 404){throw 'Foreign record exposed.'}
    if((Invoke-TestApi -Method PUT -Path "$path/$id" -Body $body -Token $fixture.accessToken).Status -ne 200){throw 'Update failed.'}
    if((Invoke-TestApi -Method DELETE -Path "$path/$id" -Token $fixture.accessToken).Status -ne 204){throw 'Delete failed.'}
    $count=Read-RegistrationSql "SELECT COUNT(*) AS N FROM dbo.$table WHERE $key=@id" @{id=$id}
    if($count.N -ne 0){throw 'Delete SQL verification failed.'}
}
$script:Client.Dispose()
'PASS: prepared saved-place ownership and CRUD assertions.'
