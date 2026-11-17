namespace fyp_Humrah.DTOs.Profile
{
    public class MyProfileDto
    {
        public int UserId { get; set; }
        public string? FullName { get; set; }

        public string? Email { get; set; }

        public string? PhoneNumber { get; set; }

        public string? Gender { get; set; }

        public string? CurrentMode { get; set; }

        public bool DriverVerified { get; set; }

        public bool EmailVerified { get; set; }

        public bool PhoneVerified { get; set; }

        public int EmergencyContactCount { get; set; }

        public ProfileCompletionDto ProfileCompletion { get; set; } = new();

        public DateTime? CreatedAt { get; set; }

        public string? ProfileImageUrl { get; set; }


        public DriverEligibilityDto? DriverEligibility { get; set; }

    }
}
