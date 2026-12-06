using fyp_Humrah.DTOs.Profile;

namespace fyp_Humrah.Services.UserManagement.Profile
{
    public interface IProfileService
    {
        public Task<MyProfileDto?> GetMyProfileAsync(int userId);

        Task<string?> GetModeAsync(int userId);
        Task<ModeChangeResult> ChangeModeAsync(int userId, string mode);

        public Task<bool> UpdatePersonalInfoAsync(int userId,UpdatePersonalInfoDto request);

        Task<List<EmergencyContactDto>> GetEmergencyContactsAsync(int userId);

        Task<AddEmergencyContactResult> AddEmergencyContactAsync(int userId,AddEmergencyContactDto request);

        Task<ContactChangeResult> UpdateEmergencyContactAsync(int userId,int contactId,AddEmergencyContactDto request);

        Task<ContactChangeResult> DeleteEmergencyContactAsync(int userId,int contactId);

        Task<ContactChangeResult> SetPrimaryEmergencyContactAsync(int userId,int contactId);

        Task<EmailUpdateResult> UpdateEmailAsync(int userId,UpdateEmailDto request);


        Task<PhoneUpdateResult> UpdatePhoneNumberAsync(int userId,UpdatePhoneNumberDto request);
        Task<EmailUpdateResult> AddEmailAsync(int userId, UpdateEmailDto request);
        Task<PhoneUpdateResult> AddPhoneNumberAsync(int userId, UpdatePhoneNumberDto request);

        Task<PasswordChangeResult> ChangePasswordAsync(int userId, ChangePasswordDto request);


        Task<ProfilePhotoUploadResult> UploadProfilePhotoAsync(int userId,IFormFile? image);

        Task<ProfilePhotoFile?> GetProfilePhotoAsync(int userId);

        Task<List<RiderPreferenceDto>> GetRiderPreferencesAsync(int userId);

        Task<RiderPreferenceResult> SaveRiderPreferencesAsync(int userId,SaveRiderPreferencesDto request);

        Task<List<DriverPreferenceDto>> GetDriverPreferencesAsync(int userId);

        Task<DriverPreferenceResult> SaveDriverPreferencesAsync(int userId,SaveDriverPreferencesDto request);

        Task<List<DriverPreferenceDto>>GetDriverJourneyPreferencesAsync(int userId);
    }
}