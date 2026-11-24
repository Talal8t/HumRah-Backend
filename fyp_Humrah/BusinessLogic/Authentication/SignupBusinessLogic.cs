using fyp_Humrah.DTOs.Authentication;
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace fyp_humrah.BusinessLogic.Authentication;

public static class SignupBusinessLogic
{
    public static IdentityResult Validate(SignupRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.EmailAddress) &&
            string.IsNullOrWhiteSpace(request.PhoneNumber))
            return Fail("ContactRequired", "Email or phone is required.");

        if (!string.IsNullOrWhiteSpace(request.EmailAddress) &&
            (request.EmailAddress.Trim().Length > 256 ||
             request.EmailAddress.Trim().Any(char.IsWhiteSpace) ||
             !new EmailAddressAttribute().IsValid(request.EmailAddress.Trim())))
            return Fail("InvalidEmail", "Invalid email address.");

        if (!string.IsNullOrWhiteSpace(request.PhoneNumber) &&
            NormalizePhone(request.PhoneNumber) == null)
            return Fail("InvalidPhone", "Enter a valid Pakistani mobile number.");

        if (request.Password != request.ConfirmPassword)
            return Fail("PasswordMismatch", "Passwords do not match.");

        if (string.IsNullOrWhiteSpace(request.FullName) ||
            string.IsNullOrWhiteSpace(request.Gender))
            return Fail("InvalidProfile", "Full name and gender are required.");

        if (request.EmergencyContacts == null ||
            request.EmergencyContacts.Count == 0 ||
            request.EmergencyContacts.Any(c =>
                c == null ||
                string.IsNullOrWhiteSpace(c.ContactName) ||
                string.IsNullOrWhiteSpace(c.PhoneNumber) ||
                string.IsNullOrWhiteSpace(c.Relationship)))
            return Fail("InvalidContacts", "At least one complete emergency contact is required.");

        return IdentityResult.Success;
    }

    private static IdentityResult Fail(string code, string message)
    {
        return IdentityResult.Failed(new IdentityError
        {
            Code = code,
            Description = message
        });
    }

    public static string? NormalizePhone(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return null;

        string phone = input.Trim()
            .Replace(" ", "")
            .Replace("-", "");

        if (Regex.IsMatch(phone, @"^03[0-9]{9}$"))
            return "+92" + phone[1..];

        if (Regex.IsMatch(phone, @"^\+923[0-9]{9}$"))
            return phone;

        return null;
    }

}
