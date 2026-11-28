using System.ComponentModel.DataAnnotations;
using fyp_humrah.BusinessLogic.Authentication;

namespace fyp_Humrah.DTOs.Profile;

public sealed class PakistaniEmergencyPhoneAttribute : ValidationAttribute
{
    public PakistaniEmergencyPhoneAttribute() : base("Enter a valid Pakistani mobile number.") { }

    public override bool IsValid(object? value) =>
        value is string phone && SignupBusinessLogic.NormalizePhone(phone) != null;
}
