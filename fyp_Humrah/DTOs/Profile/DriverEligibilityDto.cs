namespace fyp_Humrah.DTOs.Profile;

public class DriverEligibilityDto
{
    public bool DriverVerified { get; set; }

    public bool HasVerifiedVehicle { get; set; }

    public bool CanPublishRide { get; set; }

    public string Status { get; set; } = "VerificationRequired";

    public List<string> MissingRequirements { get; set; } = new();
}
