using fyp_Humrah.DTOs.Safety;
using fyp_Humrah.Services.Common.Emergency;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace fyp_Humrah.Controllers;
[ApiController,Route("api/safety"),Authorize(AuthenticationSchemes=JwtBearerDefaults.AuthenticationScheme)]
public class SafetyController(IEmergencyService service):ControllerBase
{
    private bool Identity(out int id)=>int.TryParse(User.FindFirst("sub")?.Value,out id)&&id>0;
    [HttpPost("rides/{rideId:int}/sos")]
    public async Task<IActionResult> Sos(int rideId,SosRequestDto input)=>Identity(out int id)?Ok(await service.SosAsync(id,rideId,input)):Unauthorized();
    [HttpPost("rides/{rideId:int}/issues")]
    public async Task<IActionResult> Report(int rideId,IssueRequestDto input)=>Identity(out int id)?Ok(await service.ReportAsync(id,rideId,input)):Unauthorized();
    [HttpGet("issues")]
    public async Task<IActionResult> MyIssues()=>Identity(out int id)?Ok(await service.GetReportsAsync(id)):Unauthorized();
}
