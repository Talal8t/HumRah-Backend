using System.Data;
using fyp_Humrah.Data;
using fyp_Humrah.Models;
using fyp_Humrah.DTOs.Groups;
using fyp_Humrah.DTOs.Notifications;
using fyp_Humrah.Services.Common.Notifications;
using fyp_Humrah.Services.Common.RealTime;
using fyp_Humrah.Services.RideManagement.DriverRide;
using HumRah.Routing;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Services.Groups;

public class GroupService : IGroupService
{
    private readonly customDbContext _db;
    private readonly TimeProvider _clock;
    private DateTime Now => _clock.GetUtcNow().UtcDateTime;
    private readonly IRoutingService _routing;
    private readonly IRealtimeService _realtime;
    private readonly ILogger<GroupService> _logger;
    private readonly INotificationService _notifications;

    public GroupService(customDbContext db, IRoutingService routing,
        IRealtimeService realtime, ILogger<GroupService> logger,
        INotificationService notifications, TimeProvider? clock = null)
    {
        _db = db;
        _clock = clock ?? TimeProvider.System;
        _routing = routing;
        _realtime = realtime;
        _logger = logger;
        _notifications = notifications;
    }

    // Transaction: group aur creator membership dono save honge,
    // warna dono rollback honge. Adhoora group nahi banana.
    public async Task<GroupDto> CreateAsync(int userId,
        CreateGroupDto input)
    {
        ValidateName(input);
        using var tx = await _db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireResourcesAsync(_db,
            [(fyp_Humrah.Infrastructure.HumrahWriteCoordinator.ResourceKind.User, userId)]);
        var group = new RideGroup
        {
            CreatedByUserId = userId,
            GroupName = input.GroupName.Trim(),
            Description = input.Description?.Trim(),
            IsActive = true,
            CreatedAt = Now
        };
        _db.Set<RideGroup>().Add(group);
        await _db.SaveChangesAsync();
        _db.Set<GroupMember>().Add(new GroupMember
        {
            GroupId = group.GroupId,
            UserId = userId,
            MembershipStatus = "Active",
            JoinedAt = Now
        });
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        await HintAsync(userId, "Groups");
        return await GetAsync(userId, group.GroupId);
    }

