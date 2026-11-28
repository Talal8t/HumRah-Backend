
using System.ComponentModel.DataAnnotations;

namespace fyp_Humrah.DTOs.Profile;

public class UpdateEmailDto
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string NewEmail { get; set; } = string.Empty;

    [Required]
    public string CurrentPassword { get; set; } = string.Empty;
}
