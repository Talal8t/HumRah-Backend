namespace fyp_Humrah.DTOs.Profile
{
    public class RiderPreferenceDto
    {
        public int PreferenceId { get; set; }

        public string? PreferenceCode { get; set; }

        public string? PreferenceName { get; set; }

        public string? ValueType { get; set; }

        public bool? BooleanValue { get; set; }

        public int? NumberValue { get; set; }
    }
}
