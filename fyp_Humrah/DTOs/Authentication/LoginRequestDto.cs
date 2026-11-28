
using System.ComponentModel.DataAnnotations;

namespace fyp_Humrah.DTOs.Authentication;

public class LoginRequestDto
{
        [System.ComponentModel.DataAnnotations.MaxLength(100)] public string? DeviceLabel { get; set; }
    [Required]
    public string Identifier { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}
