
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using fyp_Humrah.Infrastructure;

namespace fyp_Humrah.Services.FileStorage;

public class PrivateFileStorageService : IPrivateFileStorageService
{
    // Driver documents aur profile photos ke separate folders
    private readonly string _folder;
    private readonly string _profileFolder;

    // Driver documents maximum 5 MB
    private const long MaxFileSize = 5 * 1024 * 1024;

    // Profile photo maximum 2 MB
    private const long MaxProfilePhotoSize = 2 * 1024 * 1024;

    // Constructor: application ke private folders create karega
    public PrivateFileStorageService(IHostEnvironment environment)
    {
        // Test uploads ka root original private uploads se alag hai.
        string uploads = environment.IsEnvironment("Testing")
            ? TestEnvironmentGuard.GetUploadsRoot(environment.ContentRootPath)
            : Path.Combine(environment.ContentRootPath, "PrivateUploads");

        // Driver documents ka folder
        _folder = Path.Combine(
            uploads,
            "DriverDocuments"
        );

        Directory.CreateDirectory(_folder);

        // Profile photos ka folder
        _profileFolder = Path.Combine(
            uploads,
            "ProfilePhotos"
        );

        Directory.CreateDirectory(_profileFolder);
    }

    // ==================================================
    // SHARED IMAGE SAVING METHOD
    // ==================================================

    private static async Task<string> SaveImageToFolderAsync(
        IFormFile file,
        string folder,
        long maxSize,
        CancellationToken cancellationToken = default)
    {
        // Step 1: File size validate karo
        if (file == null ||
            file.Length < 8 ||
            file.Length > maxSize)
        {
            throw new ArgumentException(
                "Invalid image size.");
        }

        // Step 2: Uploaded file open karo
        await using var input = file.OpenReadStream();

        // Step 3: Image ke first 8 bytes read karo
        byte[] header = new byte[8];

        await input.ReadExactlyAsync(
            header,
            cancellationToken
        );

        // Step 4: JPEG signature check
        bool isJpeg =
            header[0] == 0xFF &&
            header[1] == 0xD8 &&
            header[2] == 0xFF;

        // Step 5: PNG signature check
        bool isPng =
            header.AsSpan().SequenceEqual(
                new byte[]
                {
                    137, 80, 78, 71, 13, 10, 26, 10
                }
            );

        // Step 6: Invalid image reject karo
        if (!isJpeg && !isPng)
        {
            throw new ArgumentException(
                "Only JPG and PNG images are allowed.");
        }

        // Step 7: Valid extension select karo
        string extension = isPng ? ".png" : ".jpg";

        // Step 8: Unique filename generate karo
        string fileName =
            $"{Guid.NewGuid():N}{extension}";

        // Step 9: Full file path generate karo
        string fullPath = Path.Combine(
            folder,
            fileName
        );

        try
        {
            // Step 10: File disk par create karo
            await using var output = new FileStream(
                fullPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None
            );

            // Pehle image header write karo
            await output.WriteAsync(
                header,
                cancellationToken
            );

            // Phir remaining image data copy karo
            await input.CopyToAsync(
                output,
                cancellationToken
            );
        }
        catch
        {
            // Upload fail ho to incomplete file cleanup karo
            try
            {
                if (File.Exists(fullPath))
                    File.Delete(fullPath);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }

            throw;
        }

        // Database mein sirf filename save hoga
        return fileName;
    }

    // ==================================================
    // DRIVER DOCUMENTS
    // ==================================================

    // Existing Driver Verification upload method
    public Task<string> SaveImageAsync(
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        // Driver documents 5 MB tak allowed hain
        return SaveImageToFolderAsync(
            file,
            _folder,
            MaxFileSize,
            cancellationToken
        );
    }

    // Existing Driver Verification delete method
    public Task DeleteAsync(string storedFileName)
    {
        return DeleteFileAsync(
            _folder,
            storedFileName
        );
    }

    // ==================================================
    // PROFILE PHOTO UPLOAD
    // ==================================================

    public Task<string> SaveProfilePhotoAsync(
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        // Profile photos 2 MB tak allowed hain
        return SaveImageToFolderAsync(
            file,
            _profileFolder,
            MaxProfilePhotoSize,
            cancellationToken
        );
    }

