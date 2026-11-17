
namespace fyp_Humrah.Services.UserManagement.Profile;

public sealed record AddEmergencyContactResult(
    int? ContactId,
    string? Error = null
);
