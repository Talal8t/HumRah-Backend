using fyp_humrah.BusinessLogic.Authentication;
using fyp_Humrah.DTOs.Authentication;
using Xunit;

namespace HumRah.Tests.Authentication;

public class SignupBusinessLogicTests
{
    internal static SignupRequestDto ValidRequest() => new()
    {
        EmailAddress = Guid.NewGuid().ToString("N") + "@example.test",
        Password = "Aa9!example",
        ConfirmPassword = "Aa9!example",
        FullName = "Synthetic User",
        Gender = "Male",
        EmergencyContacts = [new() { ContactName = "Contact", PhoneNumber = "03000000000", Relationship = "Sibling" }]
    };

    [Theory]
    [InlineData("03000000000", "+923000000000")]
    [InlineData(" +92 300-0000000 ", "+923000000000")]
    [InlineData("0300000000", null)]
    [InlineData("030000000000", null)]
    [InlineData("03000abc000", null)]
    [InlineData(null, null)]
    public void NormalizePhone_ReturnsCanonicalPhoneOrNull(string? input, string? expected)
    {
        // Act aur Assert: asli normalization ka result boundary se compare karna.
        Assert.Equal(expected, SignupBusinessLogic.NormalizePhone(input));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Validate_AcceptsContactOptions(bool email, bool phone)
    {
        // Arrange: har case mein sirf signup identifier ki choice badalti hai.
        var request = ValidRequest();
        if (!email) request.EmailAddress = null;
        if (phone) request.PhoneNumber = "03000000000";

        Assert.True(SignupBusinessLogic.Validate(request).Succeeded);
    }

    [Fact]
    public void SignupRejectsEquivalentEmergencyPhones()
    {
        var request = ValidRequest();
        request.EmergencyContacts.Add(new()
        {
            ContactName = "Second",
            PhoneNumber = "+92 300-0000000",
            Relationship = "Sibling"
        });
        Assert.Equal("DuplicateEmergencyContactPhone", Assert.Single(SignupBusinessLogic.Validate(request).Errors).Code);
    }

    [Fact]
    public void SignupRejectsFourthEmergencyContact()
    {
        var request = ValidRequest();
        for (int i = 1; i <= 3; i++)
            request.EmergencyContacts.Add(new() { ContactName = "Contact", PhoneNumber = $"0300000000{i}", Relationship = "Sibling" });

        Assert.Equal("ContactLimitReached", Assert.Single(SignupBusinessLogic.Validate(request).Errors).Code);
    }

    [Theory]
    [InlineData("missing", "ContactRequired")]
    [InlineData("email", "InvalidEmail")]
    [InlineData("phone", "InvalidPhone")]
    [InlineData("mismatch", "PasswordMismatch")]
    [InlineData("name", "InvalidProfile")]
    [InlineData("gender", "InvalidProfile")]
    [InlineData("contacts", "InvalidContacts")]
    [InlineData("contactPhone", "InvalidContacts")]
    [InlineData("malformedContactPhone", "InvalidContactPhone")]
    public void Validate_ReturnsExpectedError(string field, string code)
    {
        var request = ValidRequest();
        switch (field)
        {
            case "missing": request.EmailAddress = null; break;
            case "email": request.EmailAddress = "invalid"; break;
            case "phone": request.PhoneNumber = "123"; break;
            case "mismatch": request.ConfirmPassword = ""; break;
            case "name": request.FullName = " "; break;
            case "gender": request.Gender = ""; break;
            case "contacts": request.EmergencyContacts.Clear(); break;
            case "contactPhone": request.EmergencyContacts[0].PhoneNumber = ""; break;
            case "malformedContactPhone": request.EmergencyContacts[0].PhoneNumber = "123"; break;
        }
        var result = SignupBusinessLogic.Validate(request);
        Assert.False(result.Succeeded);
        Assert.Equal(code, Assert.Single(result.Errors).Code);
    }
}
