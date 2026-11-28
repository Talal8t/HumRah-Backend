
using System.ComponentModel.DataAnnotations;

namespace fyp_Humrah.DTOs.DriverVerification;

public class DriverVerificationRequestDto
{
    public string? VehicleType { get; set; }

    [Required]
    public string CnicNumber { get; set; } = string.Empty;

    [Required]
    public IFormFile CnicFront { get; set; } = null!;

    [Required]
    public IFormFile CnicBack { get; set; } = null!;

    [Required]
    public IFormFile IdentityPhoto { get; set; } = null!;

    [Required]
    public string LicenseNumber { get; set; } = string.Empty;

    [Required]
    public DateTime? LicenseExpiryDate { get; set; }

    [Required]
    public IFormFile DrivingLicenseImage { get; set; } = null!;

    [Required]
    public IFormFile VehicleRegistrationDocument { get; set; } = null!;

    [Required]
    public string Make { get; set; } = string.Empty;

    [Required]
    public string Model { get; set; } = string.Empty;

    [Required]
    public short? ModelYear { get; set; }

    [Required]
    public string Color { get; set; } = string.Empty;

    [Required]
    public string RegistrationNumber { get; set; } = string.Empty;

    [Required]
    public int? PassengerCapacity { get; set; }
    [Required]
    public string? RegistrationAuthority { get; set; }

    [Required]
    public IFormFile VehicleFrontPhoto { get; set; } = null!;

    [Required]
    public IFormFile VehicleRearPhoto { get; set; } = null!;

    [Required]
    public IFormFile VehicleSidePhoto { get; set; } = null!;


}
