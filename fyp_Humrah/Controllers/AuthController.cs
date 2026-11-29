using fyp_Humrah.DTOs.Authentication;
using fyp_Humrah.Services.Authentication.Signup;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using fyp_Humrah.Services.Authentication.Jwt;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using fyp_Humrah.Services.Authentication.Login;
namespace fyp_Humrah.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {


        private readonly ISignupService _signupService;
        private readonly IJwtTokenService _jwtTokenService;
        private readonly ILoginService _loginService;
        private readonly fyp_Humrah.Services.Authentication.Sessions.AuthSessionService? _sessions;


        public AuthController(
            ISignupService signupService,
            IJwtTokenService jwtTokenService,
            ILoginService loginService,
            fyp_Humrah.Services.Authentication.Sessions.AuthSessionService? sessions=null)
        {
            _signupService = signupService;
            _jwtTokenService = jwtTokenService;
            _loginService = loginService;
            _sessions=sessions;
        }




        [AllowAnonymous]
        [HttpPost("signup")]
        public async Task<IActionResult> Signup(
            [FromBody] SignupRequestDto request)
        {
            var result = await _signupService.SignupAsync(request);


            if (!result.IdentityResult.Succeeded)
            {
                var errors = result.IdentityResult.Errors;

                bool isDuplicate = errors.Any(e =>//check from identity result code is part of identiyresult
                    e.Code == "DuplicateEmail" ||
                    e.Code == "DuplicatePhone" ||
                    e.Code == "DuplicateContact");

                if (isDuplicate)
                {
                    return Conflict(new
                    {
                        Message = "Email or phone is already registered."
                    });
                }

                return BadRequest(new
                {
                    Message = "Signup failed",
                    Errors = errors.Select(e => new
                    {
                        e.Code,
                        e.Description
                    })
                });
            }


            if (result.UserId is not int userId)
            {
                return StatusCode(500, new
                {
                    Message = "Signup result is missing UserId."
                });
            }

            Response.Headers.CacheControl="no-store";
            if(_sessions?.Enabled==true)
            {
                try {return Ok(await _sessions.IssueAsync(userId,request.Password));}
                catch(Exception)
                {
                    // Account aur contacts commit ho chukay hain: ambiguous signup failure nahi bhejna.
                    HttpContext.RequestServices.GetService<ILogger<AuthController>>()?.LogWarning(
                        "Account {UserId} created; session unavailable. TraceId {TraceId}",userId,HttpContext.TraceIdentifier);
                    return StatusCode(201,new{message="Account created. Sign in to start a session.",userId,accountCreated=true,requiresLogin=true,code="session_unavailable"});
                }
            }
            string token = _jwtTokenService.GenerateToken(userId);

            return Ok(new
            {
                Message = "Account created successfully",
                UserId = userId,
                AccessToken = token,
                TokenType = "Bearer"
            });
        }

        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        [HttpGet("me")]
        public IActionResult GetCurrentUser()
        {
            string? userId = User.FindFirst("sub")?.Value;

            return Ok(new
            {
                Message = "JWT is valid",
                UserId = userId
            });
        }


        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login(
            [FromBody] LoginRequestDto request)
        {
            var result = await _loginService.LoginAsync(request);

            if (!result.Result.Succeeded)
            {
                return Unauthorized(new
                {
                    Message = "Invalid email/phone or password."
                });
            }

            if (result.UserId is not int userId)
            {
                return StatusCode(500, new
                {
                    Message = "Unable to complete login."
                });
            }

            Response.Headers.CacheControl = "no-store";
            if (_sessions?.Enabled == true) return Ok(await _sessions.IssueAsync(userId, request.Password, request.DeviceLabel));
            string token = _jwtTokenService.GenerateToken(userId);

            return Ok(new
            {
                Message = "Login successful",
                UserId = userId,
                AccessToken = token,
                TokenType = "Bearer"
            });
        }    
    }
}