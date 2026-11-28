using System.ComponentModel.DataAnnotations;

namespace fyp_Humrah.DTOs.Profile;

public class UpdateModeDto
{
    [Required]
    [MaxLength(10)]
    public string Mode { get; set; } = "";
}
