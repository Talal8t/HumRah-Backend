using fyp_Humrah.Services.FileStorage;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace HumRah.Tests.Mapping;

public class Batch02PrivateStorageTests
{
    [Fact]
    public async Task DocumentReadRejectsPathsAndHandlesMissingFile()
    {
        // Private folder ke bahar sirf apni synthetic fixture rakho.
        string root = Directory.CreateTempSubdirectory("humrah-private-").FullName;
        string parent = Path.Combine(root, "PrivateUploads");
        var storage = new PrivateFileStorageService(new FixtureEnvironment(root));
        string name = Guid.NewGuid().ToString("N") + ".png";
        string outside = Path.Combine(parent, name);
        await File.WriteAllBytesAsync(outside, [1, 2, 3]);
        try
        {
            Assert.True(await storage.ReadDriverDocumentAsync(name) is null, "Missing document must return no bytes.");
            Assert.True(await storage.ReadDriverDocumentAsync(Path.Combine("..", name)) is null, "Directory segments must be rejected.");
            Assert.True(await storage.ReadDriverDocumentAsync(outside) is null, "Absolute inputs must be rejected.");
        }
        finally
        {
            File.Delete(outside);
            Directory.Delete(Path.Combine(parent, "DriverDocuments"));
            Directory.Delete(Path.Combine(parent, "ProfilePhotos"));
            Directory.Delete(parent);
            Directory.Delete(root);
        }
    }

    private sealed class FixtureEnvironment(string root) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "StorageFixture";
        public string ApplicationName { get; set; } = "HumRah.Tests";
        public string ContentRootPath { get; set; } = root;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
