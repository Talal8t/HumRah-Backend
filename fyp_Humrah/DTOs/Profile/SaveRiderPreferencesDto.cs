namespace fyp_Humrah.DTOs.Profile
{
    public class SaveRiderPreferencesDto
    {    // Flutter saari selected preferences bhejega
        public List<RiderPreferenceValueDto> Preferences
        { get; set; } = new();
    }
    public class RiderPreferenceValueDto
    {
        public int PreferenceId { get; set; }

        public bool? BooleanValue { get; set; }

        public int? NumberValue { get; set; }
    }
}
