using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using fyp_Humrah.Data;
using fyp_Humrah.DTOs.Groups;
using fyp_Humrah.Infrastructure;
using fyp_Humrah.Models;
using fyp_Humrah.Services.RideManagement.DriverRide;
using Microsoft.EntityFrameworkCore;
using fyp_Humrah.Services.Common.RealTime;
namespace fyp_Humrah.Services.Groups;

public class GroupMessagingService
{
    private readonly customDbContext _db;

    private readonly IRealtimeService _realtime;

    private readonly ILogger<GroupMessagingService> _logger;

    public GroupMessagingService(
        customDbContext db,
        IRealtimeService realtime,
        ILogger<GroupMessagingService> logger)
    {
        _db = db;
        _realtime = realtime;
        _logger = logger;
    }

    // Har read aur send se pehle actual active membership check karo.
    private async Task RequireMemberAsync(int userId, int groupId)
    {
        bool allowed = await _db.RideGroups.AsNoTracking().AnyAsync(g =>
            g.GroupId == groupId && g.IsActive == true &&
            _db.GroupMembers.Any(m => m.GroupId == groupId &&
                m.UserId == userId && m.MembershipStatus == "Active"));

        // Outsider ko group existence ya chat information disclose nahi karni.
        if (!allowed)
            throw new RideOperationException(404, "Group not found.");
    }

    // DTO mein sirf chat ke liye zaroori information return karo.
    private static GroupMessageDto MapMessage(GroupMessage message,
        string? senderName, int userId)
    {
        return new GroupMessageDto
        {
            GroupMessageId = message.GroupMessageId,
            GroupId = message.GroupId,
            SenderUserId = message.SenderUserId,
            SenderName = string.IsNullOrWhiteSpace(senderName)
                ? $"User #{message.SenderUserId}" : senderName,
            MessageText = message.MessageText,
            // SQL datetime2 ka timezone nahi hota; HumRah ka saved time UTC hai.
            SentAt = new DateTimeOffset(DateTime.SpecifyKind(message.SentAt, DateTimeKind.Utc)),
            ClientMessageId = message.ClientMessageId,
            IsMine = message.SenderUserId == userId
        };
    }

    // Latest 30 messages ya cursor ki madad se purane/naye messages lo.
    public async Task<GroupMessagePageDto> GetMessagesAsync(int userId,
        int groupId, int? beforeId = null, int? afterId = null, int take = 30)
    {
        if (take < 1 || take > 100 || (beforeId.HasValue && beforeId.Value <= 0) ||
            (afterId.HasValue && afterId.Value <= 0) ||
            (beforeId.HasValue && afterId.HasValue))
            throw new RideOperationException(400, "Invalid message page.");

        // Membership check aur history aik consistent transaction mein.
        using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await HumrahWriteCoordinator.AcquireGroupAsync(_db, groupId);
        await RequireMemberAsync(userId, groupId);

        var query = _db.GroupMessages.AsNoTracking()
            .Where(m => m.GroupId == groupId);
        if (beforeId.HasValue)
            query = query.Where(m => m.GroupMessageId < beforeId.Value);
        if (afterId.HasValue)
            query = query.Where(m => m.GroupMessageId > afterId.Value);

        // Extra record se pata chalega ke aur messages available hain ya nahi.
        var withNames = query.Join(_db.Users.AsNoTracking(), m => m.SenderUserId,
            u => u.UserId, (m, u) => new { Message = m, u.FullName });
        var ordered = afterId.HasValue
            ? withNames.OrderBy(r => r.Message.GroupMessageId)
            : withNames.OrderByDescending(r => r.Message.GroupMessageId);
        var rows = await ordered.Take(take + 1).ToListAsync();

        bool hasMore = rows.Count > take;
        var items = rows.Take(take)
            .OrderBy(r => r.Message.GroupMessageId)
            .Select(r => MapMessage(r.Message, r.FullName, userId)).ToList();

        var result = new GroupMessagePageDto
        {
            GroupId = groupId,
            Items = items,
            HasMore = hasMore,
            NextBeforeId = !afterId.HasValue && hasMore && items.Count > 0
                ? items[0].GroupMessageId : null,
            NextAfterId = items.Count > 0
                ? items[items.Count - 1].GroupMessageId : afterId
        };
        await tx.CommitAsync();
        return result;
    }

    // Message save karo; same UUID + same group + same text par duplicate nahi.
    public async Task<GroupMessageDto> SendMessageAsync(int userId, int groupId,
        SendGroupMessageDto input)
    {
        string text = (input.MessageText ?? "").Trim();
        if (text.Length == 0 || text.Length > 500 || input.ClientMessageId == Guid.Empty)
            throw new RideOperationException(400, "Valid message and clientMessageId are required.");

        using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await HumrahWriteCoordinator.AcquireGroupAsync(_db, groupId);
        await RequireMemberAsync(userId, groupId);

        // UUID sender ke liye unique hai, sirf selected group ke liye nahi.
        var message = await _db.GroupMessages.AsNoTracking().SingleOrDefaultAsync(m =>
            m.SenderUserId == userId && m.ClientMessageId == input.ClientMessageId);

        if (message != null)
        {
            // Same UUID se different group/text send nahi kar sakte.
            if (message.GroupId != groupId ||
                !string.Equals(message.MessageText, text, StringComparison.Ordinal))
                throw new GroupMessageIdentityConflictException();
        }
        else
        {
            message = new GroupMessage
            {
                GroupId = groupId,
                SenderUserId = userId,
                MessageText = text,
                ClientMessageId = input.ClientMessageId,
                SentAt = DateTime.UtcNow
            };
            _db.GroupMessages.Add(message);
            await _db.SaveChangesAsync();
        }

        var name = await _db.Users.AsNoTracking().Where(u => u.UserId == userId)
            .Select(u => u.FullName).SingleOrDefaultAsync();
        var result = MapMessage(message, name, userId);

        // Group ke tamam active members ki IDs hasil karo.
        var memberIds = await _db.GroupMembers
            .AsNoTracking()
            .Where(m =>
                m.GroupId == groupId &&
                m.MembershipStatus == "Active" &&
                m.UserId.HasValue &&
                m.UserId.Value > 0)
            .Select(m => m.UserId!.Value)
            .Distinct()
            .ToListAsync();

        // Pehle database transaction complete karo.
        await tx.CommitAsync();

        // Commit ke baad members ko refresh signal bhejo.
        await Task.WhenAll(
            memberIds.Select(id => NotifyMemberAsync(id))
        );

        // Saved message return karo.
        return result;
    }
    // Group member ko chat refresh ka signal bhejo.
    private async Task NotifyMemberAsync(int userId)
    {
        try
        {
            await _realtime.UserChangedAsync(
                userId,
                "GroupMessages"
            );
        }
        catch (Exception ex)
        {
            // Message already save ho chuka hai.
            // SignalR fail hone par saved message ko failed nahi kehna.
            _logger.LogWarning(
                "Group message refresh failed: {ErrorType}",
                ex.GetType().Name
            );
        }
    }
}

// Sirf UUID ke permanent conflict ko temporary database conflict se alag karo.
public class GroupMessageIdentityConflictException : RideOperationException
{
    public GroupMessageIdentityConflictException()
        : base(409, "Client message identifier was already used.")
    {
    }
}
