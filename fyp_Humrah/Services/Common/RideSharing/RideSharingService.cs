using fyp_Humrah.Models;
using System.Data;
using fyp_Humrah.Data;
using fyp_Humrah.DTOs.RideTracking;
using fyp_Humrah.Infrastructure;
using fyp_Humrah.Services.Authentication.Sessions;
using fyp_Humrah.Services.RideManagement.DriverRide;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
namespace fyp_Humrah.Services.Common.RideSharing;
public class RideSharingService(customDbContext db,IOptions<JourneyShareOptions> options,IOptions<TrackingOptions> tracking,TimeProvider? clock=null):IRideSharingService
{
    private DateTime Now=>(clock??TimeProvider.System).GetUtcNow().UtcDateTime;
    private void Enabled(){if(!options.Value.Enabled)throw new RideOperationException(503,"Journey sharing awaits schema approval.");}
    public async Task<object> CreateAsync(int userId,int rideId,CreateJourneyShareDto input)
    {
        Enabled();if(input.ExpiresMinutes<1||input.ExpiresMinutes>1440)throw new RideOperationException(400,"Expiry must be between 1 and 1440 minutes.");
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await HumrahWriteCoordinator.AcquireRideAsync(db, rideId);
        var ride=await db.RideShares.SingleOrDefaultAsync(r=>r.RideShareId==rideId)??throw new RideOperationException(404,"Journey not found.");
        if(ride.RideStatus!="Scheduled"&&ride.RideStatus!="InProgress")throw new RideOperationException(409,"Journey has ended.");
        if(input.BookingId.HasValue && !await db.RideBookings.AnyAsync(b=>b.BookingId==input.BookingId && b.RideShareId==rideId && (ride.DriverUserId==userId || b.RiderUserId==userId)))throw new RideOperationException(404,"Booking not found.");
        if(ride.DriverUserId!=userId && (!input.BookingId.HasValue || !await db.RideBookings.AnyAsync(b=>b.BookingId==input.BookingId && b.RideShareId==rideId && b.RiderUserId==userId && (b.BookingStatus=="Confirmed"||b.BookingStatus=="Arrived"||b.BookingStatus=="PickedUp"))))throw new RideOperationException(404,"Journey participation not found.");
        string raw=TokenSecrets.Create();var now=Now;
        var row=new ShareRide{SharedByUserId=userId,RideShareId=rideId,BookingId=input.BookingId,ShareTokenHash=TokenSecrets.Hash(raw)!,CreatedAt=now,ExpiresAt=now.AddMinutes(input.ExpiresMinutes),IncludeOwnLocation=input.IncludeOwnLocation};
        db.ShareRides.Add(row);await db.SaveChangesAsync();await tx.CommitAsync();
        // Secret URL fragment mein hai: HTTP access logs/referrer path mein nahi jata.
        return new{row.ShareRideId,row.ExpiresAt,relativeUrl=$"/journey-share#token={raw}",notice="Works only while the viewer can reach this server over the local network."};
    }
    public async Task RevokeAsync(int userId,int shareId)
    {
        Enabled();
        int? rideId = await db.ShareRides.AsNoTracking()
            .Where(s => s.ShareRideId == shareId && s.SharedByUserId == userId)
            .Select(s => s.RideShareId).SingleOrDefaultAsync();
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await HumrahWriteCoordinator.AcquireRideAsync(db, rideId ?? 0);
        var row=await db.ShareRides.SingleOrDefaultAsync(s=>s.ShareRideId==shareId && s.SharedByUserId==userId)??throw new RideOperationException(404,"Share not found.");
        row.RevokedAt??=Now;await db.SaveChangesAsync();await tx.CommitAsync();
    }
    public async Task<object> ListAsync(int userId)
    {
        Enabled();return await db.ShareRides.AsNoTracking().Where(s=>s.SharedByUserId==userId).OrderByDescending(s=>s.ShareRideId).Take(50)
            .Select(s=>new{s.ShareRideId,s.RideShareId,s.BookingId,s.CreatedAt,s.ExpiresAt,s.RevokedAt,s.IncludeOwnLocation}).ToListAsync();
    }
    public async Task<object> ReadAsync(string token)
    {
        Enabled();byte[] hash=TokenSecrets.Hash(token)??throw new RideOperationException(404,"Share not found.");
        // Pehle ride ID dekho, phir share ki current state lock ke andar verify karo.
        int? rideId = await db.ShareRides.AsNoTracking().Where(s => s.ShareTokenHash == hash)
            .Select(s => s.RideShareId).SingleOrDefaultAsync();
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await HumrahWriteCoordinator.AcquireRideAsync(db, rideId ?? 0);
        var now=Now;
        var row=await db.ShareRides.AsNoTracking().SingleOrDefaultAsync(s=>s.ShareTokenHash==hash)??throw new RideOperationException(404,"Share not found.");
        if(row.RevokedAt!=null || !row.ExpiresAt.HasValue || !row.CreatedAt.HasValue || !row.RideShareId.HasValue || !row.SharedByUserId.HasValue || row.ExpiresAt<=now)throw new RideOperationException(410,"Share expired or revoked.");
        var ride=await db.RideShares.AsNoTracking().SingleAsync(r=>r.RideShareId==row.RideShareId);
        if(ride.RideStatus!="Scheduled"&&ride.RideStatus!="InProgress")throw new RideOperationException(410,"Journey ended.");
        // Har anonymous read par creator ka actual owner/participant relationship dobara check karo.
        bool driver=ride.DriverUserId==row.SharedByUserId;string? bookingStatus=null;
        if(row.BookingId.HasValue && !await db.RideBookings.AsNoTracking().AnyAsync(b=>b.BookingId==row.BookingId && b.RideShareId==row.RideShareId))
            throw new RideOperationException(410,"Shared booking is no longer available.");
        if(!driver)
        {
            var booking=await db.RideBookings.AsNoTracking().SingleOrDefaultAsync(b=>b.BookingId==row.BookingId && b.RideShareId==row.RideShareId && b.RiderUserId==row.SharedByUserId);
            bookingStatus=booking?.BookingStatus;
            if(bookingStatus!="Confirmed" && bookingStatus!="Arrived" && bookingStatus!="PickedUp")throw new RideOperationException(410,"Shared participation ended.");
        }
        // Sirf link owner's own location; kisi doosray driver/rider ki private GPS share nahi karni.
        var live=await db.RideLiveStatuses.AsNoTracking().Where(l=>l.RideShareId==row.RideShareId && l.UserId==row.SharedByUserId && (driver ? l.BookingId==null && l.ParticipantRole=="Driver" : l.BookingId==row.BookingId && l.ParticipantRole=="Rider") && l.LocationSharingEnabled==true && l.TrackingEndedAt==null)
            .OrderByDescending(l=>l.LocationReceivedAt).FirstOrDefaultAsync();
        bool fresh=row.IncludeOwnLocation && live!=null && live.Latitude.HasValue && live.Longitude.HasValue && live.LocationAccuracyMeters.HasValue && live.LocationCapturedAt>now.AddSeconds(-tracking.Value.StaleLocationSeconds) && live.LocationReceivedAt>now.AddSeconds(-tracking.Value.StaleLocationSeconds);
        var response=new{rideStatus=ride.RideStatus,bookingStatus,ownerRole=driver?"Driver":"Rider",row.ExpiresAt,
            latitude=fresh?live!.Latitude:null,longitude=fresh?live!.Longitude:null,capturedAt=fresh?live!.LocationCapturedAt:null,
            notice=fresh?"Last received location; not a guaranteed real-time emergency service.":"Location unavailable, stale or not shared."};
        await tx.CommitAsync();return response;
    }
}
