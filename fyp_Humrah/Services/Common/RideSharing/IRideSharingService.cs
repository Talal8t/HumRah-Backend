namespace fyp_Humrah.Services.Common.RideSharing;
public interface IRideSharingService
{
    Task<object> CreateAsync(int userId,int rideId,CreateJourneyShareDto input);
    Task RevokeAsync(int userId,int shareId);
    Task<object> ListAsync(int userId);
    Task<object> ReadAsync(string token);
}
