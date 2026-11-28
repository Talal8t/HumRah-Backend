using System.ComponentModel.DataAnnotations;
namespace fyp_Humrah.DTOs.Authentication
{
    public class SignupRequestDto
    {
        [EmailAddress]
        [MaxLength(256)]
        public string? EmailAddress { get; set; }
        
        public string? PhoneNumber{ get; set; }

        [Required]
        public string Password { get; set; } = string.Empty;

        [Required]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string Gender { get; set; } = string.Empty;

        [Required]
        [MinLength(1)]
        public List<EmergencyContactRequestDto> EmergencyContacts
        { get; set; } = new();

    }
}
