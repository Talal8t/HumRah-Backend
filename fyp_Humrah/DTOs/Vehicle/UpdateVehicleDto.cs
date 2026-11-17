
using System.ComponentModel.DataAnnotations;

namespace fyp_Humrah.DTOs.Vehicle;

public class UpdateVehicleDto
{
    [Required]
    [MaxLength(50)]
    public string Make { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Model { get; set; } = string.Empty;

    [Required]
    [Range(1980, 2100)]
    public short? ModelYear { get; set; }

    [Required]
    [MaxLength(30)]
    public string Color { get; set; } = string.Empty;

    [Required]
    [Range(1, 20)]
    public int? PassengerCapacity { get; set; }
}
