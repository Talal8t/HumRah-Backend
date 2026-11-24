using fyp_humrah.BusinessLogic.Authentication;
using fyp_Humrah.DTOs.Authentication;
using Xunit;

namespace Humrah.Backend.Tests;

public class SignupContactTests
{
    [Theory]
    [InlineData("person@example.com", null, null)]
    [InlineData(null, "03001234567", null)]
    [InlineData(" ", "+92 300-1234567", null)]
    [InlineData(" person@example.com ", " ", null)]
    [InlineData("person@example.com", "03001234567", null)]
    [InlineData(null, null, "ContactRequired")]
    [InlineData("bad email", "03001234567", "InvalidEmail")]
    [InlineData("person@example.com", "12345", "InvalidPhone")]
    public void SignupRequiresOneValidContactAndValidatesBothWhenSupplied(
        string? email, string? phone, string? expectedError)
    {
        var request = new SignupRequestDto
        {
            EmailAddress = email, PhoneNumber = phone,
            FullName = "Demo Rider", Gender = "Male",
            Password = "TestOnly123!", ConfirmPassword = "TestOnly123!",
            EmergencyContacts =
            [
                new() { ContactName = "Demo Contact", PhoneNumber = "03007654321", Relationship = "Friend" }
            ]
        };

        var result = SignupBusinessLogic.Validate(request);

        if (expectedError == null)
            Assert.True(result.Succeeded);
        else
            Assert.Equal(expectedError, Assert.Single(result.Errors).Code);
    }
}
