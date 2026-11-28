# Built-in ClientWebSocket se SignalR JSON protocol exercise karna.
function WriteHubFrame($Socket,[string]$Json){
    $bytes=[Text.Encoding]::UTF8.GetBytes($Json+[char]30)
    $timeout=[Threading.CancellationTokenSource]::new(3000)
    try{$Socket.SendAsync([ArraySegment[byte]]::new($bytes),[Net.WebSockets.WebSocketMessageType]::Text,$true,$timeout.Token).GetAwaiter().GetResult()}
    finally{$timeout.Dispose()}
}
function ReadHubFrame($Socket,[int]$Milliseconds){
    $timeout=[Threading.CancellationTokenSource]::new($Milliseconds)
    $buffer=[byte[]]::new(16384)
    $stream=[IO.MemoryStream]::new()
    try{
        do{
            $result=$Socket.ReceiveAsync([ArraySegment[byte]]::new($buffer),$timeout.Token).GetAwaiter().GetResult()
            if($result.MessageType -eq [Net.WebSockets.WebSocketMessageType]::Close){return}
            $stream.Write($buffer,0,$result.Count)
        }until($result.EndOfMessage)
        foreach($frame in ([Text.Encoding]::UTF8.GetString($stream.ToArray()) -split [char]30)){
            if($frame){$frame|ConvertFrom-Json}
        }
    }finally{$stream.Dispose();$timeout.Dispose()}
}
function ConnectHub($Token){
    $null=Assert-TestListener
    $socket=[Net.WebSockets.ClientWebSocket]::new()
    $timeout=[Threading.CancellationTokenSource]::new(4000)
    try{
        $socket.Options.SetRequestHeader('Authorization',"Bearer $Token")
        $null=$socket.ConnectAsync([uri]'ws://127.0.0.1:5285/hubs/humrah',$timeout.Token).GetAwaiter().GetResult()
        $null=WriteHubFrame $socket '{"protocol":"json","version":1}'
        $init=@(ReadHubFrame $socket 3000)
        if($init.Count -eq 0 -or $init[0].error){throw 'SignalR handshake failed.'}
        return $socket
    }catch{$socket.Dispose();throw}finally{$timeout.Dispose()}
}
function FindHint($Socket,$Resource){
    try{
        for($i=0;$i -lt 4;$i++){
            if(@(ReadHubFrame $Socket 1800|Where-Object {$_.target -eq 'RealtimeChanged' -and $_.arguments[0].resource -eq $Resource}).Count){return $true}
        }
    }catch [OperationCanceledException]{}
    return $false
}
$devices=@()
try{
    foreach($token in $rt,$rt,$waiting.token){$devices+=ConnectHub $token}
    Check 'Three authenticated SignalR connections' 3 $devices.Count
    $null=WriteHubFrame $devices[0] '{"type":1,"target":"RequestSync","arguments":[]}'
    Check 'RequestSync delivers All hint' $true (FindHint $devices[0] 'All')
    $null=WriteHubFrame $devices[0] '{"type":1,"target":"SyncMyDevices","arguments":[]}'
    Check 'Second device receives same account hint' $true (FindHint $devices[1] 'All')
    $sent=Api POST $chat @{clientMessageId=[Guid]::NewGuid().ToString();messageText='Synthetic SignalR commit check'} $dt
    $saved=Read-RegistrationSql "SELECT (SELECT COUNT(*) FROM dbo.RideMessage WHERE MessageId=@id AND RecipientUserId=@u) AS MessageRows,(SELECT COUNT(*) FROM dbo.Notification WHERE DedupKey=@key AND UserId=@u) AS Notices" @{id=$sent.Data.messageId;u=$r.id;key=('message:'+$sent.Data.messageId)}
    Check 'Message and its notification committed before live refresh' 200 $sent.Status ($saved.MessageRows -eq 1 -and $saved.Notices -eq 1)
    Check 'Both rider devices receive message refresh hint' $true ((FindHint $devices[0] 'Messages') -and (FindHint $devices[1] 'Messages'))
    Check 'Unrelated account receives no private message hint' $false (FindHint $devices[2] 'Messages')
    $devices[0].Dispose()
    $devices[0]=ConnectHub $rt
    $null=WriteHubFrame $devices[0] '{"type":1,"target":"RequestSync","arguments":[]}'
    Check 'Reconnect restores authenticated sync' $true (FindHint $devices[0] 'All')
}catch{Check 'SignalR protocol completes' 'No exception' $_.Exception.GetType().Name}
finally{foreach($device in $devices){$device.Dispose()}}

