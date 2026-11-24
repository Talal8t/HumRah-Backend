using System.ComponentModel.DataAnnotations;

namespace fyp_Humrah.DTOs.Vehicle;

public sealed class AddVehicleDto : UpdateVehicleDto
{
    [Required, RegularExpression("[A-Za-z0-9 -]{4,30}")]
    public string RegistrationNumber { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string RegistrationAuthority { get; set; } = string.Empty;

    [Required] public IFormFile VehicleRegistrationDocument { get; set; } = null!;
    [Required] public IFormFile VehicleFrontPhoto { get; set; } = null!;
    [Required] public IFormFile VehicleRearPhoto { get; set; } = null!;
    [Required] public IFormFile VehicleSidePhoto { get; set; } = null!;
}
