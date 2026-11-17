
namespace fyp_Humrah.DTOs.Profile;

public class ProfileCompletionDto
{
    public int Percentage { get; set; }

    public List<string> MissingFields { get; set; } = new();
}
