using System.Data;
using System.Globalization;
using fyp_Humrah.Data;
using fyp_Humrah.DTOs.Notifications;
using fyp_Humrah.DTOs.RealTime;
using fyp_Humrah.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NotificationEntity = fyp_Humrah.Models.Notification;

namespace fyp_Humrah.Services.Common.Notifications
{
    // BackgroundService: app ke saath chalne wala hosted worker.
    // Yeh HTTP request ka wait nahi karta. App stop ho toh worker stop.
    public class NotificationDeliveryWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IHubContext<HumRahHub> _hub;
        private readonly NotificationOptions _options;
        private readonly ILogger<NotificationDeliveryWorker> _logger;

        public NotificationDeliveryWorker(IServiceScopeFactory scopeFactory,
            IHubContext<HumRahHub> hub, IOptions<NotificationOptions> options,
            ILogger<NotificationDeliveryWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _hub = hub;
            _options = options.Value;
            _logger = logger;
        }

        private class DeliveryAttempt
        {
            public int Id { get; set; }
            public int UserId { get; set; }
            public int Attempt { get; set; }
        }

        // CancellationToken: server shutdown par loop safely band karna.
        protected override async Task ExecuteAsync(CancellationToken stop)
        {
            DateTime nextReminderScan = DateTime.MinValue;
            while (!stop.IsCancellationRequested)
            {
                try
                {
                    // Reminder scan har 30 seconds; GPS updates ke saath nahi.
                    if (DateTime.UtcNow >= nextReminderScan)
                    {
                        nextReminderScan = DateTime.UtcNow.AddSeconds(30);
                        using var reminderScope = _scopeFactory.CreateScope();
                        var reminders = reminderScope.ServiceProvider
                            .GetRequiredService<RideReminderService>();
                        await reminders.GenerateAsync(stop);
                        // Alag scope: reminder ke tracked rows expiry mein mix na hon.
                        using var expiryScope = _scopeFactory.CreateScope();
                        var lifecycle = expiryScope.ServiceProvider.GetRequiredService<
                            fyp_Humrah.Services.RideManagement.RideLifecycle.IRideLifecycleService>();
                        await lifecycle.ExpireUnstartedAsync(stop);
                    }

                    await ExpireAttemptsAsync(stop);
                    for (int i = 0; i < _options.BatchSize; i++)
                    {
                        var attempt = await ReserveAsync(stop);
                        if (attempt == null) break;
                        await DeliverAsync(attempt, stop);
                    }
                }
                catch (OperationCanceledException)
                    when (stop.IsCancellationRequested) { break; }
                catch (Exception ex)
                {
                    // Private message ya JWT log nahi karna.
                    _logger.LogWarning("Notification worker: {ErrorType}",
                        ex.GetType().Name);
                }
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(
                        _options.PollSeconds), stop);
                }
                catch (OperationCanceledException)
                    when (stop.IsCancellationRequested) { break; }
            }
        }

        private async Task<DeliveryAttempt?> ReserveAsync(CancellationToken ct)
        {
            // Hosted service singleton hai; DbContext scoped hai.
            // Har operation ka apna DI scope aur fresh DbContext banana.
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<customDbContext>();
            DateTime now = DateTime.UtcNow;
            int max = _options.RetrySeconds.Length;
            // Khali queue par write lock nahin. Claim ke waqt wohi sharaait dobara check hongi.
            if (!await db.Set<NotificationEntity>().AnyAsync(n =>
                (n.DeliveryStatus == "Pending" || n.DeliveryStatus == "Sent") &&
                n.AcknowledgedAt == null && n.UserId > 0 &&
                n.NextAttemptAt <= now && (n.AttemptCount ?? 0) < max, ct))
                return null;

            using var tx = await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, ct);

            // Claim aur update notification rows par SQL locks se coordinate hotay hain.

            // Due row claim: UPDLOCK/HOLDLOCK doosre worker ko
            // isi attempt ko simultaneously reserve karne se rokta hai.
            var row = await db.Set<NotificationEntity>()
                .FromSqlInterpolated($@"SELECT TOP (1) *
                    FROM dbo.Notification WITH (UPDLOCK, HOLDLOCK)
                    WHERE DeliveryStatus IN ('Pending', 'Sent')
                    AND AcknowledgedAt IS NULL AND UserId > 0
                    AND NextAttemptAt <= {now}
                    AND COALESCE(AttemptCount, 0) < {max}
                    ORDER BY NextAttemptAt, NotificationId")
                .AsTracking().ToListAsync(ct);
            var n = row.FirstOrDefault();
            if (n == null)
            {
                await tx.CommitAsync(ct);
                return null;
            }

            int attempt = Convert.ToInt32(n.AttemptCount) + 1;
            n.AttemptCount = attempt;
            n.LastAttemptAt = now;
            n.NextAttemptAt = now.AddSeconds(_options.RetrySeconds[attempt - 1]);
            n.DeliveryStatus = "Pending";
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new DeliveryAttempt
            {
                Id = n.NotificationId,
                UserId = Convert.ToInt32(n.UserId),
                Attempt = attempt
            };
        }

        private async Task DeliverAsync(DeliveryAttempt item, CancellationToken ct)
        {
            try
            {
                // IHubContext: Hub ke bahar authenticated user ko event.
                // SendAsync success ka matlab client ACK nahi hai.
                using var timeout = CancellationTokenSource
                    .CreateLinkedTokenSource(ct);
                timeout.CancelAfter(TimeSpan.FromSeconds(
                    _options.SendTimeoutSeconds));
                await _hub.Clients.User(item.UserId.ToString(
                    CultureInfo.InvariantCulture)).SendAsync(
                    "RealtimeChanged", new RealtimeChangedDto
                    {
                        Resource = "Notifications",
                        ServerTime = DateTimeOffset.UtcNow
                    }, timeout.Token);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                // Pending reservation retry ke liye DB mein mojood hai.
                _logger.LogWarning("Notification attempt failed: {ErrorType}",
                    ex.GetType().Name);
                return;
            }

            // ACK ya newer attempt ko overwrite nahi karna.
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<customDbContext>();
            await using var write=await db.Database.BeginTransactionAsync(ct);

            // Claim aur update notification rows par SQL locks se coordinate hotay hain.
            await db.Set<NotificationEntity>().Where(n =>
                n.NotificationId == item.Id && n.UserId == item.UserId &&
                n.AcknowledgedAt == null && n.DeliveryStatus == "Pending" &&
                n.AttemptCount == item.Attempt)
                .ExecuteUpdateAsync(s => s.SetProperty(
                    n => n.DeliveryStatus, "Sent"), ct);
            await write.CommitAsync(ct);
        }

        private async Task ExpireAttemptsAsync(CancellationToken ct)
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<customDbContext>();
            DateTime now = DateTime.UtcNow;
            int max = _options.RetrySeconds.Length;
            var expired = db.Set<NotificationEntity>().Where(n =>
                (n.DeliveryStatus == "Pending" || n.DeliveryStatus == "Sent") &&
                n.AcknowledgedAt == null && n.AttemptCount >= max &&
                n.NextAttemptAt <= now);

            // Candidate read sirf ishara hai. UPDATE eligibility ko phir check karta hai.
            if (!await expired.AnyAsync(ct))
                return;

            await using var write = await db.Database.BeginTransactionAsync(ct);

            // Claim aur update notification rows par SQL locks se coordinate hotay hain.
            await expired.ExecuteUpdateAsync(s => s
                .SetProperty(n => n.DeliveryStatus, "Failed")
                .SetProperty(n => n.NextAttemptAt, (DateTime?)null), ct);
            await write.CommitAsync(ct);
        }
    }
}
