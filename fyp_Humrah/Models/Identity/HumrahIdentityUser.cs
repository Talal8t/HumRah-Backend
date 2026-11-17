using Microsoft.AspNetCore.Identity;
namespace fyp_Humrah.Models.Identity
{
    public class HumrahIdentityUser:IdentityUser<int>
    {

        public string? FullName { get; set; }

        public string? ProfileImageUrl { get; set; }

        public string? CurrentMode { get; set; }

        public bool? DriverVerified { get; set; }

        public DateTime? CreatedAt { get; set; }

        public string? Gender { get; set; }


    }
}
