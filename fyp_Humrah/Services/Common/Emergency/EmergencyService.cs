using System.Data;
using System.Text.Json;
using fyp_Humrah.Data;
using fyp_Humrah.DTOs.Safety;
using fyp_Humrah.DTOs.Notifications;
using fyp_Humrah.Infrastructure;
using fyp_Humrah.Models;
using fyp_Humrah.Services.Common.Notifications;
using fyp_Humrah.Services.Common.RealTime;
using fyp_Humrah.Services.RideManagement.DriverRide;
using Microsoft.EntityFrameworkCore;
namespace fyp_Humrah.Services.Common.Emergency;

public class EmergencyService : IEmergencyService
{
    private readonly customDbContext _db;
    private readonly INotificationService _notifications;
    private readonly IRealtimeService _realtime;
    public EmergencyService(customDbContext db,INotificationService notifications,IRealtimeService realtime)
    {_db=db;_notifications=notifications;_realtime=realtime;}
    private async Task<RideShare> AuthorizeAsync(int userId,int rideId,int? bookingId)
    {
        var ride=await _db.RideShares.AsNoTracking().SingleOrDefaultAsync(r=>r.RideShareId==rideId);
        if(ride==null)throw new RideOperationException(404,"Journey not found.");
        if(bookingId.HasValue && !await _db.RideBookings.AnyAsync(b=>b.BookingId==bookingId && b.RideShareId==rideId && (ride.DriverUserId==userId || b.RiderUserId==userId)))
            throw new RideOperationException(404,"Journey participation not found.");
        if(ride.DriverUserId!=userId && (!bookingId.HasValue || !await _db.RideBookings.AnyAsync(b=>b.BookingId==bookingId && b.RiderUserId==userId && b.RideShareId==rideId)))
            throw new RideOperationException(404,"Journey participation not found.");
        return ride;
    }
    private async Task<object> SosResponseAsync(int userId,int eventId)
    {
        var contacts=await _db.EmergencyContacts.AsNoTracking().Where(c=>c.UserId==userId && c.IsActive==true)
            .OrderByDescending(c=>c.IsPrimary).Select(c=>new{c.ContactId,c.ContactName,c.PhoneNumber,c.Relationship,c.IsPrimary}).ToListAsync();
        // Offline backend contact phone numbers khud dial/SMS nahi kar sakta.
        return new{eventId,emergencyServicesContacted=false,contacts,notice="SOS saved locally. No emergency service, SMS or phone call was contacted automatically."};
    }
    public async Task<object> SosAsync(int userId,int rideId,SosRequestDto input)
    {
        if(input.ClientEventId==Guid.Empty || input.Latitude.HasValue!=input.Longitude.HasValue ||
            input.Latitude.HasValue && (!double.IsFinite(input.Latitude.Value)||!double.IsFinite(input.Longitude!.Value)||Math.Abs(input.Latitude.Value)>90||Math.Abs(input.Longitude.Value)>180))
            throw new RideOperationException(400,"Nonempty event UUID and a valid coordinate pair are required.");
        await using var tx=await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await HumrahWriteCoordinator.AcquireResourcesAsync(_db,
            rideId > 0 ? [(HumrahWriteCoordinator.ResourceKind.User, userId), (HumrahWriteCoordinator.ResourceKind.Ride, rideId)]
                : [(HumrahWriteCoordinator.ResourceKind.User, userId)]);
        var ride=await AuthorizeAsync(userId,rideId,input.BookingId);
        string nonce=input.ClientEventId.ToString();
        var previous=await _db.RideEvents.FromSqlInterpolated($@"SELECT * FROM dbo.RideEvent WHERE UserId={userId} AND EventType='SOS'
            AND JSON_VALUE(CASE WHEN ISJSON(EventDataJson)=1 THEN EventDataJson ELSE N'{{}}' END,'$.ClientEventId')={nonce}")
            .AsNoTracking().SingleOrDefaultAsync();
        string data=JsonSerializer.Serialize(input);
        if(previous!=null)
        {
            if(previous.RideShareId!=rideId || previous.BookingId!=input.BookingId || previous.EventDataJson!=data)
                throw new RideOperationException(409,"Event identifier was already used.");
            await tx.CommitAsync();return await SosResponseAsync(userId,previous.EventId);
        }
        if(ride.RideStatus!="InProgress")throw new RideOperationException(409,"SOS requires an active journey.");
        if(ride.DriverUserId!=userId && !await _db.RideBookings.AnyAsync(b=>b.BookingId==input.BookingId && (b.BookingStatus=="Confirmed"||b.BookingStatus=="Arrived"||b.BookingStatus=="PickedUp")))
            throw new RideOperationException(409,"Your journey participation has ended.");
        var row=new RideEvent{RideShareId=rideId,BookingId=input.BookingId,UserId=userId,EventType="SOS",EventDataJson=data,OccurredAt=DateTime.UtcNow};
        _db.RideEvents.Add(row);await _db.SaveChangesAsync();
        var recipients=await _db.RideBookings.Where(b=>b.RideShareId==rideId && (b.BookingStatus=="Confirmed"||b.BookingStatus=="Arrived"||b.BookingStatus=="PickedUp")).Select(b=>b.RiderUserId).ToListAsync();
        if(ride.DriverUserId.HasValue)recipients.Add(ride.DriverUserId);
        foreach(int target in recipients.Where(id=>id.HasValue).Select(id=>id!.Value).Distinct())
            await _notifications.EnqueueAsync(new CreateNotificationDto{UserId=target,RideShareId=rideId,BookingId=input.BookingId,RideEventId=row.EventId,NotificationType="SOS",DedupKey=$"sos:{row.EventId}",Title="Journey safety alert",Message="A participant raised an SOS. Open your journey safety information."});
        await _db.SaveChangesAsync();await tx.CommitAsync();
        foreach(int target in recipients.Where(id=>id.HasValue).Select(id=>id!.Value).Distinct())await _realtime.UserChangedAsync(target,"Notifications");
        return await SosResponseAsync(userId,row.EventId);
    }
    public async Task<object> ReportAsync(int userId,int rideId,IssueRequestDto input)
    {
        if(string.IsNullOrWhiteSpace(input.Title)||input.Title.Trim().Length>150||string.IsNullOrWhiteSpace(input.Description)||input.Description.Trim().Length>2000)
            throw new RideOperationException(400,"Valid issue title and description required.");
        await using var tx=await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await HumrahWriteCoordinator.AcquireResourcesAsync(_db,
            rideId > 0 ? [(HumrahWriteCoordinator.ResourceKind.User, userId), (HumrahWriteCoordinator.ResourceKind.Ride, rideId)]
                : [(HumrahWriteCoordinator.ResourceKind.User, userId)]);
        await AuthorizeAsync(userId,rideId,input.BookingId);
        var audit=new RideEvent{RideShareId=rideId,BookingId=input.BookingId,UserId=userId,EventType="IssueReported",OccurredAt=DateTime.UtcNow};
        _db.RideEvents.Add(audit);await _db.SaveChangesAsync();
        var report=new IssueReport{ReportedByUserId=userId,RideShareId=rideId,BookingId=input.BookingId,RideEventId=audit.EventId,Title=input.Title.Trim(),Description=input.Description.Trim(),ReportStatus="Open",CreatedAt=DateTime.UtcNow};
        _db.IssueReports.Add(report);await _db.SaveChangesAsync();
        await _notifications.EnqueueAsync(new CreateNotificationDto{UserId=userId,RideShareId=rideId,BookingId=input.BookingId,RideEventId=audit.EventId,NotificationType="IssueReported",DedupKey=$"issue:{report.ReportId}",Title="Issue recorded",Message="Your issue was saved locally. This is not an emergency response service."});
        await _db.SaveChangesAsync();await tx.CommitAsync();await _realtime.UserChangedAsync(userId,"Notifications");
        return new{reportId=report.ReportId,status=report.ReportStatus};
    }
    public async Task<object> GetReportsAsync(int userId)=>await _db.IssueReports.AsNoTracking().Where(r=>r.ReportedByUserId==userId).OrderByDescending(r=>r.ReportId)
        .Take(50).Select(r=>new{r.ReportId,r.RideShareId,r.BookingId,r.Title,r.Description,r.ReportStatus,r.CreatedAt}).ToListAsync();
}
