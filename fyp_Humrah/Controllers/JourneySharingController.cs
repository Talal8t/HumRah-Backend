using fyp_Humrah.Services.Common.RideSharing;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace fyp_Humrah.Controllers;

[ApiController, Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class JourneySharingController(IRideSharingService sharing) : ControllerBase
{
    [HttpPost("api/safety/rides/{rideId:int}/shares")]
    public async Task<IActionResult> Create(int rideId, CreateJourneyShareDto input)
    {
        Response.Headers.CacheControl = "no-store";
        if (!int.TryParse(User.FindFirst("sub")?.Value, out int id) || id <= 0) return Unauthorized();
        return Ok(await sharing.CreateAsync(id, rideId, input));
    }
    [HttpGet("api/safety/shares")]
    public async Task<IActionResult> List()
    {
        Response.Headers.CacheControl = "no-store";
        if (!int.TryParse(User.FindFirst("sub")?.Value, out int id) || id <= 0) return Unauthorized();
        return Ok(await sharing.ListAsync(id));
    }
    [HttpDelete("api/safety/shares/{shareId:int}")]
    public async Task<IActionResult> Revoke(int shareId)
    {
        if (!int.TryParse(User.FindFirst("sub")?.Value, out int id) || id <= 0) return Unauthorized();
        await sharing.RevokeAsync(id, shareId); return NoContent();
    }
    [AllowAnonymous, HttpPost("api/safety/shared-journeys/read"), EnableRateLimiting("journey-share")]
    public async Task<IActionResult> Read(ReadJourneyShareDto input)
    { Response.Headers.CacheControl = "no-store"; Response.Headers["Referrer-Policy"] = "no-referrer"; return Ok(await sharing.ReadAsync(input.Token)); }
    [AllowAnonymous, HttpGet("journey-share")]
    public ContentResult Viewer()
    {
        Response.Headers.CacheControl = "no-store"; Response.Headers["Referrer-Policy"] = "no-referrer";
        Response.Headers["Content-Security-Policy"] = "default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; connect-src 'self'; frame-ancestors 'none'; base-uri 'none'";
        return Content("""
<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>HumRah shared journey</title>
<style>
* { box-sizing: border-box; }
body { margin: 0; background: #fff4e8; color: #161514; font: 16px/1.5 system-ui, sans-serif; }
main { max-width: 480px; margin: auto; padding: 24px 18px; }
header { text-align: center; margin-bottom: 24px; }
h1 { margin: 0; font-size: 32px; }
h1 span { color: #e86a2a; }
h2 { margin: 0 0 12px; font-size: 19px; }
p { margin: 8px 0; }
.card { background: white; border: 1px solid #e2dfda; border-radius: 16px; padding: 18px; margin-bottom: 14px; }
.muted { color: #6e6c68; font-size: 14px; }
.line { display: flex; flex-wrap: wrap; justify-content: space-between; gap: 4px 12px; margin: 9px 0; }
.line strong { overflow-wrap: anywhere; }
#message { color: #704016; }
footer { text-align: center; font-size: 13px; color: #6e6c68; }
[hidden] { display: none !important; }
</style>
</head>
<body>
<main>
<header><h1>Hum<span>Rah</span></h1><p class="muted">Shared journey</p></header>
<section class="card" aria-live="polite"><h2 id="message">Loading journey...</h2><p id="connection" class="muted">Checking the sharing link.</p></section>
<section id="details" hidden>
<div class="card">
<h2>Journey details</h2>
<div class="line"><span>Ride status</span><strong id="ride"></strong></div>
<div class="line"><span>Shared by</span><strong id="role"></strong></div>
<div class="line" id="bookingRow"><span>Booking status</span><strong id="booking"></strong></div>
<div class="line"><span>Link expiry (PKT)</span><strong id="expiry"></strong></div>
</div>
<div class="card">
<h2>Last received location</h2>
<p id="coordinates"></p>
<p id="captured" class="muted"></p>
<p id="notice" class="muted"></p>
</div>
</section>
<footer>Local network access is required. This does not contact emergency services.</footer>
</main>
<script>
// Token sirf URL fragment se lo. Isay logs ya permanent storage mein mat rakho.
let token = new URLSearchParams(location.hash.slice(1)).get('token');
history.replaceState(null, '', location.pathname);
const el = id => document.getElementById(id);
let timer;
let stopped = false;
let reading = false;
let controller;

function clearDetails() {
    el('details').hidden = true;
    for (const id of ['ride', 'role', 'booking', 'expiry', 'coordinates', 'captured', 'notice']) {
        el(id).textContent = '';
    }
}

function showMessage(title, detail) {
    clearDetails();
    el('message').textContent = title;
    el('connection').textContent = detail;
}

function stop(title, detail) {
    stopped = true;
    token = null;
    clearTimeout(timer);
    showMessage(title, detail);
}

// SQL datetime UTC ho sakti hai magar offset serialize na hua ho.
function formatDate(value) {
    if (typeof value !== 'string' || !value.trim()) return 'Unavailable';
    const text = value.trim();
    const date = new Date(/(Z|[+-]\d{2}:?\d{2})$/i.test(text) ? text : text + 'Z');
    if (Number.isNaN(date.getTime())) return 'Unavailable';
    return date.toLocaleString('en-GB', { timeZone: 'Asia/Karachi' });
}

function display(data) {
    // Sirf backend se milne wali permitted information show karo.
    if (!data || !['Scheduled', 'InProgress'].includes(data.rideStatus) ||
        !['Driver', 'Rider'].includes(data.ownerRole)) {
        showMessage('Journey unavailable', 'Unable to confirm journey information.');
        return;
    }
    el('ride').textContent = data.rideStatus === 'InProgress' ? 'In progress' : 'Scheduled';
    el('role').textContent = data.ownerRole;
    el('bookingRow').hidden = data.bookingStatus == null;
    el('booking').textContent = data.bookingStatus === 'PickedUp' ? 'Picked up' : (data.bookingStatus || '');
    el('expiry').textContent = formatDate(data.expiresAt);
    const hasLocation = Number.isFinite(data.latitude) && Number.isFinite(data.longitude) &&
        Math.abs(data.latitude) <= 90 && Math.abs(data.longitude) <= 180;
    el('coordinates').textContent = hasLocation
        ? `Latitude: ${data.latitude.toFixed(6)} | Longitude: ${data.longitude.toFixed(6)}`
        : 'Location unavailable, stale or not shared.';
    el('captured').textContent = hasLocation ? 'Captured (PKT): ' + formatDate(data.capturedAt) : '';
    el('notice').textContent = hasLocation ? 'Last received location, not guaranteed real-time.' : '';
    el('details').hidden = false;
    el('message').textContent = 'Journey information available';
    el('connection').textContent = 'Refreshes approximately every 10 seconds while this page is visible.';
}

async function read() {
    if (stopped || reading || document.hidden) return;
    if (!token || token.length > 128) {
        stop('Invalid sharing link', 'Open the original link from the sender.');
        return;
    }
    reading = true;
    controller = new AbortController();
    const timeout = setTimeout(() => controller.abort(), 10000);
    try {
        const response = await fetch('/api/safety/shared-journeys/read', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ token }),
            cache: 'no-store',
            credentials: 'omit',
            signal: controller.signal
        });
        if (response.status === 404 || response.status === 410 || response.status === 400) {
            stop('Sharing link unavailable', 'The link is invalid, expired, revoked or the journey has ended.');
        } else if (response.status === 429) {
            showMessage('Refresh temporarily limited', 'Please wait. The page will try again.');
        } else if (!response.ok) {
            showMessage('Journey unavailable', 'Check the server connection. The page will try again.');
        } else {
            const data = await response.json();
            if (!document.hidden && !stopped && !controller.signal.aborted) display(data);
        }
    } catch (_) {
        if (!stopped && !document.hidden) {
            showMessage('Server unavailable', 'Check local network access. The page will try again.');
        }
    } finally {
        clearTimeout(timeout);
        reading = false;
        controller = null;
        // Aik request complete hone ke baad hi next refresh schedule karo.
        if (!stopped && !document.hidden) timer = setTimeout(read, 10000);
    }
}

document.addEventListener('visibilitychange', () => {
    clearTimeout(timer);
    if (document.hidden) {
        if (controller) controller.abort();
        showMessage('Updates paused', 'Return to this page to refresh journey information.');
    } else if (!stopped) {
        read();
    }
});
window.addEventListener('pagehide', () => {
    clearTimeout(timer);
    if (controller) controller.abort();
    stop('Sharing page closed', 'Open the original link again.');
});
read();
</script>
</body>
</html>
""", "text/html");
    }
}
