using System.ComponentModel.DataAnnotations;

public class EmergencyContactDto
{
    public int ContactId { get; set; }

    [Required]
    public string? ContactName { get; set; } = string.Empty;

    [Required]
    public string? PhoneNumber { get; set; } = string.Empty;
    [Required]
    public string? Relationship { get; set; }
    public bool? IsPrimary { get; set; }

}