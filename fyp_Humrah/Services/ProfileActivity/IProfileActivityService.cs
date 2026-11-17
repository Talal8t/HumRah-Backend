
using fyp_Humrah.DTOs.ProfileActivity;

namespace fyp_Humrah.Services.ProfileActivity;

public interface IProfileActivityService
{
    // Rider ki activity
    Task<ActivityOverviewDto?> GetRiderActivityAsync(int userId);

    // Driver ki activity
    Task<ActivityOverviewDto?> GetDriverActivityAsync(int userId);
}
