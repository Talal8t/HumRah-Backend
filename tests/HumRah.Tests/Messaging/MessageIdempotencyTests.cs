using System.Text.Json;
using fyp_Humrah.Data;
using fyp_Humrah.DTOs.Messaging;
using fyp_Humrah.Models;
using fyp_Humrah.Services.Common.Messaging;
using fyp_Humrah.Services.RideManagement.DriverRide;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;
namespace HumRah.Tests.Messaging;

public class MessageIdempotencyTests
{
    // Pure tests database ko connect nahi karte; HTTP/SQL proof approval ke baad alag hoga.
    [Fact] public void MissingUuidIsRequiredOnlyAfterCutover()
    {
        Assert.Equal("hello", MessageIdempotencyPolicy.Validate(false, null, " hello "));
        Assert.Equal(400, Assert.Throws<RideOperationException>(() => MessageIdempotencyPolicy.Validate(true, null, "hello")).StatusCode);
        Assert.Equal(409, Assert.Throws<RideOperationException>(() => MessageIdempotencyPolicy.Validate(false, Guid.NewGuid(), "hello")).StatusCode);
    }
    [Theory] [InlineData(false)] [InlineData(true)]
    public void EmptyUuidIsAlwaysRejected(bool enabled) => Assert.Equal(400,
        Assert.Throws<RideOperationException>(() => MessageIdempotencyPolicy.Validate(enabled, Guid.Empty, "hello")).StatusCode);
    [Theory] [InlineData(0)] [InlineData(501)]
    public void TextLimitsRemainEnforced(int size) => Assert.Equal(400,
        Assert.Throws<RideOperationException>(() => MessageIdempotencyPolicy.Validate(true, Guid.NewGuid(), new string('x', size))).StatusCode);
    [Fact] public void FiveHundredCharactersAccepted() => Assert.Equal(500,
        MessageIdempotencyPolicy.Validate(true, Guid.NewGuid(), new string('x', 500)).Length);
    [Fact] public void MalformedUuidFailsJsonBinding() => Assert.Throws<JsonException>(() =>
        JsonSerializer.Deserialize<SendRideMessageDto>("{\"ClientMessageId\":\"not-a-uuid\",\"MessageText\":\"hi\"}"));
    [Fact] public void IdenticalRetryUsesOrdinalValidatedContent()
    {
        var row = new RideMessage { SenderUserId=1, RecipientUserId=2, RideShareId=3, BookingId=4, MessageText="hello" };
        MessageIdempotencyPolicy.ValidateRetry(row,1,3,4,2,MessageIdempotencyPolicy.Validate(true,Guid.NewGuid()," hello "));
    }
    [Theory] [InlineData(9,3,4,2,"hello")] [InlineData(1,9,4,2,"hello")]
    [InlineData(1,3,9,2,"hello")] [InlineData(1,3,4,9,"hello")] [InlineData(1,3,4,2,"HELLO")]
    public void ConflictingRetryNeverDisclosesOriginalContent(int sender,int ride,int booking,int recipient,string text)
    {
        var row=new RideMessage { SenderUserId=1,RecipientUserId=2,RideShareId=3,BookingId=4,MessageText="hello" };
        var error=Assert.Throws<RideOperationException>(()=>MessageIdempotencyPolicy.ValidateRetry(row,sender,ride,booking,recipient,text));
        Assert.Equal(409,error.StatusCode);Assert.DoesNotContain("hello",error.Message);
    }
    [Theory] [InlineData(false)] [InlineData(true)]
    public void EfModelCacheSeparatesLegacyAndCutover(bool enabled)
    {
        using var db=new customDbContext(new DbContextOptionsBuilder<customDbContext>()
            .UseSqlServer("Server=localhost;Database=unused;Integrated Security=true;TrustServerCertificate=true").Options,
            Options.Create(new MessageIdempotencyOptions{Enabled=enabled}));
        var entity=db.Model.FindEntityType(typeof(RideMessage))!;
        Assert.Equal(enabled,entity.FindProperty(nameof(RideMessage.ClientMessageId))!=null);
        string sql=db.RideMessages.ToQueryString();
        Assert.Equal(enabled,sql.Contains("[ClientMessageId]"));
        if(enabled) Assert.True(entity.GetIndexes().Single(i=>i.GetDatabaseName()==MessageIdempotencyPolicy.IndexName).IsUnique);
    }
    [Fact] public void UnrelatedDatabaseFailureIsNotAnIdempotentSuccess() =>
        Assert.False(MessageIdempotencyPolicy.IsIdentifierConflict(new DbUpdateException("unrelated")));
}
