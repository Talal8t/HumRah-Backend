
using fyp_Humrah.Data;
using fyp_Humrah.DTOs.DriverDocuments;
using fyp_Humrah.Services.FileStorage;
using Microsoft.EntityFrameworkCore;

namespace fyp_Humrah.Services.DriverDocuments;

public class DriverDocumentService : IDriverDocumentService
{
    private readonly customDbContext _db;

    private readonly IPrivateFileStorageService _fileStorage;

    public DriverDocumentService(
        customDbContext db,
        IPrivateFileStorageService fileStorage)
    {
        _db = db;
        _fileStorage = fileStorage;
    }

    // ==========================================
    // 1. GET ALL MY DOCUMENTS
    // ==========================================

    public async Task<List<DriverDocumentDto>>
        GetMyDocumentsAsync(int userId)
    {
        // Sirf logged-in user's documents lo
        var documents = await _db.DriverDocuments
            .AsNoTracking()
            .Where(d => d.UserId == userId)
            .OrderBy(d => d.DocumentType)
            .Select(d => new DriverDocumentDto
            {
                DocumentId = d.DocumentId,
                DocumentType = d.DocumentType,
                VehicleRegistrationNumber = d.DocumentType == "VEHICLE_REGISTRATION" ||
                    d.DocumentType == "VEHICLE_FRONT" || d.DocumentType == "VEHICLE_REAR" ||
                    d.DocumentType == "VEHICLE_SIDE" ? d.DocumentNumber : null,
                LicenseNumberLastFour = d.DocumentType == "LICENSE" && d.DocumentNumber != null &&
                    d.DocumentNumber.Length >= 4 ? d.DocumentNumber.Substring(d.DocumentNumber.Length - 4) : null,
                VerificationStatus = d.VerificationStatus,
                ExpiryDate = d.ExpiryDate,
                UploadedAt = d.UploadedAt
            })
            .ToListAsync();

        // Har document ka authenticated file endpoint
        foreach (var document in documents)
        {
            document.FileUrl =
                $"/api/driver/documents/{document.DocumentId}/file";
        }

        return documents;
    }

    // ==========================================
    // 2. GET ONE DOCUMENT'S DETAILS
    // ==========================================

    public async Task<DriverDocumentDto?>
        GetDocumentByIdAsync(
            int userId,
            int documentId)
    {
        // Document owner verify karo
        var document = await _db.DriverDocuments
            .AsNoTracking()
            .Where(d =>
                d.DocumentId == documentId &&
                d.UserId == userId)
            .Select(d => new DriverDocumentDto
            {
                DocumentId = d.DocumentId,
                DocumentType = d.DocumentType,
                VehicleRegistrationNumber = d.DocumentType == "VEHICLE_REGISTRATION" ||
                    d.DocumentType == "VEHICLE_FRONT" || d.DocumentType == "VEHICLE_REAR" ||
                    d.DocumentType == "VEHICLE_SIDE" ? d.DocumentNumber : null,
                LicenseNumberLastFour = d.DocumentType == "LICENSE" && d.DocumentNumber != null &&
                    d.DocumentNumber.Length >= 4 ? d.DocumentNumber.Substring(d.DocumentNumber.Length - 4) : null,
                VerificationStatus = d.VerificationStatus,
                ExpiryDate = d.ExpiryDate,
                UploadedAt = d.UploadedAt
            })
            .FirstOrDefaultAsync();

        if (document == null)
            return null;

        document.FileUrl =
            $"/api/driver/documents/{document.DocumentId}/file";

        return document;
    }

    // ==========================================
    // 3. GET ACTUAL DOCUMENT IMAGE
    // ==========================================

    public async Task<(byte[] Content, string ContentType)?>
        GetDocumentFileAsync(
            int userId,
            int documentId)
    {
        // 1. Document filename database se lo
        // UserId check se ownership verify hogi
        string? fileName = await _db.DriverDocuments
            .AsNoTracking()
            .Where(d =>
                d.DocumentId == documentId &&
                d.UserId == userId)
            .Select(d => d.DocumentPath)
            .FirstOrDefaultAsync();

        // 2. Document nahi mila
        if (string.IsNullOrWhiteSpace(fileName))
            return null;

        // 3. Existing private storage service se file read karo
        var file = await _fileStorage
            .ReadDriverDocumentAsync(fileName);

        if (file == null)
            return null;

        // 4. Image bytes aur content type return karo
        return file;
    }
}
