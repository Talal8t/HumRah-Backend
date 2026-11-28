using System.ComponentModel.DataAnnotations;
namespace fyp_Humrah.DTOs.Safety;
public class SosRequestDto
{
    [Required] public Guid ClientEventId { get; set; }
    public int? BookingId { get; set; }
    [MaxLength(500)] public string? Note { get; set; }
    [Range(-90,90)] public double? Latitude { get; set; }
    [Range(-180,180)] public double? Longitude { get; set; }
}
public class IssueRequestDto
{
    public int? BookingId { get; set; }
    [Required,MaxLength(150)] public string Title { get; set; }="";
    [Required,MaxLength(2000)] public string Description { get; set; }="";
}
