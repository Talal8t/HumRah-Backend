using System;
using System.Collections.Generic;

namespace fyp_Humrah.Models;

public partial class DriverDocument
{
    public int DocumentId { get; set; }
    public int? VehicleId { get; set; }

    public int? UserId { get; set; }

    public string? DocumentType { get; set; }

    public string? DocumentNumber { get; set; }

    public string? DocumentPath { get; set; }

    public DateOnly? ExpiryDate { get; set; }

    public string? VerificationStatus { get; set; }

    public DateTime? UploadedAt { get; set; }

    public virtual User? User { get; set; }
}
