namespace fyp_Humrah.Data.IdentityEntities
{
    public class SignupEmergencyContact
    {

        public int ContactId { get; set; }

        public int? UserId { get; set; }

        public string? ContactName { get; set; }

        public string? PhoneNumber { get; set; }

        public string? Relationship { get; set; }

        public bool? IsPrimary { get; set; }

        public bool? IsActive { get; set; }

    }
}
