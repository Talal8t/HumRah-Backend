using fyp_Humrah.DTOs.Safety;
namespace fyp_Humrah.Services.Common.Emergency;
public interface IEmergencyService
{
    Task<object> SosAsync(int userId,int rideId,SosRequestDto input);
    Task<object> ReportAsync(int userId,int rideId,IssueRequestDto input);
    Task<object> GetReportsAsync(int userId);
}
