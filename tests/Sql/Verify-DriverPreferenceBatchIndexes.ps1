param([switch]$RequirePresent)
$ErrorActionPreference='Stop'
# Connection sirf caller ki verified provisioning/test session se aati hai.
if(!$db -or $db.Database -ne 'fyp_Humrah_Test'){throw 'Verified test connection required.'}
$specs=@(
@{Table='Preference';Name='UX_Preference_Code';Keys='PreferenceCode';Filter=@('([PreferenceCode] IS NOT NULL)')},
@{Table='RideSeat';Name='UX_RideSeat_Ride_SeatNumber';Keys='RideShareId,SeatNumber';Filter=@('([RideShareId] IS NOT NULL AND [SeatNumber] IS NOT NULL)')},
@{Table='RideBooking';Name='UX_RideBooking_Request';Keys='RequestId';Filter=@('([RequestId] IS NOT NULL)')},
@{Table='RideRequest';Name='UX_RideRequest_Active_Ride_Rider';Keys='RideShareId,RiderUserId';Filter=@("([RideShareId] IS NOT NULL AND [RiderUserId] IS NOT NULL AND ([RequestStatus] IN ('Pending', 'Accepted')))","([RideShareId] IS NOT NULL AND [RiderUserId] IS NOT NULL AND [RequestStatus] IN ('Pending', 'Accepted'))","([RideShareId] IS NOT NULL AND [RiderUserId] IS NOT NULL AND ([RequestStatus]='Accepted' OR [RequestStatus]='Pending'))","([RideShareId] IS NOT NULL AND [RiderUserId] IS NOT NULL AND ([RequestStatus]='Pending' OR [RequestStatus]='Accepted'))")},
@{Table='GroupMembers';Name='UX_GroupMembers_Group_User';Keys='GroupId,UserId';Filter=@('([GroupId] IS NOT NULL AND [UserId] IS NOT NULL)')},
@{Table='GroupInvitation';Name='UX_GroupInvitation_Pending';Keys='GroupId,ReceiverUserId';Filter=@("([GroupId] IS NOT NULL AND [ReceiverUserId] IS NOT NULL AND [InvitationStatus]='Pending')")},
@{Table='GroupRouteStop';Name='UX_GroupRouteStop_Route_Order';Keys='GroupRouteId,StopOrder';Filter=@('([GroupRouteId] IS NOT NULL AND [StopOrder] IS NOT NULL)')}
)
$q=$db.CreateCommand()
$q.CommandText="SELECT i.object_id,i.index_id,OBJECT_NAME(i.object_id) TableName,i.name,i.type,i.is_unique,i.is_disabled,i.is_hypothetical,i.filter_definition,k.key_ordinal,k.is_descending_key,c.name ColumnName FROM sys.indexes i JOIN sys.index_columns k ON k.object_id=i.object_id AND k.index_id=i.index_id JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id WHERE OBJECT_NAME(i.object_id) IN ('Preference','RideSeat','RideBooking','RideRequest','GroupMembers','GroupInvitation','GroupRouteStop') AND k.key_ordinal>0 ORDER BY i.object_id,i.index_id,k.key_ordinal"
$r=$q.ExecuteReader();$table=[Data.DataTable]::new();$table.Load($r)
foreach($s in $specs){
$matches=@()
foreach($group in @($table|Where-Object TableName -eq $s.Table|Group-Object index_id)){
$keys=@($group.Group|Sort-Object key_ordinal)
$named=$keys[0].name -eq $s.Name
$signature=($keys.ColumnName -join ',')
$sameKeys=$signature -eq $s.Keys
if(!$named -and !$sameKeys){continue}
$directions=@($keys|Where-Object is_descending_key).Count -eq 0
$ordinals=($keys.key_ordinal -join ',') -eq ((1..$keys.Count)-join ',')
$valid=$sameKeys -and $directions -and $ordinals -and $keys[0].type -eq 2 -and $keys[0].is_unique -and !$keys[0].is_disabled -and !$keys[0].is_hypothetical
# Whitespace sirf formatting hai; parentheses aur literal case retain rehte hain.
$filter=[regex]::Replace([string]$keys[0].filter_definition,'\s+','')
$allowed=@($s.Filter|ForEach-Object {[regex]::Replace($_,'\s+','')})
$valid=$valid -and $filter -cin $allowed
if(!$valid){throw "Ambiguous or conflicting index on $($s.Table): $($keys[0].name)"}
$matches+=$keys[0].name
}
if($RequirePresent -and !$matches.Count){throw "Expected key missing: $($s.Name)"}
[pscustomobject]@{Expected=$s.Name;Matched=($matches -join ',');Status=$(if($matches.Count){'Verified'}else{'Absent'})}
}

