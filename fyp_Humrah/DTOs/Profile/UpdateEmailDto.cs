
using System.ComponentModel.DataAnnotations;

namespace fyp_Humrah.DTOs.Profile;

public class UpdateEmailDto
{
    [Required]
    [EmailAddress]
    public string NewEmail { get; set; } = string.Empty;

    [Required]
    public string CurrentPassword { get; set; } = string.Empty;
}
