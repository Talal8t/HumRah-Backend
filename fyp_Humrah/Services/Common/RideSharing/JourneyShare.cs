using System.ComponentModel.DataAnnotations;
namespace fyp_Humrah.Services.Common.RideSharing;
public class JourneyShareOptions { public bool Enabled { get; set; } }
public class CreateJourneyShareDto
{
    public int? BookingId { get; set; }
    [Range(1,1440)] public int ExpiresMinutes { get; set; }=30;
    public bool IncludeOwnLocation { get; set; }
}
public class ReadJourneyShareDto { [Required,MaxLength(128)] public string Token { get; set; }=""; }
