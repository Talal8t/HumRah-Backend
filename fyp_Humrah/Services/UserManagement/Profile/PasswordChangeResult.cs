namespace fyp_Humrah.Services.UserManagement.Profile;

public enum PasswordChangeResult
{
    Success,
    UserNotFound,
    WrongCurrentPassword,
    WeakPassword,
    UpdateFailed
}
