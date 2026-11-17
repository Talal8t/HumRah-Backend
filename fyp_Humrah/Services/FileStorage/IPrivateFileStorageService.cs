
using Microsoft.AspNetCore.Http;

namespace fyp_Humrah.Services.FileStorage;

public interface IPrivateFileStorageService
{
    // DRIVER DOCUMENTS

    Task<string> SaveImageAsync(
        IFormFile file,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        string storedFileName);


    // PROFILE PHOTO

    Task<string> SaveProfilePhotoAsync(
        IFormFile file,
        CancellationToken cancellationToken = default);

    Task<(byte[] Content, string ContentType)?>
        ReadProfilePhotoAsync(
            string storedFileName,
            CancellationToken cancellationToken = default);

    Task DeleteProfilePhotoAsync(
        string storedFileName);

    // Driver document image ko private folder se read karo
    Task<(byte[] Content, string ContentType)?>ReadDriverDocumentAsync(string storedFileName,CancellationToken cancellationToken = default);

}
