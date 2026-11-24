$ErrorActionPreference = 'Stop'
$base = 'http://localhost:8081'
$report = Join-Path $PSScriptRoot 'humrah-iis-workflow-result.txt'
Set-Content -LiteralPath $report -Value 'HumRah IIS authorized workflow in progress'

function Write-Result([string]$message) {
    Write-Host $message
    Add-Content -LiteralPath $report -Value $message
}

function Invoke-HumRah([string]$path, [string]$method = 'GET', [hashtable]$headers = @{}, [string]$body) {
    $options = @{ Uri = "$base$path"; Method = $method; Headers = $headers; UseBasicParsing = $true; TimeoutSec = 15 }
    if ($body) { $options.ContentType = 'application/json'; $options.Body = $body }
    try {
        $response = Invoke-WebRequest @options
        return @{ Code = [int]$response.StatusCode; Data = (ConvertFrom-Json -InputObject $response.Content) }
    } catch {
        if ($_.Exception.Response) { return @{ Code = [int]$_.Exception.Response.StatusCode } }
        return @{ Code = 0 }
    }
}

function Connect-HumRah([string]$label) {
    $identifier = Read-Host "$label test account phone number"
    $password = Read-Host "$label test account password" -AsSecureString
    if (!$identifier -or !$password.Length) { Write-Result "NOT RUN - $label login prompt cancelled"; return $null }
    $credential = New-Object System.Management.Automation.PSCredential($identifier, $password)
    $payload = @{ identifier = $credential.UserName; password = $credential.GetNetworkCredential().Password }
    try { $reply = Invoke-HumRah '/api/auth/login' POST @{} ($payload | ConvertTo-Json -Compress) }
    finally { $payload.Clear(); $credential = $null }
    if ($reply.Code -eq 200 -and $reply.Data.accessToken -and $reply.Data.userId -gt 0) {
        Write-Result "PASS - $label login HTTP 200 with JWT and user ID"
        return @{ Headers = @{ Authorization = "Bearer $($reply.Data.accessToken)" }; UserId = $reply.Data.userId }
    }
    Write-Result "FAIL - $label login HTTP $($reply.Code) or missing JWT/user ID"
    return $null
}

function Read-HumRah([string]$label, [string]$path, [hashtable]$session, [int]$expected = 200) {
    $reply = Invoke-HumRah $path GET $session.Headers
    $status = if ($reply.Code -eq $expected) { 'PASS' } else { 'FAIL' }
    Write-Result "$status - $label HTTP $($reply.Code) (expected $expected)"
    return $reply
}


function Invoke-Step([string]$label, [string]$path, [string]$method, [hashtable]$session, $payload) {
    $body = if ($null -ne $payload) { ConvertTo-Json -InputObject $payload -Depth 12 -Compress }
    $answer = Invoke-HumRah $path $method $session.Headers $body
    if ($answer.Code -lt 200 -or $answer.Code -ge 300) {
        $script:failedStep = $label
        Write-Result "FAIL - $label HTTP $($answer.Code)"
        throw 'Workflow step failed'
    }
    Write-Result "PASS - $label HTTP $($answer.Code)"
    return $answer.Data
}
function Confirm-Step([bool]$condition, [string]$label) {
    if (!$condition) { $script:failedStep = $label; Write-Result "FAIL - $label"; throw 'Read-back failed' }
    Write-Result "PASS - $label"
}


