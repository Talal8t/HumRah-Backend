
using System.ComponentModel.DataAnnotations;

namespace fyp_Humrah.DTOs.Profile;

public class SaveDriverPreferencesDto
{
    [Required]
    public List<DriverPreferenceValueDto> Preferences
    { get; set; } = new();
}

public class DriverPreferenceValueDto
{
    public int PreferenceId { get; set; }

    public bool? BooleanValue { get; set; }

    public int? NumberValue { get; set; }
}
