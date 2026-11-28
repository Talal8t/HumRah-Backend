using System.ComponentModel.DataAnnotations;

namespace fyp_Humrah.DTOs.Authentication
{
    public class EmergencyContactRequestDto
    {

        [Required]
        [MaxLength(100)]
        public string ContactName { get; set; } = string.Empty;

        [Required]
        [MaxLength(30)]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string Relationship { get; set; } = string.Empty;

    }
}
