
using System.ComponentModel.DataAnnotations;

namespace fyp_Humrah.DTOs.Profile;

public class UpdatePersonalInfoDto
{
    [Required]
    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? Gender { get; set; }
}
