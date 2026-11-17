using System.ComponentModel.DataAnnotations;

namespace fyp_Humrah.DTOs.Authentication
{
    public class EmergencyContactRequestDto
    {

        [Required]
        public string ContactName { get; set; } = string.Empty;

        [Required]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required]
        public string Relationship { get; set; } = string.Empty;

    }
}
