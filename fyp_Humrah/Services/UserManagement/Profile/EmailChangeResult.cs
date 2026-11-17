
namespace fyp_Humrah.Services.UserManagement.Profile;

public enum EmailUpdateResult
{
    Updated,
    UserNotFound,
    WrongPassword,
    SameEmail,
    EmailAlreadyUsed,
    UpdateFailed,
    EmailAlreadyPresent,
}
