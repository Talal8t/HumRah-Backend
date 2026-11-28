using Xunit;
namespace HumRah.Tests.Infrastructure;

public class SetupTests
{
    [Fact]
    public void TestDatabaseName_IsSeparate()
    {
        // Arrange: test database aur original naam alag hain.
        string productionName = "fyp_Humrah";
        string testName = "fyp_Humrah_Test";
        // Assert: sirf test project discovery ki sanity check hai.
        Assert.NotEqual(productionName, testName);
    }
}
