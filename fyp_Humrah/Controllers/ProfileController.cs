using fyp_Humrah.DTOs.Profile;
using fyp_Humrah.Services.UserManagement.Profile;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace fyp_Humrah.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes =JwtBearerDefaults.AuthenticationScheme)]
    public class ProfileController : ControllerBase
    {
        private readonly IProfileService _profileService;
        public ProfileController(IProfileService profileService)
        {
            _profileService = profileService;
        }

        [HttpGet("me")]
        public async Task<IActionResult> GetMyProfile()
        {
            string? userIdClaim = User.FindFirst("sub")?.Value;

            if (!int.TryParse(userIdClaim, out int userId))
                return Unauthorized();

            var profile =
                await _profileService.GetMyProfileAsync(userId);

            if (profile == null)
                return NotFound(new
                {
                    Message = "Profile not found."
                });

            return Ok(profile);
        }


        [HttpGet("mode")]
        public async Task<IActionResult> GetMode()
        {
            if (!int.TryParse(User.FindFirst("sub")?.Value, out int userId))
                return Unauthorized();

            return Ok(new { Mode = await _profileService.GetModeAsync(userId) });
        }

        [HttpPut("mode")]
        public async Task<IActionResult> UpdateMode([FromBody] UpdateModeDto request)
        {
            if (!int.TryParse(User.FindFirst("sub")?.Value, out int userId))
                return Unauthorized();

            var result = await _profileService.ChangeModeAsync(userId, request.Mode);
            return result switch
            {
                ModeChangeResult.Updated => NoContent(),
                ModeChangeResult.InvalidMode => BadRequest(new { Message = "Mode must be Rider or Driver." }),
                ModeChangeResult.ActiveJourney => Conflict(new { Message = "Finish your active journey before changing mode." }),
                _ => NotFound()
            };
        }

        [HttpPut("personal")]
        public async Task<IActionResult> UpdatePersonalInfo([FromBody] UpdatePersonalInfoDto request)
        {
            string? claim = User.FindFirst("sub")?.Value;

            if (!int.TryParse(claim, out int userId))
                return Unauthorized();

            if (string.IsNullOrWhiteSpace(request.FullName))
                return BadRequest(new
                {
                    Message = "Full name is required."
                });

            bool updated = await _profileService
                .UpdatePersonalInfoAsync(userId, request);

            if (!updated)
                return NotFound(new
                {
                    Message = "User not found."
                });

            return NoContent();
        }

        [HttpGet("emergency-contacts")]
        public async Task<IActionResult> GetEmergencyContacts()
        {
            string? claim = User.FindFirst("sub")?.Value;

            if (!int.TryParse(claim, out int userId))
                return Unauthorized();

            var contacts =
                await _profileService.GetEmergencyContactsAsync(userId);

            return Ok(contacts);
        }

        [HttpPost("emergency-contacts")]
        public async Task<IActionResult> AddEmergencyContact(
            [FromBody] AddEmergencyContactDto request)
        {
            string? claim = User.FindFirst("sub")?.Value;

            if (!int.TryParse(claim, out int userId))
                return Unauthorized();

            var result = await _profileService
                .AddEmergencyContactAsync(userId, request);

            if (result.Error == "ContactLimitReached")
            {
                return Conflict(new
                {
                    Message = "Maximum 3 emergency contacts are allowed."
                });
            }

            if (result.Error == "UserNotFound")
                return NotFound(new
                {
                    Message = "User not found."
                });

            if (result.Error == "DuplicatePhone")
                return Conflict(new
                {
                    Message = "Emergency contact already exists."
                });

            return Created(
                $"/api/profile/emergency-contacts/{result.ContactId}",
                new { result.ContactId });
        }

        [HttpPut("emergency-contacts/{contactId:int}")]
        public async Task<IActionResult> UpdateEmergencyContact(
            int contactId,
            [FromBody] AddEmergencyContactDto request)
        {
            if (!int.TryParse(User.FindFirst("sub")?.Value, out int userId))
                return Unauthorized();

            var result = await _profileService
                .UpdateEmergencyContactAsync(userId, contactId, request);

            return ContactResponse(result);
        }

        [HttpDelete("emergency-contacts/{contactId:int}")]
        public async Task<IActionResult> DeleteEmergencyContact(
            int contactId)
        {
            if (!int.TryParse(User.FindFirst("sub")?.Value, out int userId))
                return Unauthorized();

            var result = await _profileService
                .DeleteEmergencyContactAsync(userId, contactId);

            return ContactResponse(result);
        }

        [HttpPatch("emergency-contacts/{contactId:int}/primary")]
        public async Task<IActionResult> SetPrimaryEmergencyContact(
            int contactId)
        {
            if (!int.TryParse(User.FindFirst("sub")?.Value, out int userId))
                return Unauthorized();

            var result = await _profileService
                .SetPrimaryEmergencyContactAsync(userId, contactId);

            return ContactResponse(result);
        }

        // Shared HTTP response handling
        private IActionResult ContactResponse(ContactChangeResult result)
        {
            return result switch
            {
                ContactChangeResult.Success =>
                    NoContent(),

                ContactChangeResult.NotFound =>
                    NotFound(new { Message = "Contact not found." }),

                ContactChangeResult.DuplicatePhone =>
                    Conflict(new { Message = "Phone already exists." }),

                ContactChangeResult.LastContact =>
                    Conflict(new
                    {
                        Message = "At least one emergency contact is required."
                    }),

                _ => StatusCode(500)
            };
        }

        [HttpPut("email")]
        public async Task<IActionResult> UpdateEmail(
            [FromBody] UpdateEmailDto request)
        {
            // 1. JWT se UserId lo
            if (!int.TryParse(
                User.FindFirst("sub")?.Value,
                out int userId))
            {
                return Unauthorized();
            }

            // 2. Service ko call karo
            var result = await _profileService
                .UpdateEmailAsync(userId, request);

            // 3. Result ke according response
            return result switch
            {
                EmailUpdateResult.Updated =>
                    NoContent(),

                EmailUpdateResult.UserNotFound =>
                    NotFound(),

                EmailUpdateResult.WrongPassword =>
                    BadRequest(new
                    {
                        Message = "Incorrect current password."
                    }),

                EmailUpdateResult.SameEmail =>
                    BadRequest(new
                    {
                        Message = "New email is same as current email."
                    }),

                EmailUpdateResult.EmailAlreadyUsed =>
                    Conflict(new
                    {
                        Message = "Email already registered."
                    }),

                _ => StatusCode(500, new
                {
                    Message = "Email update failed."
                })
            };
        }


        [HttpPut("phone")]
        public async Task<IActionResult> UpdatePhoneNumber(
            [FromBody] UpdatePhoneNumberDto request)
        {
            if (!int.TryParse(
                User.FindFirst("sub")?.Value,
                out int userId))
            {
                return Unauthorized();
            }

            var result = await _profileService
                .UpdatePhoneNumberAsync(userId, request);

            return result switch
            {
                PhoneUpdateResult.Updated =>
                    NoContent(),

                PhoneUpdateResult.UserNotFound =>
                    NotFound(),

                PhoneUpdateResult.WrongPassword =>
                    BadRequest(new
                    {
                        Message = "Incorrect current password."
                    }),

                PhoneUpdateResult.SamePhone =>
                    BadRequest(new
                    {
                        Message = "Phone number is unchanged."
                    }),

                PhoneUpdateResult.PhoneAlreadyUsed =>
                    Conflict(new
                    {
                        Message = "Phone number already registered."
                    }),

                _ => StatusCode(500, new
                {
                    Message = "Could not update phone number."
                })
            };
        }
        [HttpPost("email")]
        public async Task<IActionResult> AddEmail([FromBody] UpdateEmailDto request)
        {
            if (!int.TryParse(User.FindFirst("sub")?.Value, out int userId))
                return Unauthorized();
            var result = await _profileService.AddEmailAsync(userId, request);

            return result switch
            {
                EmailUpdateResult.Updated =>
                    NoContent(),

                EmailUpdateResult.EmailAlreadyPresent =>
                    Conflict(new
                    {
                        Message = "Email already exists. Use Update Email."
                    }),

                EmailUpdateResult.EmailAlreadyUsed =>
                    Conflict(new
                    {
                        Message = "Email is already registered."
                    }),

                EmailUpdateResult.WrongPassword =>
                    BadRequest(new
                    {
                        Message = "Incorrect current password."
                    }),

                EmailUpdateResult.UserNotFound =>
                    NotFound(),

                _ => StatusCode(500)
            };

        }

        [HttpPost("phone")]
        public async Task<IActionResult> AddPhone(
            [FromBody] UpdatePhoneNumberDto request)
        {
            if (!int.TryParse(
                User.FindFirst("sub")?.Value, out int userId))
                return Unauthorized();

            var result = await _profileService
                .AddPhoneNumberAsync(userId, request);

            return result switch
            {
                PhoneUpdateResult.Updated =>
                    NoContent(),

                PhoneUpdateResult.PhoneAlreadyPresent =>
                    Conflict(new
                    {
                        Message = "Phone already exists. Use Update Phone."
                    }),

                PhoneUpdateResult.PhoneAlreadyUsed =>
                    Conflict(new
                    {
                        Message = "Phone number already registered."
                    }),

                PhoneUpdateResult.WrongPassword =>
                    BadRequest(new
                    {
                        Message = "Incorrect current password."
                    }),

                PhoneUpdateResult.UserNotFound =>
                    NotFound(),

                _ => StatusCode(500)
            };
        }

        [HttpPut("password")]
        public async Task<IActionResult> ChangePassword(
            [FromBody] ChangePasswordDto request)
        {
            // 1. JWT se logged-in UserId lo
            if (!int.TryParse(
                User.FindFirst("sub")?.Value,
                out int userId))
            {
                return Unauthorized();
            }

            // 2. Service call karo
            var result = await _profileService
                .ChangePasswordAsync(userId, request);

            // 3. Result ke mutabiq response return karo
            return result switch
            {
                PasswordChangeResult.Success =>
                    NoContent(),

                PasswordChangeResult.UserNotFound =>
                    NotFound(new
                    {
                        Message = "User not found."
                    }),

                PasswordChangeResult.WrongCurrentPassword =>
                    BadRequest(new
                    {
                        Message = "Current password is incorrect."
                    }),

                PasswordChangeResult.WeakPassword =>
                    BadRequest(new
                    {
                        Message = "New password does not meet password requirements."
                    }),

                _ => StatusCode(500, new
                {
                    Message = "Password update failed."
                })
            };
        }

        [HttpPut("photo")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(3_000_000)]
        public async Task<IActionResult> UploadProfilePhoto(
            [FromForm] IFormFile? image)
        {
            // JWT se UserId retrieve karo
            if (!int.TryParse(
                User.FindFirst("sub")?.Value, out int userId))
                return Unauthorized();

            // Service method call karo
            var result = await _profileService
                .UploadProfilePhotoAsync(userId, image);

            return result switch
            {
                ProfilePhotoUploadResult.Success =>
                    Ok(new
                    {
                        Message = "Profile photo updated.",
                        ProfileImageUrl = "/api/profile/photo"
                    }),

                ProfilePhotoUploadResult.UserNotFound =>
                    NotFound(),

                ProfilePhotoUploadResult.FileTooLarge =>
                    BadRequest(new
                    {
                        Message = "Maximum photo size is 2 MB."
                    }),

                ProfilePhotoUploadResult.InvalidFile =>
                    BadRequest(new
                    {
                        Message = "Only valid JPG/PNG images are allowed."
                    }),

                _ => StatusCode(500)
            };
        }

        [HttpGet("photo")]
        public async Task<IActionResult> GetProfilePhoto()
        {
            if (!int.TryParse(
                User.FindFirst("sub")?.Value, out int userId))
                return Unauthorized();

            var photo = await _profileService
                .GetProfilePhotoAsync(userId);

            if (photo == null)
                return NotFound();

            Response.Headers["Cache-Control"] = "no-store";

            return File(photo.Content, photo.ContentType);
        }



        [HttpGet("rider/preferences")]
        public async Task<IActionResult> GetRiderPreferences()
        {
            if (!int.TryParse(
                User.FindFirst("sub")?.Value,
                out int userId))
                return Unauthorized();

            var result = await _profileService
                .GetRiderPreferencesAsync(userId);

            return Ok(result);
        }

        [HttpPut("rider/preferences")]
        public async Task<IActionResult> SaveRiderPreferences(
            [FromBody] SaveRiderPreferencesDto request)
        {
            if (!int.TryParse(
                User.FindFirst("sub")?.Value,
                out int userId))
                return Unauthorized();

            var result = await _profileService
                .SaveRiderPreferencesAsync(userId, request);

            return result switch
            {
                RiderPreferenceResult.Success =>
                    NoContent(),

                RiderPreferenceResult.UserNotFound =>
                    NotFound(),

                RiderPreferenceResult.InvalidPreference =>
                    BadRequest(new
                    {
                        Message = "Invalid rider preferences."
                    }),

                _ => StatusCode(500)
            };
        }

        [HttpGet("driver/preferences")]
        public async Task<IActionResult> GetDriverPreferences()
        {
            // JWT se user ID retrieve karo
            if (!int.TryParse(
                User.FindFirst("sub")?.Value, out int userId))
                return Unauthorized();

            var preferences = await _profileService
                .GetDriverPreferencesAsync(userId);

            return Ok(preferences);
        }

        [HttpPut("driver/preferences")]
        public async Task<IActionResult> SaveDriverPreferences(
            [FromBody] SaveDriverPreferencesDto request)
        {
            // JWT se logged-in user retrieve karo
            if (!int.TryParse(
                User.FindFirst("sub")?.Value, out int userId))
                return Unauthorized();

            var result = await _profileService
                .SaveDriverPreferencesAsync(userId, request);

            return result switch
            {
                DriverPreferenceResult.Success =>
                    NoContent(),

                DriverPreferenceResult.UserNotFound =>
                    NotFound(),

                DriverPreferenceResult.InvalidPreference =>
                    BadRequest(new
                    {
                        Message = "Invalid driver preferences."
                    }),

                _ => StatusCode(500)
            };
        }
        [HttpGet("driver/journey-preferences")]
        public async Task<IActionResult> GetDriverJourneyPreferences()
        {
            // JWT se logged-in driver ki ID lo
            if (!int.TryParse(
                User.FindFirst("sub")?.Value, out int userId))
            {
                return Unauthorized();
            }

            // Current journey ke available preferences lo
            var preferences = await _profileService
                .GetDriverJourneyPreferencesAsync(userId);

            return Ok(preferences);
        }


    }


}
