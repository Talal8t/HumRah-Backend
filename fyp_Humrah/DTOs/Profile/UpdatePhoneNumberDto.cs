
using System.ComponentModel.DataAnnotations;

namespace fyp_Humrah.DTOs.Profile;

public class UpdatePhoneNumberDto
{
    [Required]
    [RegularExpression(@"^03[0-9]{9}$",ErrorMessage = "Enter a valid Pakistani mobile number.")]
    public string NewPhoneNumber { get; set; } = string.Empty;

    [Required]
    public string CurrentPassword { get; set; } = string.Empty;
}
