
namespace fyp_Humrah.Services.UserManagement.Profile;

public enum PhoneUpdateResult
{
    Updated,
    UserNotFound,
    WrongPassword,
    SamePhone,
    PhoneAlreadyUsed,
    UpdateFailed,
    PhoneAlreadyPresent,
}
