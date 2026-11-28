using fyp_Humrah.Services.Common.RideSharing;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace fyp_Humrah.Controllers;
[ApiController,Authorize(AuthenticationSchemes=JwtBearerDefaults.AuthenticationScheme)]
public class JourneySharingController(IRideSharingService sharing):ControllerBase
{
    [HttpPost("api/safety/rides/{rideId:int}/shares")]
    public async Task<IActionResult> Create(int rideId,CreateJourneyShareDto input)
    {
        Response.Headers.CacheControl="no-store";
        if(!int.TryParse(User.FindFirst("sub")?.Value,out int id)||id<=0)return Unauthorized();
        return Ok(await sharing.CreateAsync(id,rideId,input));
    }
    [HttpGet("api/safety/shares")]
    public async Task<IActionResult> List()
    {
        Response.Headers.CacheControl="no-store";
        if(!int.TryParse(User.FindFirst("sub")?.Value,out int id)||id<=0)return Unauthorized();
        return Ok(await sharing.ListAsync(id));
    }
    [HttpDelete("api/safety/shares/{shareId:int}")]
    public async Task<IActionResult> Revoke(int shareId)
    {
        if(!int.TryParse(User.FindFirst("sub")?.Value,out int id)||id<=0)return Unauthorized();
        await sharing.RevokeAsync(id,shareId);return NoContent();
    }
    [AllowAnonymous,HttpPost("api/safety/shared-journeys/read"),EnableRateLimiting("journey-share")]
    public async Task<IActionResult> Read(ReadJourneyShareDto input)
    {Response.Headers.CacheControl="no-store";Response.Headers["Referrer-Policy"]="no-referrer";return Ok(await sharing.ReadAsync(input.Token));}
    [AllowAnonymous,HttpGet("journey-share")]
    public ContentResult Viewer()
    {
        Response.Headers.CacheControl="no-store";Response.Headers["Referrer-Policy"]="no-referrer";
        Response.Headers["Content-Security-Policy"]="default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; connect-src 'self'; frame-ancestors 'none'; base-uri 'none'";
        return Content("""
<!doctype html><html><head><meta name="viewport" content="width=device-width, initial-scale=1"><title>HumRah journey</title></head><body><h1>HumRah shared journey</h1><p>Local network access is required. This does not contact emergency services.</p><pre id="state">Loading…</pre><script>
const token=new URLSearchParams(location.hash.slice(1)).get('token');history.replaceState(null,'',location.pathname);
async function read(){try{const r=await fetch('/api/safety/shared-journeys/read',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({token})});const data=await r.json();document.getElementById('state').textContent=JSON.stringify(data,null,2);if(r.status===410||r.status===404)clearInterval(timer);}catch{document.getElementById('state').textContent='Server unavailable. Check local network access.';}}
const timer=setInterval(read,10000);read();
</script></body></html>
""","text/html");
    }
}