    public async Task<List<GroupDto>> GetMineAsync(int userId)
    {
        using var tx = await _db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable);
        // Yeh list sirf read karti hai. Serializable transaction consistent membership dikhati hai.
        var groups = await _db.Set<RideGroup>().AsNoTracking()
            .Where(g => g.IsActive == true &&
                _db.Set<GroupMember>().Any(m =>
                    m.GroupId == g.GroupId && m.UserId == userId &&
                    m.MembershipStatus == "Active"))
            .OrderBy(g => g.GroupName).ToListAsync();
        var result = new List<GroupDto>();
        foreach (var group in groups)
            result.Add(await MapGroupAsync(group, userId));
        await tx.CommitAsync();
        return result;
    }

    public async Task<GroupDto> GetAsync(int userId, int groupId)
    {
        using var tx = await _db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireGroupAsync(_db, groupId);
        var group = await LockGroupAsync(groupId);
        await RequireMemberAsync(group, userId);
        var result = await MapGroupAsync(group, userId);
        await tx.CommitAsync();
        return result;
    }

    public async Task<GroupDto> UpdateAsync(int userId, int groupId,
        CreateGroupDto input)
    {
        ValidateName(input);
        using var tx = await _db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireGroupAsync(_db, groupId);
        var group = await LockGroupAsync(groupId);
        await RequireOwnerAsync(group, userId);
        group.GroupName = input.GroupName.Trim();
        group.Description = input.Description?.Trim();
        await _db.SaveChangesAsync();
        var users = await ActiveUsersAsync(groupId);
        await tx.CommitAsync();
        await HintManyAsync(users, "Groups");
        return await GetAsync(userId, groupId);
    }

    public Task LeaveAsync(int userId, int groupId)
    {
        return EndMembershipAsync(userId, groupId, userId, false);
    }

    public Task RemoveAsync(int userId, int groupId, int memberUserId)
    {
        return EndMembershipAsync(userId, groupId, memberUserId, true);
    }

    private async Task EndMembershipAsync(int userId, int groupId,
        int targetUserId, bool remove)
    {
        using var tx = await _db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireGroupAsync(_db, groupId);
        var group = await LockGroupAsync(groupId);
        if (remove) await RequireOwnerAsync(group, userId);
        else await RequireMemberAsync(group, userId);
        if (group.CreatedByUserId == targetUserId)
            throw new RideOperationException(409,
                "Group creator cannot leave or be removed.");
        var member = await _db.Set<GroupMember>()
            .SingleOrDefaultAsync(m => m.GroupId == groupId &&
                m.UserId == targetUserId);
        if (member == null || member.MembershipStatus != "Active")
            throw new RideOperationException(404, "Member not found.");
        member.MembershipStatus = remove ? "Removed" : "Left";
        // Existing confirmed bookings cancel nahi karni.
        // Future access aur pending acceptance membership recheck karegi.
        if (remove)
            await NotifyAsync(targetUserId,
                $"group-removed:{member.GroupMemberId}:{member.JoinedAt?.Ticks ?? 0}",
                "GroupMemberRemoved", "Group membership changed",
                "Open your groups to see your current memberships.");
        await _db.SaveChangesAsync();
        var users = await ActiveUsersAsync(groupId);
        users.Add(targetUserId);
        await tx.CommitAsync();
        await HintManyAsync(users, "Groups");
    }

    public async Task DeactivateAsync(int userId, int groupId)
    {
        using var tx = await _db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireGroupAsync(_db, groupId);
        var group = await LockGroupAsync(groupId);
        await RequireOwnerAsync(group, userId);
        // Koi scheduled ya in-progress group ride orphan nahi hogi.
        if (await _db.Set<RideShare>().AnyAsync(r =>
            r.GroupId == groupId && (r.RideStatus == "Scheduled" ||
                                     r.RideStatus == "InProgress")))
            throw new RideOperationException(409,
                "Finish or cancel outstanding group rides first.");
        var users = await ActiveUsersAsync(groupId);
        var pending = await _db.Set<GroupInvitation>().Where(i =>
            i.GroupId == groupId && i.InvitationStatus == "Pending")
            .ToListAsync();
        foreach (var invite in pending)
        {
            invite.InvitationStatus = "Cancelled";
            if (invite.ReceiverUserId.HasValue)
                users.Add(invite.ReceiverUserId.Value);
        }
        group.IsActive = false;
        // Historical members, routes aur schedules retain karne hain.
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        await HintManyAsync(users, "Groups");
    }

    // Group lock: invitations aur membership mein race prevent karta hai.
    private async Task<RideGroup> LockGroupAsync(int groupId)
    {
        var group = await _db.Set<RideGroup>().FromSqlInterpolated($@"
            SELECT * FROM dbo.RideGroup WITH (UPDLOCK,HOLDLOCK)
            WHERE GroupId = {groupId}").SingleOrDefaultAsync();
        return group ?? throw new RideOperationException(404,
            "Group not found.");
    }

    private async Task RequireMemberAsync(RideGroup group, int userId)
    {
        if (group.IsActive != true ||
            !await _db.Set<GroupMember>().AnyAsync(m =>
                m.GroupId == group.GroupId && m.UserId == userId &&
                m.MembershipStatus == "Active"))
            throw new RideOperationException(404, "Group not found.");
    }

    private async Task RequireOwnerAsync(RideGroup group, int userId)
    {
        await RequireMemberAsync(group, userId);
        if (group.CreatedByUserId != userId)
            throw new RideOperationException(403, "Creator only.");
    }

    private Task<List<int>> ActiveUsersAsync(int groupId)
    {
        return _db.Set<GroupMember>().Where(m => m.GroupId == groupId &&
            m.UserId.HasValue && m.MembershipStatus == "Active")
            .Select(m => m.UserId!.Value).Distinct().ToListAsync();
    }

    private async Task<GroupDto> MapGroupAsync(RideGroup g, int userId)
    {
        // Existing authorized group mapping mein active users ke names bhi lo.
        var memberIds = await ActiveUsersAsync(g.GroupId);
        var members = await _db.Set<User>().AsNoTracking()
            .Where(u => memberIds.Contains(u.UserId))
            .OrderBy(u => u.FullName).ThenBy(u => u.UserId)
            .Select(u => new GroupMemberDto
            {
                UserId = u.UserId,
                FullName = u.FullName
            }).ToListAsync();
        return new GroupDto
        {
            GroupId = g.GroupId,
            CreatorUserId = g.CreatedByUserId ?? 0,
            GroupName = g.GroupName ?? "",
            Description = g.Description,
            IsActive = g.IsActive == true,
            CanManage = g.CreatedByUserId == userId,
            MemberUserIds = memberIds,
            Members = members
        };
    }

    private static void ValidateName(CreateGroupDto input)
    {
        if (string.IsNullOrWhiteSpace(input.GroupName) ||
            input.GroupName.Trim().Length > 100 ||
            (input.Description?.Length ?? 0) > 500)
            throw new RideOperationException(400, "Invalid group details.");
    }

    // SignalR hint failure se committed SQL operation fail nahi hoti.
    private async Task HintAsync(int userId, string resource)
    {
        try { await _realtime.UserChangedAsync(userId, resource); }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Group refresh hint failed.");
        }
    }

    private async Task HintManyAsync(List<int> users, string resource)
    {
        foreach (int id in users.Distinct())
            await HintAsync(id, resource);
    }
    public async Task<GroupInvitationDto> InviteAsync(int userId,
        int groupId, GroupInviteDto input)
    {
        if (input.ReceiverUserId <= 0 || input.ReceiverUserId == userId)
            throw new RideOperationException(400, "Invalid recipient.");
        using var tx = await _db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireGroupAsync(_db, groupId);
        var group = await LockGroupAsync(groupId);
        await RequireOwnerAsync(group, userId);
        int receiver = input.ReceiverUserId;
        if (!await _db.Set<User>().AnyAsync(u => u.UserId == receiver))
            throw new RideOperationException(404, "Recipient not found.");
        if (await _db.Set<GroupMember>().AnyAsync(m =>
            m.GroupId == groupId && m.UserId == receiver &&
            m.MembershipStatus == "Active"))
            throw new RideOperationException(409, "Already a member.");
        var now = Now;
        var pending = await _db.Set<GroupInvitation>().Where(i =>
            i.GroupId == groupId && i.ReceiverUserId == receiver &&
            i.InvitationStatus == "Pending").ToListAsync();
        foreach (var old in pending)
        {
            if (old.ExpiresAt > now)
                throw new RideOperationException(409, "Invite already sent.");
            old.InvitationStatus = "Expired";
        }
        // Filtered unique index ke liye purani pending invite pehle expire karna.
        if (pending.Count > 0)
            await _db.SaveChangesAsync();
        var invitation = new GroupInvitation
        {
            GroupId = groupId,
            SenderUserId = userId,
            ReceiverUserId = receiver,
            InvitationStatus = "Pending",
            SentAt = now,
            ExpiresAt = now.AddDays(7)
        };
        _db.Set<GroupInvitation>().Add(invitation);
        await _db.SaveChangesAsync();
        // Lecture 52: yahan persistent GroupInvitation notification
        // same transaction mein save karni hai (see integration section).
        await NotifyAsync(receiver, $"group-invite:{invitation.InvitationId}:{receiver}",
            "GroupInvitation", "Group invitation",
            $"You were invited to {group.GroupName}. Open your invitations for details.");
        await _db.SaveChangesAsync();
        var result = await MapInvitationAsync(invitation, group.GroupName);
        await tx.CommitAsync();
        await HintAsync(receiver, "GroupInvitations");
        return result;
    }

    public async Task<List<GroupInvitationDto>> GetInvitationsAsync(
        int userId)
    {
        var rows = await _db.Set<GroupInvitation>().AsNoTracking()
            .Where(i => i.ReceiverUserId == userId ||
                        i.SenderUserId == userId)
            .OrderByDescending(i => i.InvitationId)
            .Select(i => new
            {
                Invitation = i,
                GroupName = i.Group == null ? null : i.Group.GroupName,
                SenderName = i.SenderUser == null ? null : i.SenderUser.FullName,
                ReceiverName = i.ReceiverUser == null ? null : i.ReceiverUser.FullName
            }).ToListAsync();
        // Sirf authenticated sender/receiver ki invitations ke display names.
        return rows.Select(i => MapInvitation(i.Invitation, i.GroupName,
            i.SenderName, i.ReceiverName)).ToList();
    }

    public async Task<GroupInvitationDto> RespondAsync(int userId,
        int invitationId, bool accept)
    {
        // Pehle group ID locate karna; transaction ke andar recheck.
        var reference = await _db.Set<GroupInvitation>().AsNoTracking()
            .Where(i => i.InvitationId == invitationId &&
                        i.ReceiverUserId == userId)
            .Select(i => new { i.GroupId }).SingleOrDefaultAsync();
        if (reference?.GroupId == null)
            throw new RideOperationException(404, "Invitation not found.");
        using var tx = await _db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireGroupAsync(_db, reference.GroupId.Value);
        var group = await LockGroupAsync(reference.GroupId.Value);
        var invite = await _db.Set<GroupInvitation>().SingleAsync(i =>
            i.InvitationId == invitationId && i.ReceiverUserId == userId &&
            i.GroupId == group.GroupId);
        string next = accept ? "Accepted" : "Rejected";
        // Idempotency: same response dobara aaye toh naya member nahi.
        if (invite.InvitationStatus == next)
        {
            var existing = await MapInvitationAsync(invite, group.GroupName);
            await tx.CommitAsync();
            return existing;
        }
        if (group.IsActive != true || invite.InvitationStatus != "Pending" ||
            !invite.ExpiresAt.HasValue || invite.ExpiresAt <= Now)
            throw new RideOperationException(409, "Invitation is not active.");
        if (accept)
        {
            var member = await _db.Set<GroupMember>().SingleOrDefaultAsync(m =>
                m.GroupId == group.GroupId && m.UserId == userId);
            if (member == null)
            {
                member = new GroupMember
                {
                    GroupId = group.GroupId,
                    UserId = userId
                };
                _db.Set<GroupMember>().Add(member);
            }
            member.MembershipStatus = "Active";
            member.JoinedAt = Now;
        }
        invite.InvitationStatus = next;
        await _db.SaveChangesAsync();
        // Lecture 52: sender ko response notification persist karni hai.
        if (invite.SenderUserId is int senderId)
        {
            await NotifyAsync(senderId, $"group-invite-response:{invite.InvitationId}:{senderId}",
                "GroupInvitationResponse", "Group invitation updated",
                $"An invitation to {group.GroupName} was {next.ToLowerInvariant()}.");
            await _db.SaveChangesAsync();
        }
        var users = await ActiveUsersAsync(group.GroupId);
        users.Add(userId);
        if (invite.SenderUserId.HasValue) users.Add(invite.SenderUserId.Value);
        var result = await MapInvitationAsync(invite, group.GroupName);
        await tx.CommitAsync();
        await HintManyAsync(users, "Groups");
        await HintManyAsync(users, "GroupInvitations");
        return result;
    }

    // Single write response ke liye sender ka naam hasil karo.
    private async Task<GroupInvitationDto> MapInvitationAsync(
        GroupInvitation invitation, string? groupName)
    {
        string? senderName = null;
        if (invitation.SenderUserId is int senderId)
        {
            senderName = await _db.Set<User>().AsNoTracking()
                .Where(u => u.UserId == senderId)
                .Select(u => u.FullName).SingleOrDefaultAsync();
        }
        var receiverName = await _db.Set<User>().AsNoTracking()
            .Where(u => u.UserId == invitation.ReceiverUserId)
            .Select(u => u.FullName).SingleOrDefaultAsync();
        return MapInvitation(invitation, groupName, senderName, receiverName);
    }

    private GroupInvitationDto MapInvitation(GroupInvitation i,
        string? groupName, string? senderName, string? receiverName)
    {
        string status = i.InvitationStatus ?? "";
        if (status == "Pending" && (!i.ExpiresAt.HasValue ||
                                    i.ExpiresAt <= Now))
            status = "Expired";
        return new GroupInvitationDto
        {
            InvitationId = i.InvitationId,
            GroupId = i.GroupId ?? 0,
            SenderUserId = i.SenderUserId ?? 0,
            ReceiverUserId = i.ReceiverUserId ?? 0,
            GroupName = groupName,
            SenderName = senderName,
            ReceiverName = receiverName,
            Status = status,
            ExpiresAt = i.ExpiresAt.HasValue ?
                DateTime.SpecifyKind(i.ExpiresAt.Value, DateTimeKind.Utc) : null
        };
    }
    public async Task<GroupRouteDto> CreateRouteAsync(int userId,
        int groupId, CreateGroupRouteDto input, CancellationToken ct)
    {
        // Pehle permission check, phir OSRM call (SQL lock ke bahar).
        var groupView = await GetAsync(userId, groupId);
        if (!groupView.CanManage)
            throw new RideOperationException(403, "Creator only.");
        if (string.IsNullOrWhiteSpace(input.RouteName) ||
            string.IsNullOrWhiteSpace(input.Origin) ||
            string.IsNullOrWhiteSpace(input.Destination) ||
            input.RouteName.Trim().Length > 100 ||
            input.Origin.Trim().Length > 200 ||
            input.Destination.Trim().Length > 200 ||
            input.Stops == null || input.Stops.Count > 5 ||
            !ValidPoint(input.Pickup) || !ValidPoint(input.DropOff) ||
            input.Stops.Any(s => s == null || !ValidPoint(s.Location) ||
                string.IsNullOrWhiteSpace(s.LocationName) ||
                s.LocationName.Trim().Length > 200))
            throw new RideOperationException(400, "Invalid route template.");

        var routes = await _routing.GetRoutesAsync(new RouteRequestDto
        {
            Pickup = input.Pickup,
            Destination = input.DropOff,
            Stopovers = input.Stops.Select(s => s.Location).ToList(),
            IncludeAlternatives = false
        }, ct);
        if (routes.Routes.Count == 0 || routes.Routes[0].DistanceMeters <= 0)
            throw new RideOperationException(400, "No usable road route.");

        // OSRM ke baad ownership dobara check karni hai.
        using var tx = await _db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, ct);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireGroupAsync(_db, groupId);
        var group = await LockGroupAsync(groupId);
        await RequireOwnerAsync(group, userId);
        var route = new GroupRoute
        {
            GroupId = groupId,
            RouteName = input.RouteName.Trim(),
            Origin = input.Origin.Trim(),
            Destination = input.Destination.Trim(),
            OriginLatitude = (decimal)input.Pickup!.Latitude,
            OriginLongitude = (decimal)input.Pickup.Longitude,
            DestinationLatitude = (decimal)input.DropOff!.Latitude,
            DestinationLongitude = (decimal)input.DropOff.Longitude,
            IsActive = true
        };
        _db.Set<GroupRoute>().Add(route);
        await _db.SaveChangesAsync(ct);
        for (int i = 0; i < input.Stops.Count; i++)
        {
            var stop = input.Stops[i];
            _db.Set<GroupRouteStop>().Add(new GroupRouteStop
            {
                GroupRouteId = route.GroupRouteId,
                StopOrder = i + 1,
                LocationName = stop.LocationName.Trim(),
                Latitude = (decimal)stop.Location!.Latitude,
                Longitude = (decimal)stop.Location.Longitude
            });
        }
        await _db.SaveChangesAsync(ct);
        var result = await MapRouteAsync(route);
        var users = await ActiveUsersAsync(groupId);
        await tx.CommitAsync(ct);
        await HintManyAsync(users, "Groups");
        return result;
    }

    public async Task<List<GroupRouteDto>> GetRoutesAsync(int userId,
        int groupId)
    {
        using var tx = await _db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireGroupAsync(_db, groupId);
        var group = await LockGroupAsync(groupId);
        await RequireMemberAsync(group, userId);
        var routes = await _db.Set<GroupRoute>().AsNoTracking()
            .Where(r => r.GroupId == groupId && r.IsActive == true)
            .OrderBy(r => r.GroupRouteId).ToListAsync();
        var result = new List<GroupRouteDto>();
        foreach (var route in routes)
            result.Add(await MapRouteAsync(route));
        await tx.CommitAsync();
        return result;
    }

    private async Task<GroupRouteDto> MapRouteAsync(GroupRoute route)
    {
        var stops = await _db.Set<GroupRouteStop>().AsNoTracking()
            .Where(s => s.GroupRouteId == route.GroupRouteId)
            .OrderBy(s => s.StopOrder).ToListAsync();
        return new GroupRouteDto
        {
            GroupRouteId = route.GroupRouteId,
            GroupId = route.GroupId ?? 0,
            IsActive = route.IsActive == true,
            RouteName = route.RouteName ?? "",
            Origin = route.Origin ?? "",
            Destination = route.Destination ?? "",
            Pickup = Point(route.OriginLatitude, route.OriginLongitude),
            DropOff = Point(route.DestinationLatitude,
                            route.DestinationLongitude),
            Stops = stops.Select(s => new GroupStopDto
            {
                LocationName = s.LocationName ?? "",
                Location = Point(s.Latitude, s.Longitude)
            }).ToList()
        };
    }

    private static CoordinateDto? Point(decimal? lat, decimal? lon)
    {
        if (!lat.HasValue || !lon.HasValue) return null;
        return new CoordinateDto
        {
            Latitude = (double)lat.Value,
            Longitude = (double)lon.Value
        };
    }

    private static bool ValidPoint(CoordinateDto? p)
    {
        return p != null && double.IsFinite(p.Latitude) &&
            double.IsFinite(p.Longitude) && p.Latitude >= -90 &&
            p.Latitude <= 90 && p.Longitude >= -180 && p.Longitude <= 180;
    }

    public async Task<GroupScheduleDto> CreateScheduleAsync(int userId,
        int groupId, CreateGroupScheduleDto input)
    {
        // Bitmask: Monday 1, Tuesday 2, Wednesday 4, Thursday 8,
        // Friday 16, Saturday 32, Sunday 64. Mon-Fri = 31.
        DateOnly today = DateOnly.FromDateTime(Now.AddHours(5));
        if (input.DaysOfWeekMask < 1 || input.DaysOfWeekMask > 127 ||
            input.WindowStartTime > input.DepartureTime ||
            input.WindowEndTime < input.DepartureTime ||
            input.EffectiveFrom < today ||
            (input.EffectiveUntil.HasValue &&
             input.EffectiveUntil.Value < input.EffectiveFrom))
            throw new RideOperationException(400, "Invalid schedule.");
        // Is MVP mein overnight window support nahi; same-day PKT.
        using var tx = await _db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireGroupAsync(_db, groupId);
        var group = await LockGroupAsync(groupId);
        await RequireOwnerAsync(group, userId);
        if (!await _db.Set<GroupRoute>().AnyAsync(r =>
            r.GroupRouteId == input.GroupRouteId && r.GroupId == groupId &&
            r.IsActive == true))
            throw new RideOperationException(404, "Route not found.");
        var schedule = new GroupSchedule
        {
            GroupId = groupId,
            GroupRouteId = input.GroupRouteId,
            DaysOfWeekMask = (byte)input.DaysOfWeekMask,
            DepartureTime = input.DepartureTime,
            WindowStartTime = input.WindowStartTime,
            WindowEndTime = input.WindowEndTime,
            EffectiveFrom = input.EffectiveFrom,
            EffectiveUntil = input.EffectiveUntil,
            IsActive = true
        };
        _db.Set<GroupSchedule>().Add(schedule);
        await _db.SaveChangesAsync();
        var users = await ActiveUsersAsync(groupId);
        await NotifyScheduleAsync(users, userId, schedule.GroupScheduleId, "created");
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        await HintManyAsync(users, "Groups");
        return MapSchedule(schedule);
    }

    public async Task<List<GroupScheduleDto>> GetSchedulesAsync(int userId,
        int groupId)
    {
        using var tx = await _db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireGroupAsync(_db, groupId);
        var group = await LockGroupAsync(groupId);
        await RequireMemberAsync(group, userId);
        var rows = await _db.Set<GroupSchedule>().AsNoTracking()
            .Where(s => s.GroupId == groupId && s.IsActive == true &&
                _db.Set<GroupRoute>().Any(r => r.GroupId == groupId &&
                    r.GroupRouteId == s.GroupRouteId && r.IsActive == true))
            .OrderBy(s => s.GroupScheduleId).ToListAsync();
        var result = rows.Select(MapSchedule).ToList();
        await tx.CommitAsync();
        return result;
    }

    private GroupScheduleDto MapSchedule(GroupSchedule s)
    {
        return new GroupScheduleDto
        {
            GroupScheduleId = s.GroupScheduleId,
            IsActive = s.IsActive == true,
            NextDepartureUtc = NextScheduleDepartureUtc(s, Now),
            GroupId = s.GroupId ?? 0,
            GroupRouteId = s.GroupRouteId ?? 0,
            DaysOfWeekMask = s.DaysOfWeekMask ?? 0,
            DepartureTime = s.DepartureTime ?? default,
            WindowStartTime = s.WindowStartTime ?? default,
            WindowEndTime = s.WindowEndTime ?? default,
            EffectiveFrom = s.EffectiveFrom ?? default,
            EffectiveUntil = s.EffectiveUntil
        };
    }

    public async Task DeactivateRouteAsync(int userId, int groupId,
        int routeId)
    {
        using var tx = await _db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireGroupAsync(_db, groupId);
        var group = await LockGroupAsync(groupId);
        await RequireOwnerAsync(group, userId);
        var route = await _db.Set<GroupRoute>().SingleOrDefaultAsync(r =>
            r.GroupId == groupId && r.GroupRouteId == routeId);
        if (route == null)
            throw new RideOperationException(404, "Route not found.");
        route.IsActive = false;
        var schedules = await _db.Set<GroupSchedule>().Where(s =>
            s.GroupId == groupId && s.GroupRouteId == routeId).ToListAsync();
        var users = await ActiveUsersAsync(groupId);
        foreach (var s in schedules.Where(s => s.IsActive == true))
        {
            s.IsActive = false;
            await NotifyScheduleAsync(users, userId, s.GroupScheduleId, "deactivated");
        }
        // Existing actual rides ko modify ya delete nahi karna.
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        await HintManyAsync(users, "Groups");
    }

    public async Task DeactivateScheduleAsync(int userId, int groupId,
        int scheduleId)
    {
        using var tx = await _db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireGroupAsync(_db, groupId);
        var group = await LockGroupAsync(groupId);
        await RequireOwnerAsync(group, userId);
        var s = await _db.Set<GroupSchedule>().SingleOrDefaultAsync(x =>
            x.GroupId == groupId && x.GroupScheduleId == scheduleId);
        if (s == null)
            throw new RideOperationException(404, "Schedule not found.");
        var users = await ActiveUsersAsync(groupId);
        if (s.IsActive == true)
        {
            s.IsActive = false;
            await NotifyScheduleAsync(users, userId, scheduleId, "deactivated");
            await _db.SaveChangesAsync();
        }
        await tx.CommitAsync();
        await HintManyAsync(users, "Groups");
    }

    private Task NotifyAsync(int userId, string key, string type, string title, string message)
    {
        // Group IDs notification ke ride foreign keys mein nahi dalne.
        return _notifications.EnqueueAsync(new CreateNotificationDto
        {
            UserId = userId,
            DedupKey = key,
            NotificationType = type,
            Title = title,
            Message = message
        });
    }

    private async Task NotifyScheduleAsync(List<int> users, int actorId, int scheduleId, string action)
    {
        // Schedule ka notice usi transaction mein active members ke liye save karna.
        foreach (int memberId in users.Where(id => id != actorId))
            await NotifyAsync(memberId, $"group-schedule:{scheduleId}:{action}:{memberId}",
                "GroupScheduleChanged", "Group schedule changed",
                "Open your group schedules to see current details.");
    }

    // TimeOnly Pakistan ka local clock hai; UTC offset sirf occurrence banate waqt lagao.
    public static DateTime? NextScheduleDepartureUtc(GroupSchedule schedule, DateTime nowUtc)
    {
        if (schedule.IsActive != true || !schedule.EffectiveFrom.HasValue ||
            !schedule.DepartureTime.HasValue || !schedule.DaysOfWeekMask.HasValue) return null;
        var today = DateOnly.FromDateTime(nowUtc.AddHours(5));
        var start = today > schedule.EffectiveFrom.Value ? today : schedule.EffectiveFrom.Value;
        for (int offset = 0; offset <= 7; offset++)
        {
            var day = start.AddDays(offset);
            if (schedule.EffectiveUntil.HasValue && day > schedule.EffectiveUntil.Value) break;
            int bit = 1 << (((int)day.DayOfWeek + 6) % 7);
            if ((schedule.DaysOfWeekMask.Value & bit) == 0) continue;
            var departure = ScheduleDepartureUtc(day, schedule.DepartureTime.Value);
            if (departure >= nowUtc) return departure;
        }
        return null;
    }

    private static DateTime ScheduleDepartureUtc(DateOnly day, TimeOnly time) =>
        day.ToDateTime(time, DateTimeKind.Utc).AddHours(-5);

    public async Task<List<GroupOccurrenceDto>> GetOccurrencesAsync(
        int userId, int groupId, int scheduleId, int days)
    {
        if (days < 1 || days > 31)
            throw new RideOperationException(400, "Days must be between 1 and 31.");
        using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await fyp_Humrah.Infrastructure.HumrahWriteCoordinator.AcquireGroupAsync(_db, groupId);
        var group = await LockGroupAsync(groupId);
        await RequireMemberAsync(group, userId);
        var schedule = await _db.Set<GroupSchedule>().AsNoTracking().SingleOrDefaultAsync(s =>
            s.GroupId == groupId && s.GroupScheduleId == scheduleId && s.IsActive == true &&
            _db.Set<GroupRoute>().Any(r => r.GroupRouteId == s.GroupRouteId &&
                r.GroupId == groupId && r.IsActive == true));
        if (schedule == null || !schedule.EffectiveFrom.HasValue ||
            !schedule.DepartureTime.HasValue || !schedule.DaysOfWeekMask.HasValue)
            throw new RideOperationException(404, "Schedule not available.");

        // Pakistan date se UTC query boundaries banana.
        var today = DateOnly.FromDateTime(Now.AddHours(5));
        var first = today.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).AddHours(-5);
        var last = first.AddDays(days);
        var rides = await _db.Set<RideShare>().AsNoTracking()
            .Where(r => r.GroupId == groupId && r.GroupScheduleId == scheduleId &&
                r.DepartureTime >= first && r.DepartureTime < last &&
                (r.RideStatus == "Scheduled" || r.RideStatus == "InProgress" ||
                 r.RideStatus == "Completed"))
            .OrderBy(r => r.DepartureTime).ThenBy(r => r.RideShareId).ToListAsync();
        var result = new List<GroupOccurrenceDto>();
        for (int offset = 0; offset < days; offset++)
        {
            var day = today.AddDays(offset);
            int bit = 1 << (((int)day.DayOfWeek + 6) % 7);
            if (day < schedule.EffectiveFrom.Value ||
                (schedule.EffectiveUntil.HasValue && day > schedule.EffectiveUntil.Value) ||
                (schedule.DaysOfWeekMask.Value & bit) == 0)
                continue;

            var offers = rides.Where(r => DateOnly.FromDateTime(
                r.DepartureTime!.Value.AddHours(5)) == day)
                .Select(r => new GroupOccurrenceRideDto
                {
                    RideShareId = r.RideShareId,
                    DriverUserId = r.DriverUserId,
                    DepartureUtc = DateTime.SpecifyKind(r.DepartureTime!.Value, DateTimeKind.Utc),
                    Status = r.RideStatus == "Scheduled" ? "Offered" : r.RideStatus!
                }).ToList();
            result.Add(new GroupOccurrenceDto
            {
                LocalDate = day,
                DepartureUtc = ScheduleDepartureUtc(day, schedule.DepartureTime.Value),
                Status = offers.Any(r => r.Status == "InProgress") ? "InProgress" :
                    offers.Any(r => r.Status == "Offered") ? "Offered" :
                    offers.Count > 0 ? "Completed" : "No driver yet",
                Rides = offers
            });
        }
        await tx.CommitAsync();
        return result;
    }
}
