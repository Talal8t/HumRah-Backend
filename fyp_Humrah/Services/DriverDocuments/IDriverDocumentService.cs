
using fyp_Humrah.DTOs.DriverDocuments;

namespace fyp_Humrah.Services.DriverDocuments;

public interface IDriverDocumentService
{
    // Logged-in user ke documents retrieve karo
    Task<List<DriverDocumentDto>> GetMyDocumentsAsync(
        int userId);

    // Specific document details
    Task<DriverDocumentDto?> GetDocumentByIdAsync(
        int userId,
        int documentId);

    // Actual document image read karo
    Task<(byte[] Content, string ContentType)?>
        GetDocumentFileAsync(
            int userId,
            int documentId);
}