function Add-DemoVehicle([hashtable]$session) {
    Add-Type -AssemblyName System.Net.Http
    Add-Type -AssemblyName System.Drawing
    $client = [Net.Http.HttpClient]::new()
    $client.Timeout = [TimeSpan]::FromSeconds(30)
    $client.DefaultRequestHeaders.Authorization = [Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer', ($session.Headers.Authorization -split ' ',2)[1])
    $form = [Net.Http.MultipartFormDataContent]::new()
    $stamp = [DateTime]::UtcNow.ToString('yyMMddHHmmss')
    $fields = @{
        CnicNumber = "DEMO-$stamp"; LicenseNumber = "DEMO-$stamp"
        LicenseExpiryDate = [DateTime]::UtcNow.AddYears(1).ToString('yyyy-MM-dd')
        Make = 'HumRah Demo'; Model = 'Test Vehicle'; ModelYear = '2022'; Color = 'White'
        RegistrationNumber = "DEMO-$stamp"; RegistrationAuthority = 'Punjab'; PassengerCapacity = '4'
    }
    foreach ($name in $fields.Keys) { $form.Add([Net.Http.StringContent]::new($fields[$name]), $name) }
    try {
        foreach ($name in @('CnicFront','CnicBack','IdentityPhoto','DrivingLicenseImage','VehicleRegistrationDocument','VehicleFrontPhoto','VehicleRearPhoto','VehicleSidePhoto')) {
            $bitmap = [Drawing.Bitmap]::new(640, 360)
            $canvas = [Drawing.Graphics]::FromImage($bitmap)
            $stream = [IO.MemoryStream]::new()
            try {
                $canvas.Clear([Drawing.Color]::WhiteSmoke)
                $canvas.DrawString('HUMRAH DEMO ONLY', [Drawing.SystemFonts]::DefaultFont, [Drawing.Brushes]::Black, 24, 24)
                $canvas.DrawString("SYNTHETIC FIXTURE - $name", [Drawing.SystemFonts]::DefaultFont, [Drawing.Brushes]::Black, 24, 56)
                $bitmap.Save($stream, [Drawing.Imaging.ImageFormat]::Png)
                $image = [Net.Http.ByteArrayContent]::new($stream.ToArray())
                $image.Headers.ContentType = [Net.Http.Headers.MediaTypeHeaderValue]::new('image/png')
                $form.Add($image, $name, "humrah-demo-$name.png")
            } finally { $canvas.Dispose(); $bitmap.Dispose(); $stream.Dispose() }
        }
        $reply = $client.PostAsync("$base/api/driver-verification/submit", $form).GetAwaiter().GetResult()
        try {
            if (!$reply.IsSuccessStatusCode) {
                Write-Result "BLOCKED - Demo verification submission HTTP $([int]$reply.StatusCode)"
                return $null
            }
            $data = $reply.Content.ReadAsStringAsync().GetAwaiter().GetResult() | ConvertFrom-Json
            Write-Result "PASS - Demo verification submission HTTP $([int]$reply.StatusCode)"
            return $data
        } finally { $reply.Dispose() }
    } finally { $form.Dispose(); $client.Dispose() }
}

try {
    $driver = Connect-HumRah 'Driver'
    $rider = Connect-HumRah 'Rider'
    if (!$driver -or !$rider -or $driver.UserId -eq $rider.UserId) { throw 'Distinct test logins are required' }
    $vehicles = Invoke-Step 'Driver vehicles' '/api/driver/vehicles' GET $driver
    $vehicle = @($vehicles | Where-Object { $_.isVerified -eq $true -and $_.passengerCapacity -gt 0 } | Select-Object -First 1)
    if (!$vehicle.Count) {
        $demo = Add-DemoVehicle $driver
        if (!$demo -or !$demo.vehicleId) { return }
        $vehicle = @(Invoke-Step 'Demo vehicle read-back' "/api/driver/vehicles/$($demo.vehicleId)" GET $driver)
        Confirm-Step ($vehicle[0].vehicleId -eq $demo.vehicleId -and $vehicle[0].isVerified -and $vehicle[0].passengerCapacity -eq 4) 'Synthetic demo vehicle is verified with four passenger seats'
        $verification = Invoke-Step 'Demo driver status read-back' '/api/driver-verification/status' GET $driver
        Confirm-Step ($verification.driverVerified -eq $true) 'Demo Driver verification persisted'
        $null = Invoke-Step 'Driver documents after demo setup' '/api/driver/documents' GET $driver
    }

    $origin = @{ latitude = 33.5958; longitude = 73.0551 }
    $destination = @{ latitude = 33.6938; longitude = 73.0652 }
    $preview = Invoke-Step 'Route preview' '/api/routing/preview' POST $driver @{
        origin = $origin; destination = $destination; stopovers = @(); routePreference = 'fastest'; includeAlternatives = $false
    }
    $routeId = $preview.selectedRouteId
    Confirm-Step ([bool]$routeId) 'Route preview returned a route ID'

    $departure = [DateTime]::UtcNow.AddMinutes(2)
    $pickup = @{ name = 'Rawalpindi Saddar'; point = $origin }
    $dropoff = @{ name = 'Islamabad Blue Area'; point = $destination }
    $published = Invoke-Step 'Publish isolated test ride' '/api/driver/rides' POST $driver @{
        vehicleId = $vehicle[0].vehicleId; origin = $pickup; destination = $dropoff; stopovers = @();
        selectedRouteId = $routeId; departureAt = $departure.ToString('o'); seatNumbers = @(1);
        journeyCost = 1000; luggageCapacity = 0
    }
    $rideId = [int]$published.rideId
    Confirm-Step ($rideId -gt 0) 'Published ride ID returned'
    Write-Result "Fixture ride ID $rideId"
    $ridePath = "/api/driver/rides/$rideId"
    $ownerRide = Invoke-Step 'Published ride read-back' $ridePath GET $driver
    Confirm-Step ($ownerRide.rideId -eq $rideId) 'Driver retrieved the same ride'
    $null = Read-HumRah 'Rider denied driver ride details' $ridePath $rider 404
    $matches = Invoke-Step 'Rider matching search' '/api/rider/rides/search' POST $rider @{
        pickup = $origin; dropoff = $destination; departureFrom = $departure.AddMinutes(-2).ToString('o');
        departureTo = $departure.AddMinutes(10).ToString('o'); seats = 1; luggageBags = 0
    }
    Confirm-Step ([bool]($matches | Where-Object { $_.rideId -eq $rideId })) 'Rider search contains the published ride'
    $requestRoute = "/api/rides/$rideId/requests"
    $join = @{ pickup = $pickup; dropoff = $dropoff; seats = 1; luggageBags = 0 }
    $request = Invoke-Step 'Rider join request' $requestRoute POST $rider $join
    $requestId = [int]$request.requestId
    Confirm-Step ($requestId -gt 0) 'Join request ID returned'
    Write-Result "Fixture request ID $requestId"
    $mine = "/api/rider/ride-history/$rideId/$requestId"
    $row = Invoke-Step 'Pending request read-back' $mine GET $rider
    Confirm-Step ($row.requestId -eq $requestId -and $null -eq $row.booking) 'Pending request has no assigned booking'
    $duplicate = Invoke-HumRah $requestRoute POST $rider.Headers ($join | ConvertTo-Json -Depth 8 -Compress)
    Confirm-Step ($duplicate.Code -eq 409 -or ($duplicate.Code -in @(200,201) -and $duplicate.Data.requestId -eq $requestId)) 'Duplicate join did not create a second request'
    $null = Read-HumRah 'Driver denied Rider booking route' $mine $driver 404

    $quotePath = "$requestRoute/$requestId/fare-quote"
    $fare = Invoke-Step 'Get server fare' $quotePath POST $rider
    $null = Invoke-Step 'Approve server fare' "$quotePath/approve" POST $rider @{
        routeId = $fare.routeId; rideVersion = $fare.rideVersion; amount = $fare.amount
    }
    $inbox = Invoke-Step 'Driver incoming requests' "/api/driver/ride-history/$rideId/requests" GET $driver
    Confirm-Step ([bool]($inbox | Where-Object { $_.requestId -eq $requestId -and $_.approvedFare -eq $fare.amount })) 'Driver sees the approved request and amount'
    $accepted = Invoke-Step 'Driver accepts request' "$requestRoute/$requestId/accept" POST $driver
    $bookingId = [int]$accepted.bookingId
    Confirm-Step ($bookingId -gt 0) 'Acceptance returned booking ID'
    Write-Result "Fixture booking ID $bookingId"
    $row = Invoke-Step 'Rider confirmed booking read-back' $mine GET $rider
    Confirm-Step ($row.booking.bookingId -eq $bookingId -and $row.booking.status -eq 'Confirmed' -and $row.booking.lockedFare -eq $fare.amount -and ($row.booking.seatNumbers -join ',') -eq '1') 'Confirmed booking ID, locked fare and exact seat match'
    $inbox = Invoke-Step 'Driver accepted booking read-back' "/api/driver/ride-history/$rideId/requests" GET $driver
    Confirm-Step ([bool]($inbox | Where-Object { $_.booking.bookingId -eq $bookingId -and $_.booking.lockedFare -eq $fare.amount -and ($_.booking.seatNumbers -join ',') -eq '1' })) 'Driver sees the same booking, fare and seat'
    $full = Invoke-Step 'Rider search after full allocation' '/api/rider/rides/search' POST $rider @{
        pickup = $origin; dropoff = $destination; departureFrom = $departure.AddMinutes(-2).ToString('o');
        departureTo = $departure.AddMinutes(10).ToString('o'); seats = 1; luggageBags = 0
    }
    Confirm-Step (!$($full | Where-Object { $_.rideId -eq $rideId })) 'Full ride is no longer offered for that seat'

    $remaining = [int][Math]::Ceiling(($departure - [DateTime]::UtcNow).TotalSeconds)
    if ($remaining -gt 0) { Write-Result 'Waiting for the persisted departure time'; Start-Sleep -Seconds ($remaining + 2) }
    $null = Invoke-Step 'Start journey' "$ridePath/start" POST $driver
    $row = Invoke-Step 'Rider sees journey start' $mine GET $rider
    Confirm-Step ($row.rideStatus -eq 'InProgress') 'Journey is InProgress'
    $null = Invoke-Step 'Submit approved synthetic GPS sample' "/api/rides/$rideId/location" POST $driver @{
        latitude = $origin.latitude; longitude = $origin.longitude; accuracyMeters = 10; capturedAt = [DateTime]::UtcNow.ToString('o')
    }
    $gps = Invoke-Step 'Rider booking tracking' "/api/bookings/$bookingId/tracking" GET $rider
    Confirm-Step ($gps.location.latitude -eq $origin.latitude -and $gps.location.longitude -eq $origin.longitude) 'Tracking returned the submitted location'
    $eta = Invoke-Step 'Rider ETA' "/api/bookings/$bookingId/eta" GET $rider
    if ($null -ne $eta.nextStopSeconds) { Write-Result 'PASS - ETA returned a numeric next-stop duration' }
    else { Write-Result 'BLOCKED - ETA endpoint responded without a next-stop duration' }

    foreach ($step in @(@{ Action='arrive'; Status='PickupArrived' }, @{ Action='board'; Status='Onboard' }, @{ Action='dropoff'; Status='Completed' })) {
        $null = Invoke-Step "Driver $($step.Action)" "$ridePath/bookings/$bookingId/$($step.Action)" POST $driver
        $row = Invoke-Step "Rider read-back after $($step.Action)" $mine GET $rider
        Confirm-Step ($row.booking.status -eq $step.Status -and $row.rideStatus -eq 'InProgress') "Booking is $($step.Status) while ride stays InProgress"
    }
    $null = Invoke-Step 'Complete journey' "$ridePath/complete" POST $driver
    $driverHistory = Invoke-Step 'Driver final history' '/api/driver/ride-history' GET $driver
    $riderHistory = Invoke-Step 'Rider final history' '/api/rider/ride-history' GET $rider
    Confirm-Step ([bool]($driverHistory | Where-Object { $_.rideShareId -eq $rideId -and $_.rideStatus -eq 'Completed' -and $_.completedAt })) 'Driver history persisted completion time'
    Confirm-Step ([bool]($riderHistory | Where-Object { $_.requestId -eq $requestId -and $_.rideStatus -eq 'Completed' -and $_.booking.bookingId -eq $bookingId -and $_.booking.status -eq 'Completed' -and $_.booking.pickupTime -and $_.booking.dropoffTime -and $_.booking.lockedFare -eq $fare.amount -and $null -ne $_.booking.finalFare -and $_.booking.finalFare -le $fare.amount })) 'Rider history persisted lifecycle times and fare within commitment'
    Write-Result 'PASS - Authorized Driver-Rider IIS workflow completed'
} catch {
    if (!$script:failedStep) { Write-Result "FAIL - Runner stopped at line $($_.InvocationInfo.ScriptLineNumber), exception $($_.Exception.GetType().Name)" }
} finally {
    if ($driver) { $driver.Headers.Clear() }
    if ($rider) { $rider.Headers.Clear() }
    Write-Result 'Workflow checks finished'
}
