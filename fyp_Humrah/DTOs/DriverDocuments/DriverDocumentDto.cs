
namespace fyp_Humrah.DTOs.DriverDocuments;

public class DriverDocumentDto
{
    // Database mein document ki unique ID
    public int DocumentId { get; set; }

    // Example: CNIC_FRONT, LICENSE
    public string? DocumentType { get; set; }
    public string? VehicleRegistrationNumber { get; set; }
    public string? LicenseNumberLastFour { get; set; }

    // FYP mein usually Approved hoga
    public string? VerificationStatus { get; set; }

    // License ki expiry date
    public DateOnly? ExpiryDate { get; set; }

    // Document upload kab hua
    public DateTime? UploadedAt { get; set; }

    // Authenticated API se image view karne ka path
    public string FileUrl { get; set; } = string.Empty;
}
