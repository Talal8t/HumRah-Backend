
namespace fyp_Humrah.DTOs.Vehicle;

public class VehicleDto
{
    public int VehicleId { get; set; }

    public string? Make { get; set; }

    public string? Model { get; set; }

    public short? ModelYear { get; set; }

    public string? Color { get; set; }

    public string? RegistrationNumber { get; set; }

    public string? RegistrationAuthority { get; set; }

    public int? PassengerCapacity { get; set; }

    public bool IsVerified { get; set; }
}