    // ==================================================
    // PROFILE PHOTO READ
    // ==================================================

    public async Task<(byte[] Content, string ContentType)?>
        ReadProfilePhotoAsync(
            string storedFileName,
            CancellationToken cancellationToken = default)
    {
        // Step 1: Filename validate karo
        if (!IsValidStoredFileName(storedFileName))
            return null;

        // Step 2: Profile folder se path create karo
        string fullPath = Path.Combine(
            _profileFolder,
            storedFileName
        );

        // Step 3: File exist karti hai?
        if (!File.Exists(fullPath))
            return null;

        // Step 4: File ko bytes mein read karo
        byte[] fileBytes = await File.ReadAllBytesAsync(
            fullPath,
            cancellationToken
        );

        // Step 5: Correct content type select karo
        string contentType =
            storedFileName.EndsWith(
                ".png",
                StringComparison.OrdinalIgnoreCase
            )
            ? "image/png"
            : "image/jpeg";

        // Step 6: Image return karo
        return (fileBytes, contentType);
    }

    // ==================================================
    // PROFILE PHOTO DELETE
    // ==================================================

    public Task DeleteProfilePhotoAsync(
        string storedFileName)
    {
        return DeleteFileAsync(
            _profileFolder,
            storedFileName
        );
    }

    // ==================================================
    // SHARED FILE DELETE METHOD
    // ==================================================

    private static Task DeleteFileAsync(
        string folder,
        string storedFileName)
    {
        // Sirf valid generated filenames allow karo
        if (!IsValidStoredFileName(storedFileName))
        {
            throw new ArgumentException(
                "Invalid stored filename.");
        }

        // Selected folder ke andar full path
        string fullPath = Path.Combine(
            folder,
            storedFileName
        );

        // File available ho to delete karo
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }

    // ==================================================
    // FILENAME VALIDATION
    // ==================================================

    private static bool IsValidStoredFileName(
        string? storedFileName)
    {
        if (string.IsNullOrWhiteSpace(storedFileName))
            return false;

        // Folder traversal block karo
        if (Path.GetFileName(storedFileName) != storedFileName)
            return false;

        // Sirf JPG aur PNG extensions allowed
        string extension = Path.GetExtension(storedFileName);

        bool validExtension =
            extension.Equals(
                ".jpg",
                StringComparison.OrdinalIgnoreCase
            ) ||
            extension.Equals(
                ".png",
                StringComparison.OrdinalIgnoreCase
            );

        if (!validExtension)
            return false;

        // Filename hamare GUID format mein hona chahiye
        string name = Path.GetFileNameWithoutExtension(
            storedFileName
        );

        return Guid.TryParseExact(
            name,
            "N",
            out _
        );
    }

    public async Task<(byte[] Content, string ContentType)?>
        ReadDriverDocumentAsync(
            string storedFileName,
            CancellationToken cancellationToken = default)
    {
        // 1. Filename missing ya invalid ho to reject karo
        if (!IsValidStoredFileName(storedFileName))
            return null;

        // 2. Extension check karo
        string extension = Path.GetExtension(storedFileName);

        bool isJpg = extension.Equals(
            ".jpg", StringComparison.OrdinalIgnoreCase);

        bool isPng = extension.Equals(
            ".png", StringComparison.OrdinalIgnoreCase);

        if (!isJpg && !isPng)
            return null;

        // 3. Sirf hamare GUID-generated filenames accept karo
        string name = Path.GetFileNameWithoutExtension(
            storedFileName);

        if (!Guid.TryParseExact(name, "N", out _))
            return null;

        // 4. DriverDocuments folder ka path create karo
        string fullPath = Path.Combine(
            _folder,
            storedFileName);

        // 5. File exist karti hai?
        if (!File.Exists(fullPath))
            return null;

        // 6. Image read karo
        byte[] bytes;

        try
        {
            bytes = await File.ReadAllBytesAsync(
                fullPath,
                cancellationToken);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }

        // 7. Content type select karo
        string contentType = isPng
            ? "image/png"
            : "image/jpeg";

        // 8. Actual image bytes return karo
        return (bytes, contentType);
    }

}
