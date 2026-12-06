param([switch]$IsolationVerified)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/Common.ps1"
. "$PSScriptRoot/Registration.Db.ps1"
. "$PSScriptRoot/Registration.Cases.ps1"
if(!$IsolationVerified){throw 'Isolated Testing API required'}
Assert-RegistrationIsolation
$account=(Test-SignupAttempt (New-RegistrationBody) 200).Reply.Data
if(!$account.accessToken){throw 'Synthetic account unavailable'}
function Api($method,$path,$body=$null){
    Invoke-TestApi -Method $method -Path $path -Body $body -Token $account.accessToken
}
function Expect($name,$status,$response){
    if($response.Status -ne $status){throw "$name expected $status, got $($response.Status)"}
    "PASS: $name"
}
$limits=(Api GET '/api/routing/limits').Data
$smoke=(Read-RegistrationSql "SELECT PreferenceId FROM dbo.Preference WHERE PreferenceCode='JOURNEY_SMOKING_ALLOWED' AND CreatedByUserId IS NULL").PreferenceId
$start=[DateTimeOffset]::UtcNow.AddHours(1)
$plan=@{
    origin='Synthetic pickup';destination='Synthetic dropoff';tripMode='Scheduled'
    pickup=@{latitude=33.5973;longitude=73.0551};dropOff=@{latitude=33.6087;longitude=73.0699}
    departureWindowStart=$start.ToString('o');departureWindowEnd=$start.AddMinutes(30).ToString('o')
    requiredSeats=1;luggageBags=0
    preferences=@(@{preferenceId=$smoke;booleanValue=$false;allowCompromise=$false})
}
$path='/api/rider/trip-plans'
$legacy=Api POST $path $plan
Expect 'Omitted flexibility remains backwards compatible' 201 $legacy
$tooFar=$plan.Clone();$tooFar.riderLocationFlexibilityMeters=$limits.maximumRiderLocationFlexibilityMeters+1
Expect 'Above server maximum is rejected' 400 (Api POST $path $tooFar)
$negative=$plan.Clone();$negative.riderLocationFlexibilityMeters=-1
Expect 'Negative flexibility is rejected' 400 (Api POST $path $negative)
$explicit=$plan.Clone();$explicit.riderLocationFlexibilityMeters=0
if (!$limits.individualRiderFlexibilityEnabled) {
    throw 'Individual rider flexibility is not enabled in Testing.'
}
$created=Api POST $path $explicit
Expect 'Create accepts explicit zero' 201 $created
$id=$created.Data.tripPlanId
$row=Read-RegistrationSql 'SELECT RiderLocationFlexibilityMeters AS Meters FROM dbo.RiderTripPlan WHERE TripPlanId=@id' @{id=$id}
if($null -eq $row.Meters -or $row.Meters -ne 0){throw 'Zero was not persisted'}
$read=Api GET "$path/$id"
Expect 'Read returns the saved selection' 200 $read
if($null -eq $read.Data.riderLocationFlexibilityMeters -or $read.Data.riderLocationFlexibilityMeters -ne 0){throw 'Read lost the zero selection'}
Expect 'Update without flexibility keeps the selection' 200 (Api PUT "$path/$id" $plan)
$row=Read-RegistrationSql 'SELECT RiderLocationFlexibilityMeters AS Meters FROM dbo.RiderTripPlan WHERE TripPlanId=@id' @{id=$id}
if($null -eq $row.Meters -or $row.Meters -ne 0){throw 'Omitted update overwrote zero'}
$nullSelection=$plan.Clone();$nullSelection.riderLocationFlexibilityMeters=$null
Expect 'Explicit null on update keeps zero' 200 (Api PUT "$path/$id" $nullSelection)
$row=Read-RegistrationSql 'SELECT RiderLocationFlexibilityMeters AS Meters FROM dbo.RiderTripPlan WHERE TripPlanId=@id' @{id=$id}
if($null -eq $row.Meters -or $row.Meters -ne 0){throw 'Null update overwrote zero'}
$legacyNull=Api POST $path $nullSelection
Expect 'Explicit null on create uses policy default' 201 $legacyNull
$row=Read-RegistrationSql 'SELECT RiderLocationFlexibilityMeters AS Meters FROM dbo.RiderTripPlan WHERE TripPlanId=@id' @{id=$legacyNull.Data.tripPlanId}
if($null -ne $row.Meters -and $row.Meters -isnot [DBNull]){throw 'Null create persisted an override'}
"Effective maximum: $($limits.effectiveMaximumRiderLocationFlexibilityMeters) m"
if($limits.effectiveMaximumRiderLocationFlexibilityMeters -ne 1500){throw 'Unexpected effective maximum'}
$explicit.riderLocationFlexibilityMeters=$limits.maximumRiderLocationFlexibilityMeters
Expect 'Update accepts configured maximum' 200 (Api PUT "$path/$id" $explicit)
$row=Read-RegistrationSql 'SELECT RiderLocationFlexibilityMeters AS Meters FROM dbo.RiderTripPlan WHERE TripPlanId=@id' @{id=$id}
if($row.Meters -ne $limits.maximumRiderLocationFlexibilityMeters){throw 'Updated limit was not persisted'}
