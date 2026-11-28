using System.Text.Json;
using fyp_Humrah.Data;
using fyp_Humrah.DTOs.Messaging;
using fyp_Humrah.DTOs.Notifications;
using fyp_Humrah.Models;
using fyp_Humrah.Services.Common.Messaging;
using fyp_Humrah.Services.Common.Notifications;
using fyp_Humrah.Services.Common.RealTime;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;
namespace HumRah.Tests.Messaging;

// Approval tak execute nahi karna. Fixture IDs approved HTTP booking flow se milengi.
[Trait("Category", "MessageSchema")]
public class MessageProviderPreparationTests(Xunit.Abstractions.ITestOutputHelper output)
{
    public record Fixture(int RideId, int BookingId, int DriverUserId, int RiderUserId);
    private static async Task<(customDbContext Db, Fixture Fixture)> OpenAsync()
    {
        Assert.Equal("1", Environment.GetEnvironmentVariable("HUMRAH_MESSAGE_TESTS_APPROVED"));
        string connection=Environment.GetEnvironmentVariable("HUMRAH_TEST_CONNECTION")!;
        await MessageSchemaGuard.VerifyAsync(connection);
        var fixture=JsonSerializer.Deserialize<Fixture>(await File.ReadAllTextAsync(
            Environment.GetEnvironmentVariable("HUMRAH_MESSAGE_FIXTURE")!))!;
        var db=new customDbContext(new DbContextOptionsBuilder<customDbContext>().UseSqlServer(connection).Options,
            Options.Create(new MessageIdempotencyOptions { Enabled=true }));
        var booking=await db.RideBookings.AsNoTracking().SingleAsync(b=>b.BookingId==fixture.BookingId);
        var ride=await db.RideShares.AsNoTracking().SingleAsync(r=>r.RideShareId==fixture.RideId);
        Assert.Equal(fixture.RideId,booking.RideShareId);Assert.Equal(fixture.RiderUserId,booking.RiderUserId);
        Assert.Equal(fixture.DriverUserId,ride.DriverUserId);
        foreach(int user in new[]{fixture.DriverUserId,fixture.RiderUserId})
            Assert.EndsWith("@example.test",(await db.Users.AsNoTracking().SingleAsync(u=>u.UserId==user)).Email!);
        return (db,fixture);
    }
    [Fact] public async Task ActualProviderRejectsDuplicateApprovedIdentifierKey()
    {
        var (db,f)=await OpenAsync();await using var owned=db;
        await using var tx=await db.Database.BeginTransactionAsync();
        Guid id=Guid.NewGuid();
        RideMessage Row()=>new(){RideShareId=f.RideId,BookingId=f.BookingId,SenderUserId=f.DriverUserId,
            RecipientUserId=f.RiderUserId,ClientMessageId=id,MessageText="Synthetic provider probe",SentAt=DateTime.UtcNow};
        try
        {
            db.RideMessages.Add(Row());await db.SaveChangesAsync();
            db.RideMessages.Add(Row());
            var error=await Assert.ThrowsAsync<DbUpdateException>(()=>db.SaveChangesAsync());
            Assert.True(MessageIdempotencyPolicy.IsIdentifierConflict(error));
            output.WriteLine($"Observed SQL {((Microsoft.Data.SqlClient.SqlException)error.InnerException!).Number} on {MessageIdempotencyPolicy.IndexName}; rollback follows.");
        }
        finally { await tx.RollbackAsync();db.ChangeTracker.Clear(); }
        Assert.False(await db.RideMessages.AnyAsync(m=>m.SenderUserId==f.DriverUserId && m.ClientMessageId==id));
    }
    [Fact] public async Task NotificationFailureRollsBackMessageAndSendsNoHint()
    {
        var (db,f)=await OpenAsync();await using var owned=db;
        var realtime=new CountingRealtime();Guid id=Guid.NewGuid();
        var notifications=new FailingNotifications(db);
        var service=new RideMessagingService(db,notifications,realtime);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>service.SendAsync(f.DriverUserId,f.RideId,f.BookingId,
            new SendRideMessageDto{ClientMessageId=id,MessageText="Synthetic forced rollback"}));
        Assert.Null(db.Database.CurrentTransaction);
        Assert.False(await db.RideMessages.AnyAsync(m=>m.SenderUserId==f.DriverUserId && m.ClientMessageId==id));
        Assert.Equal(0,realtime.Hints);
        Assert.False(await db.Notifications.AnyAsync(n=>n.DedupKey==notifications.Key && n.UserId==f.RiderUserId));
        output.WriteLine("PASS forced rollback: no message, no associated notification, zero realtime hints.");
    }
    [Fact] public async Task ConcurrentIdenticalServiceRetriesPersistOneMessageAndNotification()
    {
        var (db,f)=await OpenAsync();await using var owned=db;
        Guid id=Guid.NewGuid();var realtime=new CountingRealtime();
        realtime.BeforeHint=async () =>
        {
            var (probe,_)=await OpenAsync();await using var close=probe;
            Assert.Equal(1,await probe.RideMessages.CountAsync(m=>m.SenderUserId==f.DriverUserId && m.ClientMessageId==id));
        };
        async Task<RideMessageDto> Send()
        {
            var (scope,other)=await OpenAsync();await using var close=scope;
            return await new RideMessagingService(scope,new NotificationService(scope,realtime),realtime)
                .SendAsync(other.DriverUserId,other.RideId,other.BookingId,
                new SendRideMessageDto{ClientMessageId=id,MessageText="Synthetic concurrent retry"});
        }
        var replies=await Task.WhenAll(Send(),Send());
        Assert.Equal(replies[0].MessageId,replies[1].MessageId);
        Assert.Equal(1,await db.RideMessages.CountAsync(m=>m.SenderUserId==f.DriverUserId && m.ClientMessageId==id));
        string key=$"message:{replies[0].MessageId}";
        Assert.Equal(1,await db.Notifications.CountAsync(n=>n.UserId==f.RiderUserId && n.DedupKey==key));
        output.WriteLine("PASS both concurrent replies share MessageId; one message/notification; independent connection saw commit before each of exactly two hints.");
        Assert.Equal(2,realtime.Hints); // Naya message dono accounts ko aik aik hint; retry zero.
    }
    private sealed class CountingRealtime : IRealtimeService
    {
        public int Hints;
        public Func<Task>? BeforeHint;
        public async Task UserChangedAsync(int userId,string resource)
        {
            // Alag connection se row visible honi chahiye: hint se pehle commit ka proof.
            if(BeforeHint!=null) await BeforeHint();
            Interlocked.Increment(ref Hints);
        }
        public Task RequestChangedAsync(int id)=>Task.CompletedTask;
        public Task BookingChangedAsync(int id)=>Task.CompletedTask;
        public Task LifecycleChangedAsync(int id,int? bookingId=null)=>Task.CompletedTask;
        public Task TrackingChangedAsync(int id,int? bookingId)=>Task.CompletedTask;
        public Task PickupEtaChangedAsync(int id)=>Task.CompletedTask;
        public Task NavigationChangedAsync(int id)=>Task.CompletedTask;
    }
    private sealed class FailingNotifications(customDbContext db) : INotificationService
    {
        public string? Key;
        public Task EnqueueAsync(CreateNotificationDto input)
        {
            // Message SaveChanges ho chuki; notification save se pehle deterministic failure.
            Key=input.DedupKey;
            db.Notifications.Add(new Notification{UserId=input.UserId,DedupKey=input.DedupKey});
            throw new InvalidOperationException("Synthetic notification failure");
        }
        public Task<NotificationPageDto> GetAsync(int id,int? beforeId=null,int take=30)=>throw new NotSupportedException();
        public Task<NotificationDto> GetByIdAsync(int userId,int id)=>throw new NotSupportedException();
        public Task<int> GetUnreadCountAsync(int id)=>throw new NotSupportedException();
        public Task AcknowledgeAsync(int userId,int id)=>throw new NotSupportedException();
        public Task MarkReadAsync(int userId,int id)=>throw new NotSupportedException();
        public Task MarkAllReadAsync(int id)=>throw new NotSupportedException();
    }
}
