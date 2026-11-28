# Pre-implementation impact review

Overall REVISE. No schema changes or application modifications were executed in this review.

Live SQL metadata confirmed READ_COMMITTED_SNAPSHOT is OFF and snapshot isolation is OFF. The restricted test principal lacks database backup permission. Provisioning account restore permissions and a backup/restore drill remain BLOCKED.

## Statement review

05 REVISE: serialize seed execution, verify existing code/type consistency, approve music/pets Boolean semantics. 06 REVISE: verify filtered active-state predicate compilation and equivalent existing index definitions. 07 REVISE: confirm rejoin updates the existing member row and reinvitation retains history. 08 REVISE: add refresh self-rotation prevention, service-enforced session lifetime, saved stop schema/count and record limits. Recovery requires high-entropy secrets and attempt controls. 09 REVISE: preserve nullable legacy vehicle type and unlinked photos; new vehicle documents require owner-safe association. 10 SAFE with conditions: only unambiguous owned registration backfill, with association audit before execution. 11 REVISE: compare equivalent indexes and enforce retry content/booking checks before idempotent return. 12 SAFE read-only: align nullable preflight predicates exactly with each index. 13 REVISE: expand to every type, default, trusted FK and index definition. 14 BLOCKED: consistent database and private-file backup and a restore drill must be verified.

Every write proposal defaults to denied and checks fyp_Humrah_Test. 08 and 09 are one-time scripts. Separate commits mean the bundle is not atomic. Recommended order after revision and approval is 12, consistent backup, 08, 09, audited 10, 06, 07, 11, serialized 05, expanded 13. Existing UserPreference PK and Notification filtered unique key must not be duplicated.

## Compatibility and concurrency

Keep unknown VehicleType NULL. Preserve verified legacy vehicles until an actual eligibility defect is established. Never infer ambiguous photo ownership. Existing DriverVerification submission blocks approved users/documents and cannot serve as standalone replacement-vehicle registration. Future add must validate personal documents independently of aggregate DriverVerified. Preserve historical vehicle access and registration uniqueness; removed registration reuse requires an explicit policy. Natural licence expiry restricts new operations while safe cancellation and history remain available.

Profile mode switch locks User then reads rides. Lifecycle start locks RideShare then participant Users. With locking READ COMMITTED this is a potential deadlock cycle. New vehicle mutation and eligibility code must not add User-to-RideShare inversions. Group operations acquire group before ride; acceptance rechecks membership under those locks. Propose a common participant gate before ride locks, sorted user IDs, followed by discovery revalidation. Stress publication/deactivation, last-two-vehicle removal, document/acceptance, mode/start and member removal/acceptance. One passing race is insufficient evidence.

JWT currently uses integer sub, jti and database user validation without session identity. Preserve issuer/audience/time and optional-email logic. Define explicit legacy token cutover and coordinate Flutter and runners. Signup, contacts, session and initial refresh need one enlisted transaction. Session revocation must stop existing SignalR delivery and invocation as well as new connections; expiry closure alone is insufficient. Password changes and recovery revoke sessions; mode switching does not.

Use at least 32 random bytes for recovery and refresh credentials and persist hashes only. SHA-256 does not protect predictable short PINs. Consume recovery atomically with Identity reset and session revocation, use generic responses and bounded attempts. Failed weak-password resets must not consume the code. No identification-only recovery.

Saved records remain optional and owned solely by User. Require coordinate validation, five-stop JSON shape and configurable limits in services. Driver profile music/pets values must not be assumed to become strict JourneyPreference agreements automatically. Review null defaults and compromise flags.

Malformed legacy contacts do not block valid sibling edits. Removal reduces excessive counts while preserving one contact. Existing account locking protects primary changes. No legacy rewrite is authorized.

Database restore alone cannot recover private files. Preserve matching database/files and API version. Distinguish uncommitted rollback, committed schema reversal and restore. Do not execute proposed scripts until revisions and exact individual approvals are complete.

## Required regression

Authentication cutover, rotation/replay/device isolation, password reset and live hub revocation; vehicle legacy eligibility, replacement, in-use removal races and licence expiry; document ownership and failed file replacement; seat release, request history and member rejoin; strict preference and normalized contact correction; message replay/content conflict and notification atomicity; saved ownership/limits and restoration drill.

## Dependency inventory

Each entry includes path, line, enclosing declaration candidate and source behavior. Models require mapping changes; DTO/controllers require API compatibility checks; each service requires the feature-specific changes and regressions described above. This inventory is textual dependency evidence. Declaration candidates may include multiline methods or nested expressions.
D:\fyp_Humrah\fyp_Humrah\Program.cs:11 | type initialization | using fyp_Humrah.Services.Authentication.Jwt;
D:\fyp_Humrah\fyp_Humrah\Program.cs:15 | type initialization | using fyp_Humrah.Services.Booking.RideRequest;
D:\fyp_Humrah\fyp_Humrah\Program.cs:21 | type initialization | using fyp_Humrah.Services.DriverDocuments;
D:\fyp_Humrah\fyp_Humrah\Program.cs:36 | type initialization | using Microsoft.AspNetCore.Authentication.JwtBearer;
D:\fyp_Humrah\fyp_Humrah\Program.cs:97 | type initialization | builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
D:\fyp_Humrah\fyp_Humrah\Program.cs:98 | type initialization | //jwt authentication register
D:\fyp_Humrah\fyp_Humrah\Program.cs:101 | type initialization | var jwtKey = builder.Configuration["Jwt:Key"]
D:\fyp_Humrah\fyp_Humrah\Program.cs:103 | type initialization | "JWT key is missing."
D:\fyp_Humrah\fyp_Humrah\Program.cs:110 | type initialization | JwtBearerDefaults.AuthenticationScheme;
D:\fyp_Humrah\fyp_Humrah\Program.cs:113 | type initialization | JwtBearerDefaults.AuthenticationScheme;
D:\fyp_Humrah\fyp_Humrah\Program.cs:115 | type initialization | .AddJwtBearer(options =>
D:\fyp_Humrah\fyp_Humrah\Program.cs:117 | type initialization | options.MapInboundClaims = false;
D:\fyp_Humrah\fyp_Humrah\Program.cs:123 | type initialization | ValidIssuer = builder.Configuration["Jwt:Issuer"],
D:\fyp_Humrah\fyp_Humrah\Program.cs:126 | type initialization | ValidAudience = builder.Configuration["Jwt:Audience"],
D:\fyp_Humrah\fyp_Humrah\Program.cs:132 | type initialization | Convert.FromBase64String(jwtKey)
D:\fyp_Humrah\fyp_Humrah\Program.cs:139 | type initialization | options.Events = new JwtBearerEvents
D:\fyp_Humrah\fyp_Humrah\Program.cs:176 | type initialization | $"JWT ERROR: {context.Exception.Message}"
D:\fyp_Humrah\fyp_Humrah\Program.cs:184 | type initialization | // JWT ka subject isi database ke maujooda user ko represent kare.
D:\fyp_Humrah\fyp_Humrah\Program.cs:186 | type initialization | if (!int.TryParse(subject, out int userId) || userId <= 0)
D:\fyp_Humrah\fyp_Humrah\Program.cs:194 | type initialization | if (!await db.Users.AnyAsync(user => user.UserId == userId,
D:\fyp_Humrah\fyp_Humrah\Program.cs:201 | type initialization | Console.WriteLine("JWT VALIDATED SUCCESSFULLY");
D:\fyp_Humrah\fyp_Humrah\Program.cs:206 | type initialization | Console.WriteLine("JWT CHALLENGE TRIGGERED");
D:\fyp_Humrah\fyp_Humrah\Program.cs:246 | type initialization | builder.Services.AddScoped<IDriverDocumentService,DriverDocumentService>();
D:\fyp_Humrah\fyp_Humrah\Program.cs:368 | type initialization | // Preference aur basic compatibility service
D:\fyp_Humrah\fyp_Humrah\Program.cs:374 | type initialization | IRideRequestService,
D:\fyp_Humrah\fyp_Humrah\Program.cs:375 | type initialization | RideRequestService>();
D:\fyp_Humrah\fyp_Humrah\Program.cs:495 | type initialization | builder.Services.AddSingleton<IUserIdProvider, SignalRUserIdProvider>();
D:\fyp_Humrah\fyp_Humrah\Program.cs:500 | type initialization | // Existing JWT configuration ko preserve karte hue hub support add.
D:\fyp_Humrah\fyp_Humrah\Program.cs:501 | type initialization | builder.Services.PostConfigure<JwtBearerOptions>(
D:\fyp_Humrah\fyp_Humrah\Program.cs:502 | type initialization | JwtBearerDefaults.AuthenticationScheme, options =>
D:\fyp_Humrah\fyp_Humrah\Program.cs:606 | type initialization | // JWT expire ho toh long-lived connection ko bhi close karna.
D:\fyp_Humrah\fyp_Humrah\Authentication\SignalRUserIdProvider.cs:6 | type initialization | // IUserIdProvider: connection ko permanent database UserId se map
D:\fyp_Humrah\fyp_Humrah\Authentication\SignalRUserIdProvider.cs:7 | type initialization | // karta hai. HumRah ka JWT sub claim integer UserId rakhta hai.
D:\fyp_Humrah\fyp_Humrah\Authentication\SignalRUserIdProvider.cs:8 | type initialization | public class SignalRUserIdProvider : IUserIdProvider
D:\fyp_Humrah\fyp_Humrah\Authentication\SignalRUserIdProvider.cs:10 | public string? GetUserId(HubConnectionContext connection) | public string? GetUserId(HubConnectionContext connection)
D:\fyp_Humrah\fyp_Humrah\Authentication\SignalRUserIdProvider.cs:18 | public string? GetUserId(HubConnectionContext connection) | // Invalid claim ko kisi user ka ID nahi banana.
D:\fyp_Humrah\fyp_Humrah\Authentication\SignalRUserIdProvider.cs:20 | public string? GetUserId(HubConnectionContext connection) | CultureInfo.InvariantCulture, out int userId) ||
D:\fyp_Humrah\fyp_Humrah\Authentication\SignalRUserIdProvider.cs:21 | public string? GetUserId(HubConnectionContext connection) | userId <= 0)
D:\fyp_Humrah\fyp_Humrah\Authentication\SignalRUserIdProvider.cs:27 | public string? GetUserId(HubConnectionContext connection) | return userId.ToString(CultureInfo.InvariantCulture);
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:5 | type initialization | public static class PreferenceCompatibilityCalculator
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:7 | type initialization | // Do logon ki aik preference compare karna
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:9 | public static bool AreCompatible( | JourneyPreference first,
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:10 | public static bool AreCompatible( | JourneyPreference second)
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:12 | public static bool AreCompatible( | // Different preference types compare nahi karne
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:13 | public static bool AreCompatible( | if (first.PreferenceId != second.PreferenceId)
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:22 | public static bool AreCompatible( | // Dono ki preference same hai
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:28 | public static bool AreCompatible( | // Different preference mein dono ki
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:36 | public static bool AreCompatible( | // Kisi aik ki bhi strict preference violate hui
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:42 | public static bool AreCompatible( | List<List<JourneyPreference>> participants,
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:43 | public static bool AreCompatible( | Dictionary<int, Preference> catalog,
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:52 | public static bool AreCompatible( | // Pehle tamam strict preferences apply karna
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:55 | public static bool AreCompatible( | foreach (var preference in person)
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:57 | public static bool AreCompatible( | int id = preference.PreferenceId!.Value;
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:60 | public static bool AreCompatible( | preference.AllowCompromise)
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:66 | public static bool AreCompatible( | preference.BooleanValue!.Value;
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:68 | public static bool AreCompatible( | // Strict preference existing agreement
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:82 | public static bool AreCompatible( | // Agar sab flexible hain toh driver ki preference
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:86 | public static bool AreCompatible( | foreach (var preference in person)
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:88 | public static bool AreCompatible( | int id = preference.PreferenceId!.Value;
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:98 | public static bool AreCompatible( | preference.BooleanValue!.Value;
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:107 | public static bool IsGroupCompatible( | List<List<JourneyPreference>> participants,
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:108 | public static bool IsGroupCompatible( | Dictionary<int, Preference> catalog,
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:109 | public static bool IsGroupCompatible( | int smokingPreferenceId,
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:112 | public static bool IsGroupCompatible( | // Har participant ki preference validate karna
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:113 | public static bool IsGroupCompatible( | foreach (var preferences in participants)
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:115 | public static bool IsGroupCompatible( | // Smoking preference explicit honi chahiye
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:116 | public static bool IsGroupCompatible( | bool hasSmokingPreference = preferences.Any(p =>
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:117 | public static bool IsGroupCompatible( | p.PreferenceId == smokingPreferenceId &&
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:122 | public static bool IsGroupCompatible( | if (!hasSmokingPreference)
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:127 | public static bool IsGroupCompatible( | // Duplicate preferences prevent karna
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:130 | public static bool IsGroupCompatible( | foreach (var preference in preferences)
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:132 | public static bool IsGroupCompatible( | if (!preference.PreferenceId.HasValue)
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:137 | public static bool IsGroupCompatible( | int id = preference.PreferenceId.Value;
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:147 | public static bool IsGroupCompatible( | // Boolean preference validate karna
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:150 | public static bool IsGroupCompatible( | if (!preference.BooleanValue.HasValue ||
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:151 | public static bool IsGroupCompatible( | preference.NumberValue.HasValue)
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:158 | public static bool IsGroupCompatible( | if (!preference.NumberValue.HasValue ||
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:159 | public static bool IsGroupCompatible( | preference.NumberValue.Value < 0 ||
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:160 | public static bool IsGroupCompatible( | preference.BooleanValue.HasValue)
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:165 | public static bool IsGroupCompatible( | // Maximum luggage preference ko
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:167 | public static bool IsGroupCompatible( | if (definition.PreferenceCode ==
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:171 | public static bool IsGroupCompatible( | preference.NumberValue.Value &&
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:172 | public static bool IsGroupCompatible( | !preference.AllowCompromise)
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:177 | public static bool IsGroupCompatible( | else if (!preference.AllowCompromise)
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:199 | public static bool IsGroupCompatible( | if (!ComparePreferenceLists(
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:213 | public static bool IsGroupCompatible( | // Do participants ki Boolean preferences compare karna
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:214 | private static bool ComparePreferenceLists( | private static bool ComparePreferenceLists(
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:215 | private static bool ComparePreferenceLists( | List<JourneyPreference> first,
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:216 | private static bool ComparePreferenceLists( | List<JourneyPreference> second,
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:217 | private static bool ComparePreferenceLists( | Dictionary<int, Preference> catalog)
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:221 | private static bool ComparePreferenceLists( | int id = item.PreferenceId!.Value;
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:230 | private static bool ComparePreferenceLists( | p.PreferenceId == id
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:233 | private static bool ComparePreferenceLists( | // Missing preference strict consent nahi hai
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:250 | private static bool ComparePreferenceLists( | // Second participant ki woh preferences
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:254 | private static bool ComparePreferenceLists( | int id = item.PreferenceId!.Value;
D:\fyp_Humrah\fyp_Humrah\BusinessLogic\Matching\PreferenceCompatibilityCalculator.cs:262 | private static bool ComparePreferenceLists( | p.PreferenceId == id
D:\fyp_Humrah\fyp_Humrah\Controllers\AuthController.cs:5 | type initialization | using fyp_Humrah.Services.Authentication.Jwt;
D:\fyp_Humrah\fyp_Humrah\Controllers\AuthController.cs:6 | type initialization | using Microsoft.AspNetCore.Authentication.JwtBearer;
D:\fyp_Humrah\fyp_Humrah\Controllers\AuthController.cs:18 | type initialization | private readonly IJwtTokenService _jwtTokenService;
D:\fyp_Humrah\fyp_Humrah\Controllers\AuthController.cs:24 | public AuthController( | IJwtTokenService jwtTokenService,
D:\fyp_Humrah\fyp_Humrah\Controllers\AuthController.cs:28 | public AuthController( | _jwtTokenService = jwtTokenService;
D:\fyp_Humrah\fyp_Humrah\Controllers\AuthController.cs:72 | public async Task<IActionResult> Signup( | if (result.UserId is not int userId)
D:\fyp_Humrah\fyp_Humrah\Controllers\AuthController.cs:76 | public async Task<IActionResult> Signup( | Message = "Signup result is missing UserId."
D:\fyp_Humrah\fyp_Humrah\Controllers\AuthController.cs:80 | public async Task<IActionResult> Signup( | string token = _jwtTokenService.GenerateToken(userId);
D:\fyp_Humrah\fyp_Humrah\Controllers\AuthController.cs:85 | public async Task<IActionResult> Signup( | UserId = userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\AuthController.cs:91 | public async Task<IActionResult> Signup( | [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
D:\fyp_Humrah\fyp_Humrah\Controllers\AuthController.cs:95 | public IActionResult GetCurrentUser() | string? userId = User.FindFirst("sub")?.Value;
D:\fyp_Humrah\fyp_Humrah\Controllers\AuthController.cs:99 | public IActionResult GetCurrentUser() | Message = "JWT is valid",
D:\fyp_Humrah\fyp_Humrah\Controllers\AuthController.cs:100 | public IActionResult GetCurrentUser() | UserId = userId
D:\fyp_Humrah\fyp_Humrah\Controllers\AuthController.cs:120 | public async Task<IActionResult> Login( | if (result.UserId is not int userId)
D:\fyp_Humrah\fyp_Humrah\Controllers\AuthController.cs:128 | public async Task<IActionResult> Login( | string token = _jwtTokenService.GenerateToken(userId);
D:\fyp_Humrah\fyp_Humrah\Controllers\AuthController.cs:133 | public async Task<IActionResult> Login( | UserId = userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\BookingController.cs:8 | type initialization | using Microsoft.AspNetCore.Authentication.JwtBearer;
D:\fyp_Humrah\fyp_Humrah\Controllers\BookingController.cs:22 | type initialization | JwtBearerDefaults.AuthenticationScheme)]
D:\fyp_Humrah\fyp_Humrah\Controllers\BookingController.cs:45 | public Task<IActionResult> AcceptRequest( | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\BookingController.cs:49 | public Task<IActionResult> AcceptRequest( | userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\BookingController.cs:67 | public Task<IActionResult> GetMyBookings() | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\BookingController.cs:71 | public Task<IActionResult> GetMyBookings() | .GetMyBookingsAsync(userId);
D:\fyp_Humrah\fyp_Humrah\Controllers\BookingController.cs:86 | public Task<IActionResult> GetBooking( | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\BookingController.cs:90 | public Task<IActionResult> GetBooking( | userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\BookingController.cs:107 | public Task<IActionResult> CancelBooking( | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\BookingController.cs:110 | public Task<IActionResult> CancelBooking( | userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\BookingController.cs:124 | public Task<IActionResult> CancelBooking( | // COMMON JWT AND ERROR HANDLING
D:\fyp_Humrah\fyp_Humrah\Controllers\BookingController.cs:130 | private async Task<IActionResult> ExecuteAsync( | // JWT se authenticated user ki ID lena
D:\fyp_Humrah\fyp_Humrah\Controllers\BookingController.cs:133 | private async Task<IActionResult> ExecuteAsync( | out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\BookingController.cs:140 | private async Task<IActionResult> ExecuteAsync( | return await operation(userId);
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverDocumentsController.cs:2 | type initialization | using fyp_Humrah.Services.DriverDocuments;
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverDocumentsController.cs:3 | type initialization | using Microsoft.AspNetCore.Authentication.JwtBearer;
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverDocumentsController.cs:12 | type initialization | JwtBearerDefaults.AuthenticationScheme)]
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverDocumentsController.cs:13 | type initialization | public class DriverDocumentsController : ControllerBase
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverDocumentsController.cs:15 | type initialization | private readonly IDriverDocumentService _documentService;
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverDocumentsController.cs:17 | public DriverDocumentsController( | public DriverDocumentsController(
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverDocumentsController.cs:18 | public DriverDocumentsController( | IDriverDocumentService documentService)
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverDocumentsController.cs:30 | public async Task<IActionResult> GetMyDocuments() | // JWT se current user ID lo
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverDocumentsController.cs:33 | public async Task<IActionResult> GetMyDocuments() | out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverDocumentsController.cs:37 | public async Task<IActionResult> GetMyDocuments() | .GetMyDocumentsAsync(userId);
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverDocumentsController.cs:52 | public async Task<IActionResult> GetDocumentById( | out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverDocumentsController.cs:62 | public async Task<IActionResult> GetDocumentById( | .GetDocumentByIdAsync(userId, documentId);
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverDocumentsController.cs:83 | public async Task<IActionResult> GetDocumentFile( | out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverDocumentsController.cs:93 | public async Task<IActionResult> GetDocumentFile( | .GetDocumentFileAsync(userId, documentId);
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverRideController.cs:6 | type initialization | using Microsoft.AspNetCore.Authentication.JwtBearer;
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverRideController.cs:19 | type initialization | JwtBearerDefaults.AuthenticationScheme)]
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverRideController.cs:38 | public Task<IActionResult> PublishRide( | [FromBody] PublishRideRequestDto request)
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverRideController.cs:40 | public Task<IActionResult> PublishRide( | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverRideController.cs:44 | public Task<IActionResult> PublishRide( | userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverRideController.cs:67 | public Task<IActionResult> GetMyRides() | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverRideController.cs:70 | public Task<IActionResult> GetMyRides() | .GetMyRidesAsync(userId);
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverRideController.cs:85 | public Task<IActionResult> GetRideById( | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverRideController.cs:89 | public Task<IActionResult> GetRideById( | userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverRideController.cs:113 | public Task<IActionResult> UpdateRide( | [FromBody] UpdateRideRequestDto request)
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverRideController.cs:115 | public Task<IActionResult> UpdateRide( | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverRideController.cs:119 | public Task<IActionResult> UpdateRide( | userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverRideController.cs:145 | public Task<IActionResult> CancelRide( | [FromBody] CancelRideRequestDto request)
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverRideController.cs:147 | public Task<IActionResult> CancelRide( | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverRideController.cs:151 | public Task<IActionResult> CancelRide( | userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverRideController.cs:179 | private async Task<IActionResult> ExecuteAsync( | // Existing controller jaisa JWT sub claim
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverRideController.cs:182 | private async Task<IActionResult> ExecuteAsync( | out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverRideController.cs:190 | private async Task<IActionResult> ExecuteAsync( | return await operation(userId);
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVehiclesController.cs:4 | type initialization | using Microsoft.AspNetCore.Authentication.JwtBearer;
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVehiclesController.cs:13 | type initialization | JwtBearerDefaults.AuthenticationScheme)]
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVehiclesController.cs:31 | public async Task<IActionResult> GetMyVehicles() | // JWT token se logged-in user ki ID lo
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVehiclesController.cs:34 | public async Task<IActionResult> GetMyVehicles() | out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVehiclesController.cs:41 | public async Task<IActionResult> GetMyVehicles() | .GetMyVehiclesAsync(userId);
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVehiclesController.cs:50 | public async Task<IActionResult> GetMyVehicles() | [HttpGet("{vehicleId:int}")]
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVehiclesController.cs:51 | public async Task<IActionResult> GetVehicleById(int vehicleId) | public async Task<IActionResult> GetVehicleById(int vehicleId)
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVehiclesController.cs:53 | public async Task<IActionResult> GetVehicleById(int vehicleId) | // JWT se UserId lo
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVehiclesController.cs:56 | public async Task<IActionResult> GetVehicleById(int vehicleId) | out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVehiclesController.cs:61 | public async Task<IActionResult> GetVehicleById(int vehicleId) | if (vehicleId <= 0)
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVehiclesController.cs:69 | public async Task<IActionResult> GetVehicleById(int vehicleId) | .GetVehicleByIdAsync(userId, vehicleId);
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVehiclesController.cs:84 | public async Task<IActionResult> GetVehicleById(int vehicleId) | [HttpPut("{vehicleId:int}")]
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVehiclesController.cs:86 | public async Task<IActionResult> UpdateVehicle( | int vehicleId,
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVehiclesController.cs:89 | public async Task<IActionResult> UpdateVehicle( | // JWT se logged-in user identify karo
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVehiclesController.cs:92 | public async Task<IActionResult> UpdateVehicle( | out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVehiclesController.cs:97 | public async Task<IActionResult> UpdateVehicle( | if (vehicleId <= 0)
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVehiclesController.cs:106 | public async Task<IActionResult> UpdateVehicle( | userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVehiclesController.cs:107 | public async Task<IActionResult> UpdateVehicle( | vehicleId,
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVerificationController.cs:4 | type initialization | using Microsoft.AspNetCore.Authentication.JwtBearer;
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVerificationController.cs:15 | type initialization | AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVerificationController.cs:33 | public async Task<IActionResult> Submit( | string? userIdClaim = User.FindFirst("sub")?.Value;
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVerificationController.cs:35 | public async Task<IActionResult> Submit( | if (!int.TryParse(userIdClaim, out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVerificationController.cs:40 | public async Task<IActionResult> Submit( | int vehicleId =
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVerificationController.cs:42 | public async Task<IActionResult> Submit( | userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVerificationController.cs:49 | public async Task<IActionResult> Submit( | VehicleId = vehicleId,
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVerificationController.cs:50 | public async Task<IActionResult> Submit( | DriverVerified = true
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVerificationController.cs:75 | public async Task<IActionResult> GetStatus( | string? userIdClaim =
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVerificationController.cs:78 | public async Task<IActionResult> GetStatus( | if (!int.TryParse(userIdClaim, out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\DriverVerificationController.cs:82 | public async Task<IActionResult> GetStatus( | userId, cancellationToken);
D:\fyp_Humrah\fyp_Humrah\Controllers\GroupsController.cs:5 | type initialization | using Microsoft.AspNetCore.Authentication.JwtBearer;
D:\fyp_Humrah\fyp_Humrah\Controllers\GroupsController.cs:15 | type initialization | [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
D:\fyp_Humrah\fyp_Humrah\Controllers\GroupsController.cs:41 | public Task<IActionResult> Leave(int groupId) => Execute(async u => | [HttpDelete("{groupId:int}/members/{memberUserId:int}")]
D:\fyp_Humrah\fyp_Humrah\Controllers\GroupsController.cs:42 | public Task<IActionResult> Remove(int groupId, int memberUserId) => | public Task<IActionResult> Remove(int groupId, int memberUserId) =>
D:\fyp_Humrah\fyp_Humrah\Controllers\GroupsController.cs:44 | public Task<IActionResult> Remove(int groupId, int memberUserId) => | { await _groups.RemoveAsync(u, groupId, memberUserId); return NoContent(); });
D:\fyp_Humrah\fyp_Humrah\Controllers\GroupsController.cs:100 | private async Task<IActionResult> Execute(Func<int, Task<IActionResult>> action) | // JWT sub se authenticated database UserId milti hai.
D:\fyp_Humrah\fyp_Humrah\Controllers\GroupsController.cs:101 | private async Task<IActionResult> Execute(Func<int, Task<IActionResult>> action) | if (!int.TryParse(User.FindFirst("sub")?.Value, out int userId) ||
D:\fyp_Humrah\fyp_Humrah\Controllers\GroupsController.cs:102 | private async Task<IActionResult> Execute(Func<int, Task<IActionResult>> action) | userId <= 0) return Unauthorized();
D:\fyp_Humrah\fyp_Humrah\Controllers\GroupsController.cs:103 | private async Task<IActionResult> Execute(Func<int, Task<IActionResult>> action) | try { return await action(userId); }
D:\fyp_Humrah\fyp_Humrah\Controllers\NotificationController.cs:3 | type initialization | using Microsoft.AspNetCore.Authentication.JwtBearer;
D:\fyp_Humrah\fyp_Humrah\Controllers\NotificationController.cs:13 | type initialization | [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
D:\fyp_Humrah\fyp_Humrah\Controllers\NotificationController.cs:26 | public Task<IActionResult> Get([FromQuery] int? beforeId = null, | return ExecuteAsync(async userId => Ok(
D:\fyp_Humrah\fyp_Humrah\Controllers\NotificationController.cs:27 | public Task<IActionResult> Get([FromQuery] int? beforeId = null, | await _notifications.GetAsync(userId, beforeId, take)));
D:\fyp_Humrah\fyp_Humrah\Controllers\NotificationController.cs:33 | public Task<IActionResult> GetUnreadCount() | return ExecuteAsync(async userId => Ok(new
D:\fyp_Humrah\fyp_Humrah\Controllers\NotificationController.cs:35 | public Task<IActionResult> GetUnreadCount() | unreadCount = await _notifications.GetUnreadCountAsync(userId)
D:\fyp_Humrah\fyp_Humrah\Controllers\NotificationController.cs:42 | public Task<IActionResult> GetById(int id) | return ExecuteAsync(async userId => Ok(
D:\fyp_Humrah\fyp_Humrah\Controllers\NotificationController.cs:43 | public Task<IActionResult> GetById(int id) | await _notifications.GetByIdAsync(userId, id)));
D:\fyp_Humrah\fyp_Humrah\Controllers\NotificationController.cs:49 | public Task<IActionResult> Acknowledge(int id) | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\NotificationController.cs:52 | public Task<IActionResult> Acknowledge(int id) | await _notifications.AcknowledgeAsync(userId, id);
D:\fyp_Humrah\fyp_Humrah\Controllers\NotificationController.cs:60 | public Task<IActionResult> MarkRead(int id) | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\NotificationController.cs:62 | public Task<IActionResult> MarkRead(int id) | await _notifications.MarkReadAsync(userId, id);
D:\fyp_Humrah\fyp_Humrah\Controllers\NotificationController.cs:70 | public Task<IActionResult> MarkAllRead() | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\NotificationController.cs:72 | public Task<IActionResult> MarkAllRead() | await _notifications.MarkAllReadAsync(userId);
D:\fyp_Humrah\fyp_Humrah\Controllers\NotificationController.cs:82 | private async Task<IActionResult> ExecuteAsync( | out int userId) || userId <= 0) return Unauthorized();
D:\fyp_Humrah\fyp_Humrah\Controllers\NotificationController.cs:83 | private async Task<IActionResult> ExecuteAsync( | try { return await action(userId); }
D:\fyp_Humrah\fyp_Humrah\Controllers\PickupEtaController.cs:4 | type initialization | using Microsoft.AspNetCore.Authentication.JwtBearer;
D:\fyp_Humrah\fyp_Humrah\Controllers\PickupEtaController.cs:15 | type initialization | JwtBearerDefaults.AuthenticationScheme)]
D:\fyp_Humrah\fyp_Humrah\Controllers\PickupEtaController.cs:30 | public Task<IActionResult> Refresh( | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\PickupEtaController.cs:33 | public Task<IActionResult> Refresh( | userId, rideId, cancellationToken);
D:\fyp_Humrah\fyp_Humrah\Controllers\PickupEtaController.cs:42 | public Task<IActionResult> Get(int rideId) | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\PickupEtaController.cs:44 | public Task<IActionResult> Get(int rideId) | var result = await _eta.GetAsync(userId, rideId);
D:\fyp_Humrah\fyp_Humrah\Controllers\PickupEtaController.cs:53 | public Task<IActionResult> CompleteDriverStop(int rideId, int stopId) | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\PickupEtaController.cs:56 | public Task<IActionResult> CompleteDriverStop(int rideId, int stopId) | userId, rideId, stopId);
D:\fyp_Humrah\fyp_Humrah\Controllers\PickupEtaController.cs:61 | public Task<IActionResult> CompleteDriverStop(int rideId, int stopId) | // JWT aur common error handling
D:\fyp_Humrah\fyp_Humrah\Controllers\PickupEtaController.cs:65 | private async Task<IActionResult> ExecuteAsync( | if (!int.TryParse(User.FindFirst("sub")?.Value, out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\PickupEtaController.cs:70 | private async Task<IActionResult> ExecuteAsync( | return await operation(userId);
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileActivityController.cs:3 | type initialization | using Microsoft.AspNetCore.Authentication.JwtBearer;
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileActivityController.cs:12 | type initialization | JwtBearerDefaults.AuthenticationScheme)]
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileActivityController.cs:30 | public async Task<IActionResult> GetRiderActivity() | // JWT se logged-in user ID retrieve karo
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileActivityController.cs:33 | public async Task<IActionResult> GetRiderActivity() | out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileActivityController.cs:40 | public async Task<IActionResult> GetRiderActivity() | .GetRiderActivityAsync(userId);
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileActivityController.cs:60 | public async Task<IActionResult> GetDriverActivity() | // JWT se logged-in user ID retrieve karo
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileActivityController.cs:63 | public async Task<IActionResult> GetDriverActivity() | out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileActivityController.cs:70 | public async Task<IActionResult> GetDriverActivity() | .GetDriverActivityAsync(userId);
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:3 | type initialization | using Microsoft.AspNetCore.Authentication.JwtBearer;
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:12 | type initialization | [Authorize(AuthenticationSchemes =JwtBearerDefaults.AuthenticationScheme)]
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:24 | public async Task<IActionResult> GetMyProfile() | string? userIdClaim = User.FindFirst("sub")?.Value;
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:26 | public async Task<IActionResult> GetMyProfile() | if (!int.TryParse(userIdClaim, out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:30 | public async Task<IActionResult> GetMyProfile() | await _profileService.GetMyProfileAsync(userId);
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:45 | public async Task<IActionResult> GetMode() | if (!int.TryParse(User.FindFirst("sub")?.Value, out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:48 | public async Task<IActionResult> GetMode() | return Ok(new { Mode = await _profileService.GetModeAsync(userId) });
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:54 | public async Task<IActionResult> UpdateMode([FromBody] UpdateModeDto request) | if (!int.TryParse(User.FindFirst("sub")?.Value, out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:57 | public async Task<IActionResult> UpdateMode([FromBody] UpdateModeDto request) | var result = await _profileService.ChangeModeAsync(userId, request.Mode);
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:70 | public async Task<IActionResult> UpdatePersonalInfo([FromBody] UpdatePersonalInfoDto request) | string? claim = User.FindFirst("sub")?.Value;
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:72 | public async Task<IActionResult> UpdatePersonalInfo([FromBody] UpdatePersonalInfoDto request) | if (!int.TryParse(claim, out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:82 | public async Task<IActionResult> UpdatePersonalInfo([FromBody] UpdatePersonalInfoDto request) | .UpdatePersonalInfoAsync(userId, request);
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:96 | public async Task<IActionResult> GetEmergencyContacts() | string? claim = User.FindFirst("sub")?.Value;
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:98 | public async Task<IActionResult> GetEmergencyContacts() | if (!int.TryParse(claim, out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:102 | public async Task<IActionResult> GetEmergencyContacts() | await _profileService.GetEmergencyContactsAsync(userId);
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:111 | public async Task<IActionResult> AddEmergencyContact( | string? claim = User.FindFirst("sub")?.Value;
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:113 | public async Task<IActionResult> AddEmergencyContact( | if (!int.TryParse(claim, out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:117 | public async Task<IActionResult> AddEmergencyContact( | .AddEmergencyContactAsync(userId, request);
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:149 | public async Task<IActionResult> UpdateEmergencyContact( | if (!int.TryParse(User.FindFirst("sub")?.Value, out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:153 | public async Task<IActionResult> UpdateEmergencyContact( | .UpdateEmergencyContactAsync(userId, contactId, request);
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:162 | public async Task<IActionResult> DeleteEmergencyContact( | if (!int.TryParse(User.FindFirst("sub")?.Value, out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:166 | public async Task<IActionResult> DeleteEmergencyContact( | .DeleteEmergencyContactAsync(userId, contactId);
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:175 | public async Task<IActionResult> SetPrimaryEmergencyContact( | if (!int.TryParse(User.FindFirst("sub")?.Value, out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:179 | public async Task<IActionResult> SetPrimaryEmergencyContact( | .SetPrimaryEmergencyContactAsync(userId, contactId);
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:212 | public async Task<IActionResult> UpdateEmail( | // 1. JWT se UserId lo
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:215 | public async Task<IActionResult> UpdateEmail( | out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:222 | public async Task<IActionResult> UpdateEmail( | .UpdateEmailAsync(userId, request);
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:265 | public async Task<IActionResult> UpdatePhoneNumber( | out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:271 | public async Task<IActionResult> UpdatePhoneNumber( | .UpdatePhoneNumberAsync(userId, request);
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:308 | public async Task<IActionResult> AddEmail([FromBody] UpdateEmailDto request) | if (!int.TryParse(User.FindFirst("sub")?.Value, out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:310 | public async Task<IActionResult> AddEmail([FromBody] UpdateEmailDto request) | var result = await _profileService.AddEmailAsync(userId, request);
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:348 | public async Task<IActionResult> AddPhone( | User.FindFirst("sub")?.Value, out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:352 | public async Task<IActionResult> AddPhone( | .AddPhoneNumberAsync(userId, request);
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:388 | public async Task<IActionResult> ChangePassword( | // 1. JWT se logged-in UserId lo
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:391 | public async Task<IActionResult> ChangePassword( | out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:398 | public async Task<IActionResult> ChangePassword( | .ChangePasswordAsync(userId, request);
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:437 | public async Task<IActionResult> UploadProfilePhoto( | // JWT se UserId retrieve karo
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:439 | public async Task<IActionResult> UploadProfilePhoto( | User.FindFirst("sub")?.Value, out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:444 | public async Task<IActionResult> UploadProfilePhoto( | .UploadProfilePhotoAsync(userId, image);
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:478 | public async Task<IActionResult> GetProfilePhoto() | User.FindFirst("sub")?.Value, out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:482 | public async Task<IActionResult> GetProfilePhoto() | .GetProfilePhotoAsync(userId);
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:494 | public async Task<IActionResult> GetProfilePhoto() | [HttpGet("rider/preferences")]
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:495 | public async Task<IActionResult> GetRiderPreferences() | public async Task<IActionResult> GetRiderPreferences()
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:499 | public async Task<IActionResult> GetRiderPreferences() | out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:503 | public async Task<IActionResult> GetRiderPreferences() | .GetRiderPreferencesAsync(userId);
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:508 | public async Task<IActionResult> GetRiderPreferences() | [HttpPut("rider/preferences")]
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:509 | public async Task<IActionResult> SaveRiderPreferences( | public async Task<IActionResult> SaveRiderPreferences(
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:510 | public async Task<IActionResult> SaveRiderPreferences( | [FromBody] SaveRiderPreferencesDto request)
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:514 | public async Task<IActionResult> SaveRiderPreferences( | out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:518 | public async Task<IActionResult> SaveRiderPreferences( | .SaveRiderPreferencesAsync(userId, request);
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:522 | public async Task<IActionResult> SaveRiderPreferences( | RiderPreferenceResult.Success =>
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:525 | public async Task<IActionResult> SaveRiderPreferences( | RiderPreferenceResult.UserNotFound =>
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:528 | public async Task<IActionResult> SaveRiderPreferences( | RiderPreferenceResult.InvalidPreference =>
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:531 | public async Task<IActionResult> SaveRiderPreferences( | Message = "Invalid rider preferences."
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:538 | public async Task<IActionResult> SaveRiderPreferences( | [HttpGet("driver/preferences")]
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:539 | public async Task<IActionResult> GetDriverPreferences() | public async Task<IActionResult> GetDriverPreferences()
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:541 | public async Task<IActionResult> GetDriverPreferences() | // JWT se user ID retrieve karo
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:543 | public async Task<IActionResult> GetDriverPreferences() | User.FindFirst("sub")?.Value, out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:546 | public async Task<IActionResult> GetDriverPreferences() | var preferences = await _profileService
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:547 | public async Task<IActionResult> GetDriverPreferences() | .GetDriverPreferencesAsync(userId);
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:549 | public async Task<IActionResult> GetDriverPreferences() | return Ok(preferences);
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:552 | public async Task<IActionResult> GetDriverPreferences() | [HttpPut("driver/preferences")]
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:553 | public async Task<IActionResult> SaveDriverPreferences( | public async Task<IActionResult> SaveDriverPreferences(
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:554 | public async Task<IActionResult> SaveDriverPreferences( | [FromBody] SaveDriverPreferencesDto request)
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:556 | public async Task<IActionResult> SaveDriverPreferences( | // JWT se logged-in user retrieve karo
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:558 | public async Task<IActionResult> SaveDriverPreferences( | User.FindFirst("sub")?.Value, out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:562 | public async Task<IActionResult> SaveDriverPreferences( | .SaveDriverPreferencesAsync(userId, request);
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:566 | public async Task<IActionResult> SaveDriverPreferences( | DriverPreferenceResult.Success =>
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:569 | public async Task<IActionResult> SaveDriverPreferences( | DriverPreferenceResult.UserNotFound =>
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:572 | public async Task<IActionResult> SaveDriverPreferences( | DriverPreferenceResult.InvalidPreference =>
D:\fyp_Humrah\fyp_Humrah\Controllers\ProfileController.cs:575 | public async Task<IActionResult> SaveDriverPreferences( | Message = "Invalid driver preferences."
D:\fyp_Humrah\fyp_Humrah\Controllers\RideLifecycleController.cs:4 | type initialization | using Microsoft.AspNetCore.Authentication.JwtBearer;
D:\fyp_Humrah\fyp_Humrah\Controllers\RideLifecycleController.cs:14 | type initialization | [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
D:\fyp_Humrah\fyp_Humrah\Controllers\RideLifecycleController.cs:27 | public Task<IActionResult> GetState(int rideId) => | ExecuteAsync(userId => _lifecycle.GetStateAsync(userId, rideId));
D:\fyp_Humrah\fyp_Humrah\Controllers\RideLifecycleController.cs:32 | public Task<IActionResult> Start(int rideId) => | ExecuteAsync(userId => _lifecycle.ChangeRideAsync(
D:\fyp_Humrah\fyp_Humrah\Controllers\RideLifecycleController.cs:33 | public Task<IActionResult> Start(int rideId) => | userId, rideId, "start"));
D:\fyp_Humrah\fyp_Humrah\Controllers\RideLifecycleController.cs:37 | public Task<IActionResult> Complete(int rideId) => | ExecuteAsync(userId => _lifecycle.ChangeRideAsync(
D:\fyp_Humrah\fyp_Humrah\Controllers\RideLifecycleController.cs:38 | public Task<IActionResult> Complete(int rideId) => | userId, rideId, "complete"));
D:\fyp_Humrah\fyp_Humrah\Controllers\RideLifecycleController.cs:42 | public Task<IActionResult> Arrive(int rideId, int bookingId) => | ExecuteAsync(userId => _lifecycle.ChangePassengerAsync(
D:\fyp_Humrah\fyp_Humrah\Controllers\RideLifecycleController.cs:43 | public Task<IActionResult> Arrive(int rideId, int bookingId) => | userId, rideId, bookingId, "arrive"));
D:\fyp_Humrah\fyp_Humrah\Controllers\RideLifecycleController.cs:47 | public Task<IActionResult> Pickup(int rideId, int bookingId) => | ExecuteAsync(userId => _lifecycle.ChangePassengerAsync(
D:\fyp_Humrah\fyp_Humrah\Controllers\RideLifecycleController.cs:48 | public Task<IActionResult> Pickup(int rideId, int bookingId) => | userId, rideId, bookingId, "pickup"));
D:\fyp_Humrah\fyp_Humrah\Controllers\RideLifecycleController.cs:52 | public Task<IActionResult> Dropoff(int rideId, int bookingId) => | ExecuteAsync(userId => _lifecycle.ChangePassengerAsync(
D:\fyp_Humrah\fyp_Humrah\Controllers\RideLifecycleController.cs:53 | public Task<IActionResult> Dropoff(int rideId, int bookingId) => | userId, rideId, bookingId, "dropoff"));
D:\fyp_Humrah\fyp_Humrah\Controllers\RideLifecycleController.cs:57 | public Task<IActionResult> NoShow(int rideId, int bookingId) => | ExecuteAsync(userId => _lifecycle.ChangePassengerAsync(
D:\fyp_Humrah\fyp_Humrah\Controllers\RideLifecycleController.cs:58 | public Task<IActionResult> NoShow(int rideId, int bookingId) => | userId, rideId, bookingId, "no-show"));
D:\fyp_Humrah\fyp_Humrah\Controllers\RideLifecycleController.cs:63 | private async Task<IActionResult> ExecuteAsync( | // User ID request body se nahi, JWT ke sub claim se lena hai.
D:\fyp_Humrah\fyp_Humrah\Controllers\RideLifecycleController.cs:64 | private async Task<IActionResult> ExecuteAsync( | if (!int.TryParse(User.FindFirst("sub")?.Value, out int userId) || userId <= 0)
D:\fyp_Humrah\fyp_Humrah\Controllers\RideLifecycleController.cs:69 | private async Task<IActionResult> ExecuteAsync( | return Ok(await operation(userId));
D:\fyp_Humrah\fyp_Humrah\Controllers\RideMatchingController.cs:6 | type initialization | using Microsoft.AspNetCore.Authentication.JwtBearer;
D:\fyp_Humrah\fyp_Humrah\Controllers\RideMatchingController.cs:17 | type initialization | JwtBearerDefaults.AuthenticationScheme)]
D:\fyp_Humrah\fyp_Humrah\Controllers\RideMatchingController.cs:40 | public Task<IActionResult> FindRides( | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\RideMatchingController.cs:44 | public Task<IActionResult> FindRides( | userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\RideMatchingController.cs:63 | public Task<IActionResult> FindRiders( | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\RideMatchingController.cs:67 | public Task<IActionResult> FindRiders( | userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\RideMatchingController.cs:78 | public Task<IActionResult> FindRiders( | // COMMON JWT AND ERROR HANDLING
D:\fyp_Humrah\fyp_Humrah\Controllers\RideMatchingController.cs:84 | private async Task<IActionResult> ExecuteAsync( | // JWT se logged-in user identify karna
D:\fyp_Humrah\fyp_Humrah\Controllers\RideMatchingController.cs:87 | private async Task<IActionResult> ExecuteAsync( | out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\RideMatchingController.cs:94 | private async Task<IActionResult> ExecuteAsync( | return await operation(userId);
D:\fyp_Humrah\fyp_Humrah\Controllers\RideMessagingController.cs:4 | type initialization | using Microsoft.AspNetCore.Authentication.JwtBearer;
D:\fyp_Humrah\fyp_Humrah\Controllers\RideMessagingController.cs:14 | type initialization | [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
D:\fyp_Humrah\fyp_Humrah\Controllers\RideMessagingController.cs:30 | public Task<IActionResult> GetConversations( | return ExecuteAsync(async userId => Ok(
D:\fyp_Humrah\fyp_Humrah\Controllers\RideMessagingController.cs:31 | public Task<IActionResult> GetConversations( | await _messaging.GetConversationsAsync(userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\RideMessagingController.cs:41 | public Task<IActionResult> GetMessages(int rideId, int bookingId, | return ExecuteAsync(async userId => Ok(
D:\fyp_Humrah\fyp_Humrah\Controllers\RideMessagingController.cs:42 | public Task<IActionResult> GetMessages(int rideId, int bookingId, | await _messaging.GetMessagesAsync(userId, rideId,
D:\fyp_Humrah\fyp_Humrah\Controllers\RideMessagingController.cs:46 | public Task<IActionResult> GetMessages(int rideId, int bookingId, | // Send: client sirf text bhejega; identity JWT se aayegi.
D:\fyp_Humrah\fyp_Humrah\Controllers\RideMessagingController.cs:49 | public Task<IActionResult> Send(int rideId, int bookingId, | [FromBody] SendRideMessageDto input)
D:\fyp_Humrah\fyp_Humrah\Controllers\RideMessagingController.cs:51 | public Task<IActionResult> Send(int rideId, int bookingId, | return ExecuteAsync(async userId => Ok(
D:\fyp_Humrah\fyp_Humrah\Controllers\RideMessagingController.cs:52 | public Task<IActionResult> Send(int rideId, int bookingId, | await _messaging.SendAsync(userId, rideId, bookingId, input)));
D:\fyp_Humrah\fyp_Humrah\Controllers\RideMessagingController.cs:60 | public Task<IActionResult> MarkRead(int rideId, int bookingId, | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\RideMessagingController.cs:62 | public Task<IActionResult> MarkRead(int rideId, int bookingId, | await _messaging.MarkReadAsync(userId, rideId,
D:\fyp_Humrah\fyp_Humrah\Controllers\RideMessagingController.cs:71 | private async Task<IActionResult> ExecuteAsync( | // Authentication: existing JWT sub permanent user ID hai.
D:\fyp_Humrah\fyp_Humrah\Controllers\RideMessagingController.cs:74 | private async Task<IActionResult> ExecuteAsync( | out int userId) || userId <= 0)
D:\fyp_Humrah\fyp_Humrah\Controllers\RideMessagingController.cs:81 | private async Task<IActionResult> ExecuteAsync( | return await operation(userId);
D:\fyp_Humrah\fyp_Humrah\Controllers\RideNavigationController.cs:4 | type initialization | using Microsoft.AspNetCore.Authentication.JwtBearer;
D:\fyp_Humrah\fyp_Humrah\Controllers\RideNavigationController.cs:14 | type initialization | [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
D:\fyp_Humrah\fyp_Humrah\Controllers\RideNavigationController.cs:29 | public Task<IActionResult> Process( | return ExecuteAsync(async userId => Ok(
D:\fyp_Humrah\fyp_Humrah\Controllers\RideNavigationController.cs:31 | public Task<IActionResult> Process( | userId, rideId, cancellationToken)));
D:\fyp_Humrah\fyp_Humrah\Controllers\RideNavigationController.cs:38 | public Task<IActionResult> Get(int rideId) | return ExecuteAsync(async userId => Ok(
D:\fyp_Humrah\fyp_Humrah\Controllers\RideNavigationController.cs:39 | public Task<IActionResult> Get(int rideId) | await _navigation.GetAsync(userId, rideId)));
D:\fyp_Humrah\fyp_Humrah\Controllers\RideNavigationController.cs:42 | public Task<IActionResult> Get(int rideId) | // JWT se authenticated user ki ID lena
D:\fyp_Humrah\fyp_Humrah\Controllers\RideNavigationController.cs:46 | private async Task<IActionResult> ExecuteAsync( | if (!int.TryParse(User.FindFirst("sub")?.Value, out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\RideNavigationController.cs:51 | private async Task<IActionResult> ExecuteAsync( | return await operation(userId);
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRatingsController.cs:3 | type initialization | using Microsoft.AspNetCore.Authentication.JwtBearer;
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRatingsController.cs:12 | type initialization | JwtBearerDefaults.AuthenticationScheme)]
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRatingsController.cs:31 | public async Task<IActionResult> GetMyRatingStatus( | // JWT se UserId retrieve karo
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRatingsController.cs:34 | public async Task<IActionResult> GetMyRatingStatus( | out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRatingsController.cs:44 | public async Task<IActionResult> GetMyRatingStatus( | .GetMyRatingStatusAsync(userId, bookingId);
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRatingsController.cs:66 | public async Task<IActionResult> SubmitRating( | // JWT se logged-in user identify karo
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRatingsController.cs:69 | public async Task<IActionResult> SubmitRating( | out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRatingsController.cs:79 | public async Task<IActionResult> SubmitRating( | userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRequestController.cs:1 | type initialization | using fyp_Humrah.DTOs.RideRequest;
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRequestController.cs:3 | type initialization | using fyp_Humrah.Services.Booking.RideRequest;
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRequestController.cs:8 | type initialization | using Microsoft.AspNetCore.Authentication.JwtBearer;
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRequestController.cs:20 | type initialization | JwtBearerDefaults.AuthenticationScheme)]
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRequestController.cs:22 | type initialization | public class RideRequestController : ControllerBase
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRequestController.cs:24 | type initialization | private readonly IRideRequestService _requestService;
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRequestController.cs:26 | public RideRequestController( | public RideRequestController(
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRequestController.cs:27 | public RideRequestController( | IRideRequestService requestService)
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRequestController.cs:39 | public Task<IActionResult> Create( | [FromBody] CreateRideRequestDto request,
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRequestController.cs:42 | public Task<IActionResult> Create( | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRequestController.cs:46 | public Task<IActionResult> Create( | userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRequestController.cs:71 | public Task<IActionResult> GetMyRequests( | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRequestController.cs:75 | public Task<IActionResult> GetMyRequests( | .GetMyRequestsAsync(userId);
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRequestController.cs:122 | public Task<IActionResult> GetById( | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRequestController.cs:126 | public Task<IActionResult> GetById( | userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRequestController.cs:144 | public Task<IActionResult> Preview( | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRequestController.cs:148 | public Task<IActionResult> Preview( | userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRequestController.cs:166 | public Task<IActionResult> Reject( | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRequestController.cs:169 | public Task<IActionResult> Reject( | userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRequestController.cs:190 | public Task<IActionResult> Cancel( | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRequestController.cs:193 | public Task<IActionResult> Cancel( | userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRequestController.cs:213 | private async Task<IActionResult> ExecuteAsync( | // JWT se logged-in user identify karna
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRequestController.cs:216 | private async Task<IActionResult> ExecuteAsync( | out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\RideRequestController.cs:223 | private async Task<IActionResult> ExecuteAsync( | return await operation(userId);
D:\fyp_Humrah\fyp_Humrah\Controllers\RiderTripPlanController.cs:6 | type initialization | using Microsoft.AspNetCore.Authentication.JwtBearer;
D:\fyp_Humrah\fyp_Humrah\Controllers\RiderTripPlanController.cs:17 | type initialization | JwtBearerDefaults.AuthenticationScheme)]
D:\fyp_Humrah\fyp_Humrah\Controllers\RiderTripPlanController.cs:39 | public Task<IActionResult> CreateTripPlan( | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\RiderTripPlanController.cs:43 | public Task<IActionResult> CreateTripPlan( | userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\RiderTripPlanController.cs:66 | public Task<IActionResult> GetMyTripPlans() | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\RiderTripPlanController.cs:69 | public Task<IActionResult> GetMyTripPlans() | .GetMyTripPlansAsync(userId);
D:\fyp_Humrah\fyp_Humrah\Controllers\RiderTripPlanController.cs:84 | public Task<IActionResult> GetTripPlanById( | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\RiderTripPlanController.cs:88 | public Task<IActionResult> GetTripPlanById( | userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\RiderTripPlanController.cs:114 | public Task<IActionResult> UpdateTripPlan( | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\RiderTripPlanController.cs:118 | public Task<IActionResult> UpdateTripPlan( | userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\RiderTripPlanController.cs:144 | public Task<IActionResult> CancelTripPlan( | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\RiderTripPlanController.cs:149 | public Task<IActionResult> CancelTripPlan( | userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\RiderTripPlanController.cs:177 | private async Task<IActionResult> ExecuteAsync( | // JWT se logged-in user ki ID lena
D:\fyp_Humrah\fyp_Humrah\Controllers\RiderTripPlanController.cs:180 | private async Task<IActionResult> ExecuteAsync( | out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\RiderTripPlanController.cs:188 | private async Task<IActionResult> ExecuteAsync( | return await operation(userId);
D:\fyp_Humrah\fyp_Humrah\Controllers\RideTrackingController.cs:6 | type initialization | using Microsoft.AspNetCore.Authentication.JwtBearer;
D:\fyp_Humrah\fyp_Humrah\Controllers\RideTrackingController.cs:19 | type initialization | JwtBearerDefaults.AuthenticationScheme)]
D:\fyp_Humrah\fyp_Humrah\Controllers\RideTrackingController.cs:41 | public Task<IActionResult> SetSharing( | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\RideTrackingController.cs:45 | public Task<IActionResult> SetSharing( | userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\RideTrackingController.cs:64 | public Task<IActionResult> UpdateLocation( | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\RideTrackingController.cs:68 | public Task<IActionResult> UpdateLocation( | userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\RideTrackingController.cs:86 | public Task<IActionResult> GetTracking( | return ExecuteAsync(async userId =>
D:\fyp_Humrah\fyp_Humrah\Controllers\RideTrackingController.cs:90 | public Task<IActionResult> GetTracking( | userId,
D:\fyp_Humrah\fyp_Humrah\Controllers\RideTrackingController.cs:100 | public Task<IActionResult> GetTracking( | // 4. COMMON JWT AND ERROR HANDLING
D:\fyp_Humrah\fyp_Humrah\Controllers\RideTrackingController.cs:106 | private async Task<IActionResult> ExecuteAsync( | // JWT se actual user ki ID receive karna
D:\fyp_Humrah\fyp_Humrah\Controllers\RideTrackingController.cs:109 | private async Task<IActionResult> ExecuteAsync( | out int userId))
D:\fyp_Humrah\fyp_Humrah\Controllers\RideTrackingController.cs:116 | private async Task<IActionResult> ExecuteAsync( | return await operation(userId);
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:17 | public customDbContext(DbContextOptions<customDbContext> options) | public virtual DbSet<DriverDocument> DriverDocuments { get; set; }
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:21 | public customDbContext(DbContextOptions<customDbContext> options) | public virtual DbSet<GroupInvitation> GroupInvitations { get; set; }
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:23 | public customDbContext(DbContextOptions<customDbContext> options) | public virtual DbSet<GroupMember> GroupMembers { get; set; }
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:33 | public customDbContext(DbContextOptions<customDbContext> options) | public virtual DbSet<JourneyPreference> JourneyPreferences { get; set; }
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:37 | public customDbContext(DbContextOptions<customDbContext> options) | public virtual DbSet<Preference> Preferences { get; set; }
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:41 | public customDbContext(DbContextOptions<customDbContext> options) | public virtual DbSet<RideBooking> RideBookings { get; set; }
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:51 | public customDbContext(DbContextOptions<customDbContext> options) | public virtual DbSet<RideMessage> RideMessages { get; set; }
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:53 | public customDbContext(DbContextOptions<customDbContext> options) | public virtual DbSet<RideRequest> RideRequests { get; set; }
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:55 | public customDbContext(DbContextOptions<customDbContext> options) | public virtual DbSet<RideSeat> RideSeats { get; set; }
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:67 | public customDbContext(DbContextOptions<customDbContext> options) | public virtual DbSet<UserPreference> UserPreferences { get; set; }
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:89 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_BookingPickupEstimate_BookingId_RideBooking");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:92 | protected override void OnModelCreating(ModelBuilder modelBuilder) | modelBuilder.Entity<DriverDocument>(entity =>
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:96 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.ToTable("DriverDocument");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:103 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.Property(e => e.VerificationStatus)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:107 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.User).WithMany(p => p.DriverDocuments)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:108 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.UserId)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:109 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_DriverDocument_UserId_User");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:123 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.UserId)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:124 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_EmergencyContact_UserId_User");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:127 | protected override void OnModelCreating(ModelBuilder modelBuilder) | modelBuilder.Entity<GroupInvitation>(entity =>
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:131 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.ToTable("GroupInvitation");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:137 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.Group).WithMany(p => p.GroupInvitations)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:139 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_GroupInvitation_GroupId_RideGroup");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:141 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.ReceiverUser).WithMany(p => p.GroupInvitationReceiverUsers)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:142 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.ReceiverUserId)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:143 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_GroupInvitation_ReceiverUserId_User");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:145 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.SenderUser).WithMany(p => p.GroupInvitationSenderUsers)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:146 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.SenderUserId)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:147 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_GroupInvitation_SenderUserId_User");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:150 | protected override void OnModelCreating(ModelBuilder modelBuilder) | modelBuilder.Entity<GroupMember>(entity =>
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:156 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.Group).WithMany(p => p.GroupMembers)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:158 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_GroupMembers_GroupId_RideGroup");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:160 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.User).WithMany(p => p.GroupMembers)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:161 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.UserId)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:162 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_GroupMembers_UserId_User");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:225 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.ReportedByUserId)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:226 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_IssueReport_ReportedByUserId_User");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:232 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RideBooking).WithMany(p => p.IssueReports)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:235 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_IssueReport_BookingId_RideShareId_RideBooking");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:243 | protected override void OnModelCreating(ModelBuilder modelBuilder) | modelBuilder.Entity<JourneyPreference>(entity =>
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:245 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.ToTable("JourneyPreference");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:247 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.Preference).WithMany(p => p.JourneyPreferences)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:248 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.PreferenceId)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:249 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_JourneyPreference_PreferenceId_Preference");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:251 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RideShare).WithMany(p => p.JourneyPreferences)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:253 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_JourneyPreference_RideShareId_RideShare");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:255 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RiderTripPlan).WithMany(p => p.JourneyPreferences)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:257 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_JourneyPreference_RiderTripPlanId_RiderTripPlan");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:279 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.UserId)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:280 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_Notification_UserId_User");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:282 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RideBooking).WithMany(p => p.Notifications)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:285 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_Notification_BookingId_RideShareId_RideBooking");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:293 | protected override void OnModelCreating(ModelBuilder modelBuilder) | modelBuilder.Entity<Preference>(entity =>
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:295 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.ToTable("Preference");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:297 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.Property(e => e.PreferenceCode)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:300 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.Property(e => e.PreferenceName).HasMaxLength(100);
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:305 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.CreatedByUser).WithMany(p => p.Preferences)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:306 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.CreatedByUserId)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:307 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_Preference_CreatedByUserId_User");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:318 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_Rating_BookingId_RideBooking");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:321 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.ReviewedUserId)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:322 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_Rating_ReviewedUserId_User");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:325 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.ReviewerUserId)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:326 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_Rating_ReviewerUserId_User");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:330 | protected override void OnModelCreating(ModelBuilder modelBuilder) | modelBuilder.Entity<RideBooking>(entity =>
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:334 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.ToTable("RideBooking");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:336 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasIndex(e => new { e.BookingId, e.RideShareId }, "UQ_RideBooking_BookingId_RideShareId").IsUnique();
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:338 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasIndex(e => new { e.BookingId, e.RideShareId, e.RiderUserId }, "UQ_RideBooking_BookingId_RideShareId_RiderUserId").IsUnique();
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:344 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.Property(e => e.RiderUserId).IsRequired();
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:346 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RideRequest).WithMany(p => p.RideBookings)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:347 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasPrincipalKey(p => new { p.RequestId, p.RideShareId, p.RiderUserId })
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:348 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => new { d.RequestId, d.RideShareId, d.RiderUserId })
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:349 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideBooking_RequestId_RideShareId_RiderUserId_RideRequest");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:377 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideCostCalculation_RequestId_RideRequest");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:399 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.UserId)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:400 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideEvent_UserId_User");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:402 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RideBooking).WithMany(p => p.RideEvents)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:405 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideEvent_BookingId_RideShareId_RideBooking");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:418 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.CreatedByUserId)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:419 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideGroup_CreatedByUserId_User");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:445 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.UserId)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:446 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideLiveStatus_UserId_User");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:448 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RideBooking).WithMany(p => p.RideLiveStatuses)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:449 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasPrincipalKey(p => new { p.BookingId, p.RideShareId, p.RiderUserId })
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:450 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => new { d.BookingId, d.RideShareId, d.UserId })
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:451 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideLiveStatus_BookingId_RideShareId_UserId_RideBooking");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:454 | protected override void OnModelCreating(ModelBuilder modelBuilder) | modelBuilder.Entity<RideMessage>(entity =>
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:458 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.ToTable("RideMessage");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:462 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RecipientUser).WithMany(p => p.RideMessageRecipientUsers)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:463 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.RecipientUserId)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:464 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideMessage_RecipientUserId_User");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:466 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.SenderUser).WithMany(p => p.RideMessageSenderUsers)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:467 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.SenderUserId)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:468 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideMessage_SenderUserId_User");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:470 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RideBooking).WithMany(p => p.RideMessages)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:473 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideMessage_BookingId_RideShareId_RideBooking");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:476 | protected override void OnModelCreating(ModelBuilder modelBuilder) | modelBuilder.Entity<RideRequest>(entity =>
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:480 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.ToTable("RideRequest");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:482 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasIndex(e => new { e.RequestId, e.RideShareId, e.RiderUserId }, "UQ_RideRequest_RequestId_RideShareId_RiderUserId").IsUnique();
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:496 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.Property(e => e.RiderUserId).IsRequired();
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:498 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.InitiatedByUser).WithMany(p => p.RideRequestInitiatedByUsers)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:499 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.InitiatedByUserId)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:500 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideRequest_InitiatedByUserId_User");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:502 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RideShare).WithMany(p => p.RideRequests)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:505 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideRequest_RideShareId_RideShare");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:507 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RiderUser).WithMany(p => p.RideRequestRiderUsers)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:508 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.RiderUserId)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:510 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideRequest_RiderUserId_User");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:512 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RiderTripPlan).WithMany(p => p.RideRequests)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:513 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasPrincipalKey(p => new { p.TripPlanId, p.UserId })
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:514 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => new { d.TripPlanId, d.RiderUserId })
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:515 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideRequest_TripPlanId_RiderUserId_RiderTripPlan");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:518 | protected override void OnModelCreating(ModelBuilder modelBuilder) | modelBuilder.Entity<RideSeat>(entity =>
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:520 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.ToTable("RideSeat");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:522 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RideShare).WithMany(p => p.RideSeats)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:524 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideSeat_RideShareId_RideShare");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:526 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RideBooking).WithMany(p => p.RideSeats)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:529 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideSeat_BookingId_RideShareId_RideBooking");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:559 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.DriverUserId)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:560 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideShare_DriverUserId_User");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:572 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasPrincipalKey(p => new { p.VehicleId, p.UserId })
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:573 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => new { d.VehicleId, d.DriverUserId })
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:574 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideShare_VehicleId_DriverUserId_Vehicle");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:583 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasIndex(e => new { e.TripPlanId, e.UserId }, "UQ_RiderTripPlan_TripPlanId_UserId").IsUnique();
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:594 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.Property(e => e.UserId).IsRequired();
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:600 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.UserId)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:602 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RiderTripPlan_UserId_User");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:618 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.SharedByUserId)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:619 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_ShareRide_SharedByUserId_User");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:638 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RideBooking).WithMany(p => p.Stopovers)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:641 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_Stopover_BookingId_RideShareId_RideBooking");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:652 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.Property(e => e.CurrentMode)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:660 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.Property(e => e.PasswordHash).HasMaxLength(512);
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:670 | protected override void OnModelCreating(ModelBuilder modelBuilder) | modelBuilder.Entity<UserPreference>(entity =>
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:672 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasKey(e => new { e.UserId, e.PreferenceId });
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:674 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.ToTable("UserPreference");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:676 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.Preference).WithMany(p => p.UserPreferences)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:677 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.PreferenceId)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:679 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_UserPreference_PreferenceId_Preference");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:681 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.User).WithMany(p => p.UserPreferences)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:682 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.UserId)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:684 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_UserPreference_UserId_User");
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:691 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasIndex(e => new { e.VehicleId, e.UserId }, "UQ_Vehicle_VehicleId_UserId").IsUnique();
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:696 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.Property(e => e.RegistrationNumber).HasMaxLength(30);
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:697 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.Property(e => e.UserId).IsRequired();
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:700 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.UserId)
D:\fyp_Humrah\fyp_Humrah\Data\customDbContext.cs:702 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_Vehicle_UserId_User");
D:\fyp_Humrah\fyp_Humrah\Data\HumrahIdentityDbContext.cs:33 | protected override void OnModelCreating( | .HasColumnName("UserId")
D:\fyp_Humrah\fyp_Humrah\Data\HumrahIdentityDbContext.cs:39 | protected override void OnModelCreating( | entity.Property(x => x.PasswordHash)
D:\fyp_Humrah\fyp_Humrah\Data\HumrahIdentityDbContext.cs:48 | protected override void OnModelCreating( | entity.Property(x => x.CurrentMode)
D:\fyp_Humrah\fyp_Humrah\Data\IdentityEntities\SignupEmergencyContact.cs:8 | type initialization | public int? UserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Booking\AcceptBookingDto.cs:14 | type initialization | public Dictionary<int, bool> AcceptedPreferenceAgreement
D:\fyp_Humrah\fyp_Humrah\DTOs\Booking\BookingResponseDto.cs:13 | type initialization | public int DriverUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Booking\BookingResponseDto.cs:15 | type initialization | public int RiderUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Booking\BookingResponseDto.cs:36 | type initialization | public Dictionary<int, bool> PreferenceAgreement
D:\fyp_Humrah\fyp_Humrah\DTOs\DriverDocuments\DriverDocumentDto.cs:2 | type initialization | namespace fyp_Humrah.DTOs.DriverDocuments;
D:\fyp_Humrah\fyp_Humrah\DTOs\DriverDocuments\DriverDocumentDto.cs:4 | type initialization | public class DriverDocumentDto
D:\fyp_Humrah\fyp_Humrah\DTOs\DriverDocuments\DriverDocumentDto.cs:13 | type initialization | public string? VerificationStatus { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\DriverDocuments\DriverDocumentDto.cs:16 | type initialization | public DateOnly? ExpiryDate { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\DriverRide\DriverRideResponseDto.cs:11 | type initialization | public int DriverUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\DriverRide\DriverRideResponseDto.cs:13 | type initialization | public int? VehicleId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\DriverRide\DriverRideResponseDto.cs:66 | type initialization | // Ride ki saved preferences
D:\fyp_Humrah\fyp_Humrah\DTOs\DriverRide\DriverRideResponseDto.cs:67 | type initialization | public List<RidePreferenceInputDto> Preferences { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\DriverRide\DriverRideResponseDto.cs:68 | type initialization | = new List<RidePreferenceInputDto>();
D:\fyp_Humrah\fyp_Humrah\DTOs\DriverRide\PublishRideRequestDto.cs:6 | type initialization | public class PublishRideRequestDto
D:\fyp_Humrah\fyp_Humrah\DTOs\DriverRide\PublishRideRequestDto.cs:14 | type initialization | public int VehicleId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\DriverRide\PublishRideRequestDto.cs:62 | public List<DriverStopoverDto> Stopovers { get; set; }= new List<DriverStopoverDto>(); | // Ride ke specific preferences
D:\fyp_Humrah\fyp_Humrah\DTOs\DriverRide\PublishRideRequestDto.cs:63 | public List<DriverStopoverDto> Stopovers { get; set; }= new List<DriverStopoverDto>(); | public List<RidePreferenceInputDto> Preferences { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\DriverRide\PublishRideRequestDto.cs:64 | public List<DriverStopoverDto> Stopovers { get; set; }= new List<DriverStopoverDto>(); | = new List<RidePreferenceInputDto>();
D:\fyp_Humrah\fyp_Humrah\DTOs\DriverRide\PublishRideRequestDto.cs:79 | public List<DriverStopoverDto> Stopovers { get; set; }= new List<DriverStopoverDto>(); | public class RidePreferenceInputDto
D:\fyp_Humrah\fyp_Humrah\DTOs\DriverRide\PublishRideRequestDto.cs:81 | public List<DriverStopoverDto> Stopovers { get; set; }= new List<DriverStopoverDto>(); | // Preference ki database ID
D:\fyp_Humrah\fyp_Humrah\DTOs\DriverRide\PublishRideRequestDto.cs:83 | public List<DriverStopoverDto> Stopovers { get; set; }= new List<DriverStopoverDto>(); | public int PreferenceId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\DriverRide\PublishRideRequestDto.cs:85 | public List<DriverStopoverDto> Stopovers { get; set; }= new List<DriverStopoverDto>(); | // Boolean preference ki original value
D:\fyp_Humrah\fyp_Humrah\DTOs\DriverRide\PublishRideRequestDto.cs:88 | public List<DriverStopoverDto> Stopovers { get; set; }= new List<DriverStopoverDto>(); | // Numeric preference ki original value
D:\fyp_Humrah\fyp_Humrah\DTOs\DriverVerification\DriverVerificationRequestDto.cs:25 | type initialization | public DateTime? LicenseExpiryDate { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\DriverVerification\DriverVerificationRequestDto.cs:46 | type initialization | public string RegistrationNumber { get; set; } = string.Empty;
D:\fyp_Humrah\fyp_Humrah\DTOs\DriverVerification\DriverVerificationStatusDto.cs:4 | type initialization | public class DriverVerificationStatusDto
D:\fyp_Humrah\fyp_Humrah\DTOs\DriverVerification\DriverVerificationStatusDto.cs:6 | type initialization | public bool DriverVerified { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Groups\GroupDtos.cs:18 | type initialization | public int CreatorUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Groups\GroupDtos.cs:23 | public List<int> MemberUserIds { get; set; } = new(); | public List<int> MemberUserIds { get; set; } = new();
D:\fyp_Humrah\fyp_Humrah\DTOs\Groups\GroupDtos.cs:29 | public List<int> MemberUserIds { get; set; } = new(); | public int ReceiverUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Groups\GroupDtos.cs:32 | public List<int> MemberUserIds { get; set; } = new(); | public class GroupInvitationDto
D:\fyp_Humrah\fyp_Humrah\DTOs\Groups\GroupDtos.cs:36 | public List<int> MemberUserIds { get; set; } = new(); | public int SenderUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Groups\GroupDtos.cs:37 | public List<int> MemberUserIds { get; set; } = new(); | public int ReceiverUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Groups\GroupDtos.cs:104 | public List<GroupOccurrenceRideDto> Rides { get; set; } = new(); | public int? DriverUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Matching\RideMatchDto.cs:11 | type initialization | public int DriverUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Matching\RideMatchDto.cs:13 | type initialization | public int RiderUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Matching\RideMatchDto.cs:92 | type initialization | public Dictionary<int, bool> PreferenceAgreement
D:\fyp_Humrah\fyp_Humrah\DTOs\Messaging\RideMessageDto.cs:7 | type initialization | public class SendRideMessageDto
D:\fyp_Humrah\fyp_Humrah\DTOs\Messaging\RideMessageDto.cs:22 | type initialization | public class RideMessageDto
D:\fyp_Humrah\fyp_Humrah\DTOs\Messaging\RideMessageDto.cs:27 | type initialization | public int SenderUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Messaging\RideMessageDto.cs:28 | type initialization | public int RecipientUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Messaging\RideMessageDto.cs:37 | type initialization | public class RideMessagePageDto
D:\fyp_Humrah\fyp_Humrah\DTOs\Messaging\RideMessageDto.cs:41 | type initialization | public int OtherUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Messaging\RideMessageDto.cs:43 | public List<RideMessageDto> Items { get; set; } = new(); | public List<RideMessageDto> Items { get; set; } = new();
D:\fyp_Humrah\fyp_Humrah\DTOs\Messaging\RideMessageDto.cs:53 | public List<RideMessageDto> Items { get; set; } = new(); | public int OtherUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Messaging\RideMessageDto.cs:58 | public List<RideMessageDto> Items { get; set; } = new(); | public RideMessageDto? LastMessage { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Notifications\NotificationDto.cs:29 | public List<NotificationDto> Items { get; set; } = new(); | public int UserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Profile\DriverEligibilityDto.cs:5 | type initialization | public bool DriverVerified { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Profile\DriverPreferenceDto.cs:4 | type initialization | public class DriverPreferenceDto
D:\fyp_Humrah\fyp_Humrah\DTOs\Profile\DriverPreferenceDto.cs:6 | type initialization | public int PreferenceId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Profile\DriverPreferenceDto.cs:8 | type initialization | public string? PreferenceCode { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Profile\DriverPreferenceDto.cs:10 | type initialization | public string? PreferenceName { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Profile\MyProfileDto.cs:5 | type initialization | public int UserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Profile\MyProfileDto.cs:14 | type initialization | public string? CurrentMode { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Profile\MyProfileDto.cs:16 | type initialization | public bool DriverVerified { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Profile\RiderPreferenceDto.cs:3 | type initialization | public class RiderPreferenceDto
D:\fyp_Humrah\fyp_Humrah\DTOs\Profile\RiderPreferenceDto.cs:5 | type initialization | public int PreferenceId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Profile\RiderPreferenceDto.cs:7 | type initialization | public string? PreferenceCode { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Profile\RiderPreferenceDto.cs:9 | type initialization | public string? PreferenceName { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Profile\SaveDriverPreferencesDto.cs:6 | type initialization | public class SaveDriverPreferencesDto
D:\fyp_Humrah\fyp_Humrah\DTOs\Profile\SaveDriverPreferencesDto.cs:9 | type initialization | public List<DriverPreferenceValueDto> Preferences
D:\fyp_Humrah\fyp_Humrah\DTOs\Profile\SaveDriverPreferencesDto.cs:13 | type initialization | public class DriverPreferenceValueDto
D:\fyp_Humrah\fyp_Humrah\DTOs\Profile\SaveDriverPreferencesDto.cs:15 | type initialization | public int PreferenceId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Profile\SaveRiderPreferencesDto.cs:3 | type initialization | public class SaveRiderPreferencesDto
D:\fyp_Humrah\fyp_Humrah\DTOs\Profile\SaveRiderPreferencesDto.cs:4 | type initialization | {    // Flutter saari selected preferences bhejega
D:\fyp_Humrah\fyp_Humrah\DTOs\Profile\SaveRiderPreferencesDto.cs:5 | type initialization | public List<RiderPreferenceValueDto> Preferences
D:\fyp_Humrah\fyp_Humrah\DTOs\Profile\SaveRiderPreferencesDto.cs:8 | type initialization | public class RiderPreferenceValueDto
D:\fyp_Humrah\fyp_Humrah\DTOs\Profile\SaveRiderPreferencesDto.cs:10 | type initialization | public int PreferenceId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Ratings\RatingStatusDto.cs:10 | type initialization | public int ReviewedUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\RideLifecycle\RideLifecycleDto.cs:7 | type initialization | public int DriverUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\RideLifecycle\RideLifecycleDto.cs:59 | type initialization | public int RiderUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\RideRequest\CreateRideRequestDto.cs:3 | type initialization | namespace fyp_Humrah.DTOs.RideRequest
D:\fyp_Humrah\fyp_Humrah\DTOs\RideRequest\CreateRideRequestDto.cs:5 | type initialization | public class CreateRideRequestDto
D:\fyp_Humrah\fyp_Humrah\DTOs\RideRequest\CreateRideRequestDto.cs:22 | type initialization | public Dictionary<int, bool> AcceptedPreferenceAgreement
D:\fyp_Humrah\fyp_Humrah\DTOs\RideRequest\RideRequestResponseDto.cs:3 | type initialization | namespace fyp_Humrah.DTOs.RideRequest
D:\fyp_Humrah\fyp_Humrah\DTOs\RideRequest\RideRequestResponseDto.cs:5 | type initialization | public class RideRequestResponseDto
D:\fyp_Humrah\fyp_Humrah\DTOs\RideRequest\RideRequestResponseDto.cs:13 | type initialization | public int DriverUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\RideRequest\RideRequestResponseDto.cs:15 | type initialization | public int RiderUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\RideRequest\RideRequestResponseDto.cs:18 | type initialization | public int InitiatedByUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\RideRequest\RideRequestResponseDto.cs:21 | type initialization | public int RecipientUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\RideRequest\RideRequestResponseDto.cs:49 | type initialization | // Journey ki agreed preferences
D:\fyp_Humrah\fyp_Humrah\DTOs\RideRequest\RideRequestResponseDto.cs:50 | type initialization | public Dictionary<int, bool> PreferenceAgreement
D:\fyp_Humrah\fyp_Humrah\DTOs\RiderTripPlan\CreateTripPlanDto.cs:58 | type initialization | // Journey ki specific preferences
D:\fyp_Humrah\fyp_Humrah\DTOs\RiderTripPlan\CreateTripPlanDto.cs:59 | type initialization | public List<RidePreferenceInputDto> Preferences
D:\fyp_Humrah\fyp_Humrah\DTOs\RiderTripPlan\CreateTripPlanDto.cs:63 | type initialization | } = new List<RidePreferenceInputDto>();
D:\fyp_Humrah\fyp_Humrah\DTOs\RiderTripPlan\TripPlanResponseDto.cs:13 | type initialization | public int UserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\RiderTripPlan\TripPlanResponseDto.cs:50 | type initialization | // Saved preferences
D:\fyp_Humrah\fyp_Humrah\DTOs\RiderTripPlan\TripPlanResponseDto.cs:51 | type initialization | public List<RidePreferenceInputDto> Preferences
D:\fyp_Humrah\fyp_Humrah\DTOs\RiderTripPlan\TripPlanResponseDto.cs:55 | type initialization | } = new List<RidePreferenceInputDto>();
D:\fyp_Humrah\fyp_Humrah\DTOs\RideTracking\RideTrackingDto.cs:5 | type initialization | public int UserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Vehicle\VehicleDto.cs:6 | type initialization | public int VehicleId { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Vehicle\VehicleDto.cs:16 | type initialization | public string? RegistrationNumber { get; set; }
D:\fyp_Humrah\fyp_Humrah\DTOs\Vehicle\VehicleDto.cs:22 | type initialization | public bool IsVerified { get; set; }
D:\fyp_Humrah\fyp_Humrah\Hubs\HumRahHub.cs:1 | type initialization | using Microsoft.AspNetCore.Authentication.JwtBearer;
D:\fyp_Humrah\fyp_Humrah\Hubs\HumRahHub.cs:9 | type initialization | // Authorize: bina valid JWT ke connection allow nahi hoga.
D:\fyp_Humrah\fyp_Humrah\Hubs\HumRahHub.cs:11 | type initialization | JwtBearerDefaults.AuthenticationScheme)]
D:\fyp_Humrah\fyp_Humrah\Hubs\HumRahHub.cs:24 | public HumRahHub(ILogger<HumRahHub> logger) | // UserIdentifier custom IUserIdProvider se milti hai.
D:\fyp_Humrah\fyp_Humrah\Hubs\HumRahHub.cs:25 | private string OwnUserId() | private string OwnUserId()
D:\fyp_Humrah\fyp_Humrah\Hubs\HumRahHub.cs:27 | private string OwnUserId() | if (Context.UserIdentifier == null)
D:\fyp_Humrah\fyp_Humrah\Hubs\HumRahHub.cs:30 | private string OwnUserId() | return Context.UserIdentifier;
D:\fyp_Humrah\fyp_Humrah\Hubs\HumRahHub.cs:38 | private string OwnGroup() | return "user:" + OwnUserId();
D:\fyp_Humrah\fyp_Humrah\Hubs\HumRahHub.cs:45 | public override async Task OnConnectedAsync() | if (Context.UserIdentifier == null)
D:\fyp_Humrah\fyp_Humrah\Hubs\HumRahHub.cs:74 | public DateTimeOffset Ping() | OwnUserId();
D:\fyp_Humrah\fyp_Humrah\Hubs\HumRahHub.cs:82 | public async Task RequestSync() | OwnUserId();
D:\fyp_Humrah\fyp_Humrah\Infrastructure\AccountWriteLock.cs:8 | internal static Task<bool> AcquireAsync(customDbContext db, int userId) | internal static Task<bool> AcquireAsync(customDbContext db, int userId)
D:\fyp_Humrah\fyp_Humrah\Infrastructure\AccountWriteLock.cs:13 | internal static Task<bool> AcquireAsync(customDbContext db, int userId) | WHERE UserId = {userId}")
D:\fyp_Humrah\fyp_Humrah\Infrastructure\TestEnvironmentGuard.cs:20 | public static async Task ConfigureAsync(WebApplicationBuilder builder) | string? signingKey = Environment.GetEnvironmentVariable("HUMRAH_TEST_JWT_KEY");
D:\fyp_Humrah\fyp_Humrah\Infrastructure\TestEnvironmentGuard.cs:24 | public static async Task ConfigureAsync(WebApplicationBuilder builder) | signingKey != builder.Configuration["Jwt:Key"] ||
D:\fyp_Humrah\fyp_Humrah\Infrastructure\TestEnvironmentGuard.cs:25 | public static async Task ConfigureAsync(WebApplicationBuilder builder) | builder.Configuration["Jwt:Issuer"] != "HumRah.Testing" ||
D:\fyp_Humrah\fyp_Humrah\Infrastructure\TestEnvironmentGuard.cs:26 | public static async Task ConfigureAsync(WebApplicationBuilder builder) | builder.Configuration["Jwt:Audience"] != "HumRah.Testing" ||
D:\fyp_Humrah\fyp_Humrah\Infrastructure\TestEnvironmentGuard.cs:121 | internal static void RegisterSetupEvidence(WebApplication app) | settings.UserID != expectedConnection.UserID ||
D:\fyp_Humrah\fyp_Humrah\Infrastructure\TestEnvironmentGuard.cs:144 | internal static void RegisterSetupEvidence(WebApplication app) | Directory.CreateDirectory(Path.Combine(uploads, "DriverDocuments"));
D:\fyp_Humrah\fyp_Humrah\Infrastructure\TestEnvironmentGuard.cs:171 | internal static string GetUploadsRoot(string contentRoot) | foreach (string name in new[] { "DriverDocuments", "ProfilePhotos" })
D:\fyp_Humrah\fyp_Humrah\Models\BookingPickupEstimate.cs:28 | type initialization | public virtual RideBooking Booking { get; set; } = null!;
D:\fyp_Humrah\fyp_Humrah\Models\DriverDocument.cs:6 | type initialization | public partial class DriverDocument
D:\fyp_Humrah\fyp_Humrah\Models\DriverDocument.cs:10 | type initialization | public int? UserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\DriverDocument.cs:18 | type initialization | public DateOnly? ExpiryDate { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\DriverDocument.cs:20 | type initialization | public string? VerificationStatus { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\EmergencyContact.cs:10 | type initialization | public int? UserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:22 | public fyp_HumrahContext(DbContextOptions<fyp_HumrahContext> options) | public virtual DbSet<DriverDocument> DriverDocuments { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:26 | public fyp_HumrahContext(DbContextOptions<fyp_HumrahContext> options) | public virtual DbSet<GroupInvitation> GroupInvitations { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:28 | public fyp_HumrahContext(DbContextOptions<fyp_HumrahContext> options) | public virtual DbSet<GroupMember> GroupMembers { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:38 | public fyp_HumrahContext(DbContextOptions<fyp_HumrahContext> options) | public virtual DbSet<JourneyPreference> JourneyPreferences { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:42 | public fyp_HumrahContext(DbContextOptions<fyp_HumrahContext> options) | public virtual DbSet<Preference> Preferences { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:46 | public fyp_HumrahContext(DbContextOptions<fyp_HumrahContext> options) | public virtual DbSet<RideBooking> RideBookings { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:56 | public fyp_HumrahContext(DbContextOptions<fyp_HumrahContext> options) | public virtual DbSet<RideMessage> RideMessages { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:58 | public fyp_HumrahContext(DbContextOptions<fyp_HumrahContext> options) | public virtual DbSet<RideRequest> RideRequests { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:60 | public fyp_HumrahContext(DbContextOptions<fyp_HumrahContext> options) | public virtual DbSet<RideSeat> RideSeats { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:72 | public fyp_HumrahContext(DbContextOptions<fyp_HumrahContext> options) | public virtual DbSet<UserPreference> UserPreferences { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:98 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_BookingPickupEstimate_BookingId_RideBooking");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:101 | protected override void OnModelCreating(ModelBuilder modelBuilder) | modelBuilder.Entity<DriverDocument>(entity =>
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:105 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.ToTable("DriverDocument");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:112 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.Property(e => e.VerificationStatus)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:116 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.User).WithMany(p => p.DriverDocuments)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:117 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.UserId)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:118 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_DriverDocument_UserId_User");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:132 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.UserId)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:133 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_EmergencyContact_UserId_User");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:136 | protected override void OnModelCreating(ModelBuilder modelBuilder) | modelBuilder.Entity<GroupInvitation>(entity =>
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:140 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.ToTable("GroupInvitation");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:146 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.Group).WithMany(p => p.GroupInvitations)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:148 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_GroupInvitation_GroupId_RideGroup");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:150 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.ReceiverUser).WithMany(p => p.GroupInvitationReceiverUsers)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:151 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.ReceiverUserId)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:152 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_GroupInvitation_ReceiverUserId_User");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:154 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.SenderUser).WithMany(p => p.GroupInvitationSenderUsers)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:155 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.SenderUserId)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:156 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_GroupInvitation_SenderUserId_User");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:159 | protected override void OnModelCreating(ModelBuilder modelBuilder) | modelBuilder.Entity<GroupMember>(entity =>
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:165 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.Group).WithMany(p => p.GroupMembers)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:167 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_GroupMembers_GroupId_RideGroup");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:169 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.User).WithMany(p => p.GroupMembers)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:170 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.UserId)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:171 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_GroupMembers_UserId_User");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:234 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.ReportedByUserId)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:235 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_IssueReport_ReportedByUserId_User");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:241 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RideBooking).WithMany(p => p.IssueReports)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:244 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_IssueReport_BookingId_RideShareId_RideBooking");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:252 | protected override void OnModelCreating(ModelBuilder modelBuilder) | modelBuilder.Entity<JourneyPreference>(entity =>
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:254 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.ToTable("JourneyPreference");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:256 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.Preference).WithMany(p => p.JourneyPreferences)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:257 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.PreferenceId)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:258 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_JourneyPreference_PreferenceId_Preference");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:260 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RideShare).WithMany(p => p.JourneyPreferences)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:262 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_JourneyPreference_RideShareId_RideShare");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:264 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RiderTripPlan).WithMany(p => p.JourneyPreferences)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:266 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_JourneyPreference_RiderTripPlanId_RiderTripPlan");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:288 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.UserId)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:289 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_Notification_UserId_User");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:291 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RideBooking).WithMany(p => p.Notifications)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:294 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_Notification_BookingId_RideShareId_RideBooking");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:302 | protected override void OnModelCreating(ModelBuilder modelBuilder) | modelBuilder.Entity<Preference>(entity =>
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:304 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.ToTable("Preference");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:306 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.Property(e => e.PreferenceCode)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:309 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.Property(e => e.PreferenceName).HasMaxLength(100);
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:314 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.CreatedByUser).WithMany(p => p.Preferences)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:315 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.CreatedByUserId)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:316 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_Preference_CreatedByUserId_User");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:327 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_Rating_BookingId_RideBooking");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:330 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.ReviewedUserId)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:331 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_Rating_ReviewedUserId_User");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:334 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.ReviewerUserId)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:335 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_Rating_ReviewerUserId_User");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:338 | protected override void OnModelCreating(ModelBuilder modelBuilder) | modelBuilder.Entity<RideBooking>(entity =>
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:342 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.ToTable("RideBooking");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:344 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasIndex(e => new { e.BookingId, e.RideShareId }, "UQ_RideBooking_BookingId_RideShareId").IsUnique();
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:346 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasIndex(e => new { e.BookingId, e.RideShareId, e.RiderUserId }, "UQ_RideBooking_BookingId_RideShareId_RiderUserId").IsUnique();
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:352 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.Property(e => e.RiderUserId).IsRequired();
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:354 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RideRequest).WithMany(p => p.RideBookings)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:355 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasPrincipalKey(p => new { p.RequestId, p.RideShareId, p.RiderUserId })
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:356 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => new { d.RequestId, d.RideShareId, d.RiderUserId })
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:357 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideBooking_RequestId_RideShareId_RiderUserId_RideRequest");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:386 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideCostCalculation_RequestId_RideRequest");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:408 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.UserId)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:409 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideEvent_UserId_User");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:411 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RideBooking).WithMany(p => p.RideEvents)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:414 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideEvent_BookingId_RideShareId_RideBooking");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:427 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.CreatedByUserId)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:428 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideGroup_CreatedByUserId_User");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:454 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.UserId)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:455 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideLiveStatus_UserId_User");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:457 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RideBooking).WithMany(p => p.RideLiveStatuses)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:458 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasPrincipalKey(p => new { p.BookingId, p.RideShareId, p.RiderUserId })
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:459 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => new { d.BookingId, d.RideShareId, d.UserId })
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:460 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideLiveStatus_BookingId_RideShareId_UserId_RideBooking");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:463 | protected override void OnModelCreating(ModelBuilder modelBuilder) | modelBuilder.Entity<RideMessage>(entity =>
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:467 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.ToTable("RideMessage");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:471 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RecipientUser).WithMany(p => p.RideMessageRecipientUsers)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:472 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.RecipientUserId)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:473 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideMessage_RecipientUserId_User");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:475 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.SenderUser).WithMany(p => p.RideMessageSenderUsers)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:476 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.SenderUserId)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:477 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideMessage_SenderUserId_User");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:479 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RideBooking).WithMany(p => p.RideMessages)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:482 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideMessage_BookingId_RideShareId_RideBooking");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:485 | protected override void OnModelCreating(ModelBuilder modelBuilder) | modelBuilder.Entity<RideRequest>(entity =>
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:489 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.ToTable("RideRequest");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:491 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasIndex(e => new { e.RequestId, e.RideShareId, e.RiderUserId }, "UQ_RideRequest_RequestId_RideShareId_RiderUserId").IsUnique();
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:505 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.Property(e => e.RiderUserId).IsRequired();
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:507 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.InitiatedByUser).WithMany(p => p.RideRequestInitiatedByUsers)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:508 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.InitiatedByUserId)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:509 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideRequest_InitiatedByUserId_User");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:511 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RideShare).WithMany(p => p.RideRequests)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:514 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideRequest_RideShareId_RideShare");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:516 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RiderUser).WithMany(p => p.RideRequestRiderUsers)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:517 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.RiderUserId)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:519 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideRequest_RiderUserId_User");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:521 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RiderTripPlan).WithMany(p => p.RideRequests)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:522 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasPrincipalKey(p => new { p.TripPlanId, p.UserId })
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:523 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => new { d.TripPlanId, d.RiderUserId })
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:524 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideRequest_TripPlanId_RiderUserId_RiderTripPlan");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:527 | protected override void OnModelCreating(ModelBuilder modelBuilder) | modelBuilder.Entity<RideSeat>(entity =>
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:529 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.ToTable("RideSeat");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:531 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RideShare).WithMany(p => p.RideSeats)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:533 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideSeat_RideShareId_RideShare");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:535 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RideBooking).WithMany(p => p.RideSeats)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:538 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideSeat_BookingId_RideShareId_RideBooking");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:566 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.DriverUserId)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:567 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideShare_DriverUserId_User");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:579 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasPrincipalKey(p => new { p.VehicleId, p.UserId })
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:580 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => new { d.VehicleId, d.DriverUserId })
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:581 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RideShare_VehicleId_DriverUserId_Vehicle");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:590 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasIndex(e => new { e.TripPlanId, e.UserId }, "UQ_RiderTripPlan_TripPlanId_UserId").IsUnique();
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:601 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.Property(e => e.UserId).IsRequired();
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:604 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.UserId)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:606 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_RiderTripPlan_UserId_User");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:622 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.SharedByUserId)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:623 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_ShareRide_SharedByUserId_User");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:642 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.RideBooking).WithMany(p => p.Stopovers)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:645 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_Stopover_BookingId_RideShareId_RideBooking");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:652 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.Property(e => e.CurrentMode)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:657 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.Property(e => e.PasswordHash).HasMaxLength(512);
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:663 | protected override void OnModelCreating(ModelBuilder modelBuilder) | modelBuilder.Entity<UserPreference>(entity =>
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:665 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasKey(e => new { e.UserId, e.PreferenceId });
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:667 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.ToTable("UserPreference");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:669 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.Preference).WithMany(p => p.UserPreferences)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:670 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.PreferenceId)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:672 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_UserPreference_PreferenceId_Preference");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:674 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasOne(d => d.User).WithMany(p => p.UserPreferences)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:675 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.UserId)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:677 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_UserPreference_UserId_User");
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:684 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.HasIndex(e => new { e.VehicleId, e.UserId }, "UQ_Vehicle_VehicleId_UserId").IsUnique();
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:689 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.Property(e => e.RegistrationNumber).HasMaxLength(30);
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:690 | protected override void OnModelCreating(ModelBuilder modelBuilder) | entity.Property(e => e.UserId).IsRequired();
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:693 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasForeignKey(d => d.UserId)
D:\fyp_Humrah\fyp_Humrah\Models\fyp_HumrahContext.cs:695 | protected override void OnModelCreating(ModelBuilder modelBuilder) | .HasConstraintName("FK_Vehicle_UserId_User");
D:\fyp_Humrah\fyp_Humrah\Models\GroupInvitation.cs:6 | type initialization | public partial class GroupInvitation
D:\fyp_Humrah\fyp_Humrah\Models\GroupInvitation.cs:12 | type initialization | public int? SenderUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\GroupInvitation.cs:14 | type initialization | public int? ReceiverUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\GroupMember.cs:6 | type initialization | public partial class GroupMember
D:\fyp_Humrah\fyp_Humrah\Models\GroupMember.cs:8 | type initialization | public int GroupMemberId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\GroupMember.cs:12 | type initialization | public int? UserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\IssueReport.cs:10 | type initialization | public int? ReportedByUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\IssueReport.cs:30 | type initialization | public virtual RideBooking? RideBooking { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\JourneyPreference.cs:6 | type initialization | public partial class JourneyPreference
D:\fyp_Humrah\fyp_Humrah\Models\JourneyPreference.cs:8 | type initialization | public int JourneyPreferenceId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\JourneyPreference.cs:10 | type initialization | public int? PreferenceId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\JourneyPreference.cs:21 | type initialization | public virtual Preference? Preference { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\Notification.cs:10 | type initialization | public int? UserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\Notification.cs:40 | type initialization | public virtual RideBooking? RideBooking { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\Preference.cs:6 | type initialization | public partial class Preference
D:\fyp_Humrah\fyp_Humrah\Models\Preference.cs:8 | type initialization | public int PreferenceId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\Preference.cs:10 | type initialization | public string? PreferenceCode { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\Preference.cs:12 | type initialization | public string? PreferenceName { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\Preference.cs:16 | type initialization | public int? CreatedByUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\Preference.cs:20 | public virtual ICollection<JourneyPreference> JourneyPreferences { get; set; } = new List<JourneyPreference>(); | public virtual ICollection<JourneyPreference> JourneyPreferences { get; set; } = new List<JourneyPreference>();
D:\fyp_Humrah\fyp_Humrah\Models\Preference.cs:22 | public virtual ICollection<UserPreference> UserPreferences { get; set; } = new List<UserPreference>(); | public virtual ICollection<UserPreference> UserPreferences { get; set; } = new List<UserPreference>();
D:\fyp_Humrah\fyp_Humrah\Models\Rating.cs:12 | type initialization | public int? ReviewerUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\Rating.cs:14 | type initialization | public int? ReviewedUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\Rating.cs:22 | type initialization | public virtual RideBooking? Booking { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\RideBooking.cs:6 | type initialization | public partial class RideBooking
D:\fyp_Humrah\fyp_Humrah\Models\RideBooking.cs:14 | type initialization | public int? RiderUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\RideBooking.cs:38 | public virtual ICollection<RideMessage> RideMessages { get; set; } = new List<RideMessage>(); | public virtual ICollection<RideMessage> RideMessages { get; set; } = new List<RideMessage>();
D:\fyp_Humrah\fyp_Humrah\Models\RideBooking.cs:40 | public virtual ICollection<RideMessage> RideMessages { get; set; } = new List<RideMessage>(); | public virtual RideRequest? RideRequest { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\RideBooking.cs:42 | public virtual ICollection<RideSeat> RideSeats { get; set; } = new List<RideSeat>(); | public virtual ICollection<RideSeat> RideSeats { get; set; } = new List<RideSeat>();
D:\fyp_Humrah\fyp_Humrah\Models\RideCostCalculation.cs:42 | type initialization | public virtual RideRequest? Request { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\RideEvent.cs:14 | type initialization | public int? UserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\RideEvent.cs:26 | public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>(); | public virtual RideBooking? RideBooking { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\RideGroup.cs:10 | type initialization | public int? CreatedByUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\RideGroup.cs:22 | public virtual ICollection<GroupInvitation> GroupInvitations { get; set; } = new List<GroupInvitation>(); | public virtual ICollection<GroupInvitation> GroupInvitations { get; set; } = new List<GroupInvitation>();
D:\fyp_Humrah\fyp_Humrah\Models\RideGroup.cs:24 | public virtual ICollection<GroupMember> GroupMembers { get; set; } = new List<GroupMember>(); | public virtual ICollection<GroupMember> GroupMembers { get; set; } = new List<GroupMember>();
D:\fyp_Humrah\fyp_Humrah\Models\RideLiveStatus.cs:12 | type initialization | public int? UserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\RideLiveStatus.cs:46 | type initialization | public virtual RideBooking? RideBooking { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\RideMessage.cs:6 | type initialization | public partial class RideMessage
D:\fyp_Humrah\fyp_Humrah\Models\RideMessage.cs:14 | type initialization | public int? SenderUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\RideMessage.cs:16 | type initialization | public int? RecipientUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\RideMessage.cs:26 | type initialization | public virtual RideBooking? RideBooking { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\RideRequest.cs:6 | type initialization | public partial class RideRequest
D:\fyp_Humrah\fyp_Humrah\Models\RideRequest.cs:12 | type initialization | public int? RiderUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\RideRequest.cs:14 | type initialization | public int? InitiatedByUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\RideRequest.cs:38 | type initialization | public string? PreferenceAgreementJson { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\RideRequest.cs:46 | public virtual ICollection<RideBooking> RideBookings { get; set; } = new List<RideBooking>(); | public virtual ICollection<RideBooking> RideBookings { get; set; } = new List<RideBooking>();
D:\fyp_Humrah\fyp_Humrah\Models\RiderTripPlan.cs:10 | type initialization | public int? UserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\RiderTripPlan.cs:38 | public virtual ICollection<JourneyPreference> JourneyPreferences { get; set; } = new List<JourneyPreference>(); | public virtual ICollection<JourneyPreference> JourneyPreferences { get; set; } = new List<JourneyPreference>();
D:\fyp_Humrah\fyp_Humrah\Models\RiderTripPlan.cs:40 | public virtual ICollection<RideRequest> RideRequests { get; set; } = new List<RideRequest>(); | public virtual ICollection<RideRequest> RideRequests { get; set; } = new List<RideRequest>();
D:\fyp_Humrah\fyp_Humrah\Models\RideSeat.cs:6 | type initialization | public partial class RideSeat
D:\fyp_Humrah\fyp_Humrah\Models\RideSeat.cs:8 | type initialization | public int RideSeatId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\RideSeat.cs:16 | type initialization | public virtual RideBooking? RideBooking { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\RideShare.cs:10 | type initialization | public int? DriverUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\RideShare.cs:12 | type initialization | public int? VehicleId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\RideShare.cs:60 | public virtual ICollection<JourneyPreference> JourneyPreferences { get; set; } = new List<JourneyPreference>(); | public virtual ICollection<JourneyPreference> JourneyPreferences { get; set; } = new List<JourneyPreference>();
D:\fyp_Humrah\fyp_Humrah\Models\RideShare.cs:68 | public virtual ICollection<RideRequest> RideRequests { get; set; } = new List<RideRequest>(); | public virtual ICollection<RideRequest> RideRequests { get; set; } = new List<RideRequest>();
D:\fyp_Humrah\fyp_Humrah\Models\RideShare.cs:70 | public virtual ICollection<RideSeat> RideSeats { get; set; } = new List<RideSeat>(); | public virtual ICollection<RideSeat> RideSeats { get; set; } = new List<RideSeat>();
D:\fyp_Humrah\fyp_Humrah\Models\ShareRide.cs:12 | type initialization | public int? SharedByUserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\Stopover.cs:28 | type initialization | public virtual RideBooking? RideBooking { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\User.cs:8 | type initialization | public int UserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\User.cs:18 | type initialization | public string? PasswordHash { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\User.cs:24 | type initialization | public string? CurrentMode { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\User.cs:26 | type initialization | public bool? DriverVerified { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\User.cs:38 | type initialization | public string? SecurityStamp { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\User.cs:48 | public virtual ICollection<DriverDocument> DriverDocuments { get; set; } = new List<DriverDocument>(); | public virtual ICollection<DriverDocument> DriverDocuments { get; set; } = new List<DriverDocument>();
D:\fyp_Humrah\fyp_Humrah\Models\User.cs:52 | public virtual ICollection<GroupInvitation> GroupInvitationReceiverUsers { get; set; } = new List<GroupInvitation>(); | public virtual ICollection<GroupInvitation> GroupInvitationReceiverUsers { get; set; } = new List<GroupInvitation>();
D:\fyp_Humrah\fyp_Humrah\Models\User.cs:54 | public virtual ICollection<GroupInvitation> GroupInvitationSenderUsers { get; set; } = new List<GroupInvitation>(); | public virtual ICollection<GroupInvitation> GroupInvitationSenderUsers { get; set; } = new List<GroupInvitation>();
D:\fyp_Humrah\fyp_Humrah\Models\User.cs:56 | public virtual ICollection<GroupMember> GroupMembers { get; set; } = new List<GroupMember>(); | public virtual ICollection<GroupMember> GroupMembers { get; set; } = new List<GroupMember>();
D:\fyp_Humrah\fyp_Humrah\Models\User.cs:62 | public virtual ICollection<Preference> Preferences { get; set; } = new List<Preference>(); | public virtual ICollection<Preference> Preferences { get; set; } = new List<Preference>();
D:\fyp_Humrah\fyp_Humrah\Models\User.cs:74 | public virtual ICollection<RideMessage> RideMessageRecipientUsers { get; set; } = new List<RideMessage>(); | public virtual ICollection<RideMessage> RideMessageRecipientUsers { get; set; } = new List<RideMessage>();
D:\fyp_Humrah\fyp_Humrah\Models\User.cs:76 | public virtual ICollection<RideMessage> RideMessageSenderUsers { get; set; } = new List<RideMessage>(); | public virtual ICollection<RideMessage> RideMessageSenderUsers { get; set; } = new List<RideMessage>();
D:\fyp_Humrah\fyp_Humrah\Models\User.cs:78 | public virtual ICollection<RideRequest> RideRequestInitiatedByUsers { get; set; } = new List<RideRequest>(); | public virtual ICollection<RideRequest> RideRequestInitiatedByUsers { get; set; } = new List<RideRequest>();
D:\fyp_Humrah\fyp_Humrah\Models\User.cs:80 | public virtual ICollection<RideRequest> RideRequestRiderUsers { get; set; } = new List<RideRequest>(); | public virtual ICollection<RideRequest> RideRequestRiderUsers { get; set; } = new List<RideRequest>();
D:\fyp_Humrah\fyp_Humrah\Models\User.cs:88 | public virtual ICollection<UserPreference> UserPreferences { get; set; } = new List<UserPreference>(); | public virtual ICollection<UserPreference> UserPreferences { get; set; } = new List<UserPreference>();
D:\fyp_Humrah\fyp_Humrah\Models\UserPreference.cs:6 | type initialization | public partial class UserPreference
D:\fyp_Humrah\fyp_Humrah\Models\UserPreference.cs:8 | type initialization | public int UserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\UserPreference.cs:10 | type initialization | public int PreferenceId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\UserPreference.cs:17 | type initialization | public virtual Preference Preference { get; set; } = null!;
D:\fyp_Humrah\fyp_Humrah\Models\Vehicle.cs:8 | type initialization | public int VehicleId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\Vehicle.cs:10 | type initialization | public int? UserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\Vehicle.cs:20 | type initialization | public string? RegistrationNumber { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\Vehicle.cs:24 | type initialization | public bool? IsVerified { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\Identity\HumrahIdentityUser.cs:11 | type initialization | public string? CurrentMode { get; set; }
D:\fyp_Humrah\fyp_Humrah\Models\Identity\HumrahIdentityUser.cs:13 | type initialization | public bool? DriverVerified { get; set; }
D:\fyp_Humrah\fyp_Humrah\Services\Authentication\Jwt\IJwtTokenService.cs:1 | type initialization | namespace fyp_Humrah.Services.Authentication.Jwt
D:\fyp_Humrah\fyp_Humrah\Services\Authentication\Jwt\IJwtTokenService.cs:3 | type initialization | public interface IJwtTokenService
D:\fyp_Humrah\fyp_Humrah\Services\Authentication\Jwt\IJwtTokenService.cs:5 | type initialization | string GenerateToken(int userId);
D:\fyp_Humrah\fyp_Humrah\Services\Authentication\Jwt\JwtTokenService.cs:3 | type initialization | using System.Security.Claims;
D:\fyp_Humrah\fyp_Humrah\Services\Authentication\Jwt\JwtTokenService.cs:5 | type initialization | namespace fyp_Humrah.Services.Authentication.Jwt
D:\fyp_Humrah\fyp_Humrah\Services\Authentication\Jwt\JwtTokenService.cs:7 | type initialization | public class JwtTokenService:IJwtTokenService
D:\fyp_Humrah\fyp_Humrah\Services\Authentication\Jwt\JwtTokenService.cs:11 | public JwtTokenService(IConfiguration configuration) | public JwtTokenService(IConfiguration configuration)
D:\fyp_Humrah\fyp_Humrah\Services\Authentication\Jwt\JwtTokenService.cs:16 | public string GenerateToken(int userId) | public string GenerateToken(int userId)
D:\fyp_Humrah\fyp_Humrah\Services\Authentication\Jwt\JwtTokenService.cs:18 | public string GenerateToken(int userId) | string secretKey = _configuration["Jwt:Key"]//dev secret folder me save ki thi wahan se retrv krega
D:\fyp_Humrah\fyp_Humrah\Services\Authentication\Jwt\JwtTokenService.cs:20 | public string GenerateToken(int userId) | "JWT secret key is missing."
D:\fyp_Humrah\fyp_Humrah\Services\Authentication\Jwt\JwtTokenService.cs:27 | public string GenerateToken(int userId) | "JWT signing key must be at least 32 bytes."
D:\fyp_Humrah\fyp_Humrah\Services\Authentication\Jwt\JwtTokenService.cs:39 | public string GenerateToken(int userId) | var claims = new[]
D:\fyp_Humrah\fyp_Humrah\Services\Authentication\Jwt\JwtTokenService.cs:41 | public string GenerateToken(int userId) | new Claim(
D:\fyp_Humrah\fyp_Humrah\Services\Authentication\Jwt\JwtTokenService.cs:42 | public string GenerateToken(int userId) | JwtRegisteredClaimNames.Sub,//kis user ko represent krta h like id
D:\fyp_Humrah\fyp_Humrah\Services\Authentication\Jwt\JwtTokenService.cs:43 | public string GenerateToken(int userId) | userId.ToString()
D:\fyp_Humrah\fyp_Humrah\Services\Authentication\Jwt\JwtTokenService.cs:46 | public string GenerateToken(int userId) | new Claim(
D:\fyp_Humrah\fyp_Humrah\Services\Authentication\Jwt\JwtTokenService.cs:47 | public string GenerateToken(int userId) | JwtRegisteredClaimNames.Jti,//token identifier
D:\fyp_Humrah\fyp_Humrah\Services\Authentication\Jwt\JwtTokenService.cs:54 | public string GenerateToken(int userId) | _configuration.GetValue<int>("Jwt:ExpiryMinutes");//token exp
D:\fyp_Humrah\fyp_Humrah\Services\Authentication\Jwt\JwtTokenService.cs:58 | public string GenerateToken(int userId) | "JWT expiry must be greater than zero."
D:\fyp_Humrah\fyp_Humrah\Services\Authentication\Jwt\JwtTokenService.cs:65 | public string GenerateToken(int userId) | Subject = new ClaimsIdentity(claims),
D:\fyp_Humrah\fyp_Humrah\Services\Authentication\Jwt\JwtTokenService.cs:67 | public string GenerateToken(int userId) | Issuer = _configuration["Jwt:Issuer"],
D:\fyp_Humrah\fyp_Humrah\Services\Authentication\Jwt\JwtTokenService.cs:68 | public string GenerateToken(int userId) | Audience = _configuration["Jwt:Audience"],
D:\fyp_Humrah\fyp_Humrah\Services\Authentication\Login\LoginResult.cs:8 | public sealed record LoginResult( | int? UserId = null
D:\fyp_Humrah\fyp_Humrah\Services\Authentication\Signup\SignupResult.cs:8 | public sealed record SignupResult( | int? UserId = null
D:\fyp_Humrah\fyp_Humrah\Services\Authentication\Signup\SignupService.cs:89 | public async Task<SignupResult> SignupAsync( | DriverVerified = false
D:\fyp_Humrah\fyp_Humrah\Services\Authentication\Signup\SignupService.cs:111 | public async Task<SignupResult> SignupAsync( | UserId = user.Id,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:27 | type initialization | using RequestEntity = fyp_Humrah.Models.RideRequest;
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:87 | public BookingService( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:95 | public BookingService( | input.AcceptedPreferenceAgreement == null ||
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:96 | public BookingService( | input.AcceptedPreferenceAgreement.Count == 0)
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:129 | public BookingService( | requestReference.InitiatedByUserId != userId &&
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:130 | public BookingService( | requestReference.TripPlanId.HasValue && requestReference.RiderUserId.HasValue
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:132 | public BookingService( | requestReference.TripPlanId.Value, userId, requestReference.RiderUserId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:163 | public BookingService( | !request.RiderUserId.HasValue ||
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:165 | public BookingService( | !ride.DriverUserId.HasValue)
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:173 | public BookingService( | int driverId = ride.DriverUserId.Value;
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:175 | public BookingService( | int riderId = request.RiderUserId.Value;
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:178 | public BookingService( | if (userId != driverId && userId != riderId)
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:187 | public BookingService( | (request.InitiatedByUserId != driverId &&
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:188 | public BookingService( | request.InitiatedByUserId != riderId))
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:198 | public BookingService( | request.InitiatedByUserId == riderId;
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:205 | public BookingService( | if (userId != recipientId)
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:217 | public BookingService( | await _db.Set<RideBooking>()
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:237 | public BookingService( | userId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:270 | public BookingService( | p.UserId == riderId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:286 | public BookingService( | await _db.Set<RideBooking>()
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:359 | public BookingService( | request.PreferenceAgreementJson
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:366 | public BookingService( | match.PreferenceAgreement) ||
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:368 | public BookingService( | input.AcceptedPreferenceAgreement,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:369 | public BookingService( | match.PreferenceAgreement))
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:426 | public BookingService( | RideBooking booking = new RideBooking
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:432 | public BookingService( | RiderUserId = riderId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:446 | public BookingService( | _db.Set<RideBooking>().Add(booking);
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:523 | public BookingService( | userId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:534 | public BookingService( | GetMyBookingsAsync(int userId)
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:537 | public BookingService( | var ids = await _db.Set<RideBooking>()
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:540 | public BookingService( | b.RiderUserId == userId ||
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:543 | public BookingService( | r.DriverUserId == userId
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:557 | public BookingService( | await GetByIdAsync(userId, id)
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:571 | public BookingService( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:574 | public BookingService( | var booking = await _db.Set<RideBooking>()
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:596 | public BookingService( | (ride.DriverUserId != userId &&
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:597 | public BookingService( | booking.RiderUserId != userId))
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:610 | public BookingService( | r.RiderUserId == booking.RiderUserId
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:630 | public BookingService( | await _db.Set<RideSeat>()
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:652 | public BookingService( | DriverUserId =
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:653 | public BookingService( | Convert.ToInt32(ride.DriverUserId),
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:655 | public BookingService( | RiderUserId =
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:656 | public BookingService( | Convert.ToInt32(booking.RiderUserId),
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:681 | public BookingService( | PreferenceAgreement = ReadAgreement(
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:682 | public BookingService( | request.PreferenceAgreementJson
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:716 | public async Task CancelAsync(int userId, int bookingId) | public async Task CancelAsync(int userId, int bookingId)
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:719 | public async Task CancelAsync(int userId, int bookingId) | var rideId = await _db.Set<RideBooking>().AsNoTracking()
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:726 | public async Task CancelAsync(int userId, int bookingId) | await _lifecycle.ChangePassengerAsync(userId, rideId.Value, bookingId, "cancel");
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:769 | private async Task ValidateDriverAsync( | if (!ride.DriverUserId.HasValue ||
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:770 | private async Task ValidateDriverAsync( | !ride.VehicleId.HasValue ||
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:779 | private async Task ValidateDriverAsync( | int driverId = ride.DriverUserId.Value;
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:787 | private async Task ValidateDriverAsync( | if (profile == null || !profile.DriverVerified || profile.EmergencyContactCount < 1)
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:799 | private async Task ValidateDriverAsync( | v.VehicleId == ride.VehicleId &&
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:800 | private async Task ValidateDriverAsync( | v.UserId == driverId &&
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:801 | private async Task ValidateDriverAsync( | v.IsVerified == true
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:814 | private async Task ValidateDriverAsync( | await _db.Set<RideSeat>()
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:834 | private async Task ValidateDriverAsync( | await _db.Set<DriverDocument>()
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:836 | private async Task ValidateDriverAsync( | d.UserId == driverId &&
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:838 | private async Task ValidateDriverAsync( | d.VerificationStatus == "Approved" &&
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:839 | private async Task ValidateDriverAsync( | d.ExpiryDate.HasValue &&
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:840 | private async Task ValidateDriverAsync( | d.ExpiryDate.Value >= departureDate
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:927 | private void AddPassengerStops( | RideBooking booking,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:1004 | private async Task RecalculateCostsAsync( | await _db.Set<RideSeat>()
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:1024 | private async Task RecalculateCostsAsync( | await _db.Set<RideBooking>()
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:1046 | private async Task RecalculateCostsAsync( | r.RiderUserId == booking.RiderUserId &&
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\BookingService.cs:1134 | private void TouchRide(RideShare ride) | // 13. PREFERENCE AGREEMENT HELPERS
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\IBookingService.cs:9 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\IBookingService.cs:17 | type initialization | int userId
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\IBookingService.cs:22 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\BookingManagement\IBookingService.cs:28 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\IRideRequestService.cs:1 | type initialization | using fyp_Humrah.DTOs.RideRequest;
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\IRideRequestService.cs:4 | type initialization | namespace fyp_Humrah.Services.Booking.RideRequest
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\IRideRequestService.cs:6 | type initialization | public interface IRideRequestService
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\IRideRequestService.cs:9 | type initialization | Task<RideRequestResponseDto> CreateAsync(
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\IRideRequestService.cs:10 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\IRideRequestService.cs:11 | type initialization | CreateRideRequestDto request,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\IRideRequestService.cs:16 | type initialization | Task<List<RideRequestResponseDto>> GetMyRequestsAsync(
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\IRideRequestService.cs:17 | type initialization | int userId
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\IRideRequestService.cs:21 | type initialization | Task<RideRequestResponseDto> GetByIdAsync(
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\IRideRequestService.cs:22 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\IRideRequestService.cs:28 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\IRideRequestService.cs:35 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\IRideRequestService.cs:41 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:7 | type initialization | using fyp_Humrah.DTOs.RideRequest;
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:23 | type initialization | using RequestEntity = fyp_Humrah.Models.RideRequest;
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:25 | type initialization | namespace fyp_Humrah.Services.Booking.RideRequest
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:27 | type initialization | public class RideRequestService : IRideRequestService
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:43 | public RideRequestService( | public RideRequestService(
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:66 | public async Task<RideRequestResponseDto> CreateAsync( | public async Task<RideRequestResponseDto> CreateAsync(
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:67 | public async Task<RideRequestResponseDto> CreateAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:68 | public async Task<RideRequestResponseDto> CreateAsync( | CreateRideRequestDto request,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:76 | public async Task<RideRequestResponseDto> CreateAsync( | request.AcceptedPreferenceAgreement == null ||
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:77 | public async Task<RideRequestResponseDto> CreateAsync( | request.AcceptedPreferenceAgreement.Count == 0)
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:93 | public async Task<RideRequestResponseDto> CreateAsync( | request.TripPlanId, userId, null, _matching, cancellationToken)
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:127 | public async Task<RideRequestResponseDto> CreateAsync( | !ride.DriverUserId.HasValue ||
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:128 | public async Task<RideRequestResponseDto> CreateAsync( | !plan.UserId.HasValue)
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:136 | public async Task<RideRequestResponseDto> CreateAsync( | int driverId = ride.DriverUserId.Value;
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:138 | public async Task<RideRequestResponseDto> CreateAsync( | int riderId = plan.UserId.Value;
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:141 | public async Task<RideRequestResponseDto> CreateAsync( | if (userId != driverId &&
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:142 | public async Task<RideRequestResponseDto> CreateAsync( | userId != riderId)
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:159 | public async Task<RideRequestResponseDto> CreateAsync( | bool riderInitiated = userId == riderId;
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:181 | public async Task<RideRequestResponseDto> CreateAsync( | r.RiderUserId == riderId &&
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:215 | public async Task<RideRequestResponseDto> CreateAsync( | // Frontend ki accepted preferences aur
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:218 | public async Task<RideRequestResponseDto> CreateAsync( | request.AcceptedPreferenceAgreement,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:219 | public async Task<RideRequestResponseDto> CreateAsync( | match.PreferenceAgreement))
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:223 | public async Task<RideRequestResponseDto> CreateAsync( | "Journey preferences have changed."
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:285 | public async Task<RideRequestResponseDto> CreateAsync( | entity.RiderUserId =
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:288 | public async Task<RideRequestResponseDto> CreateAsync( | entity.InitiatedByUserId =
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:289 | public async Task<RideRequestResponseDto> CreateAsync( | userId;
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:331 | public async Task<RideRequestResponseDto> CreateAsync( | entity.PreferenceAgreementJson =
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:333 | public async Task<RideRequestResponseDto> CreateAsync( | match.PreferenceAgreement
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:383 | public async Task<RideRequestResponseDto> CreateAsync( | userId
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:392 | public async Task<RideRequestResponseDto> CreateAsync( | public async Task<List<RideRequestResponseDto>>
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:393 | public async Task<RideRequestResponseDto> CreateAsync( | GetMyRequestsAsync(int userId)
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:399 | public async Task<RideRequestResponseDto> CreateAsync( | r.RiderUserId == userId ||
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:402 | public async Task<RideRequestResponseDto> CreateAsync( | ride.DriverUserId == userId
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:409 | public async Task<RideRequestResponseDto> CreateAsync( | List<RideRequestResponseDto> result =
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:410 | public async Task<RideRequestResponseDto> CreateAsync( | new List<RideRequestResponseDto>();
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:416 | public async Task<RideRequestResponseDto> CreateAsync( | userId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:430 | public async Task<RideRequestResponseDto> GetByIdAsync( | public async Task<RideRequestResponseDto> GetByIdAsync(
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:431 | public async Task<RideRequestResponseDto> GetByIdAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:436 | public async Task<RideRequestResponseDto> GetByIdAsync( | userId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:453 | public async Task<RideRequestResponseDto> GetByIdAsync( | userId
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:463 | public async Task<RideMatchDto> PreviewAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:469 | public async Task<RideMatchDto> PreviewAsync( | userId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:487 | public async Task<RideMatchDto> PreviewAsync( | data.Plan.UserId!.Value, DateTime.UtcNow, cancellationToken);
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:489 | public async Task<RideMatchDto> PreviewAsync( | // Latest route, seats, preferences aur fare
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:497 | public async Task<RideMatchDto> PreviewAsync( | data.Plan.UserId.Value, DateTime.UtcNow, cancellationToken);
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:508 | public async Task<RideMatchDto> PreviewAsync( | // Original proposed preference agreement
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:510 | public async Task<RideMatchDto> PreviewAsync( | data.Request.PreferenceAgreementJson
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:516 | public async Task<RideMatchDto> PreviewAsync( | match.PreferenceAgreement))
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:525 | public async Task<RideMatchDto> PreviewAsync( | if (data.Request.InitiatedByUserId ==
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:526 | public async Task<RideMatchDto> PreviewAsync( | data.Request.RiderUserId)
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:563 | public async Task RejectAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:567 | public async Task RejectAsync( | userId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:579 | public async Task CancelAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:583 | public async Task CancelAsync( | userId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:595 | private async Task ChangePendingStatusAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:607 | private async Task ChangePendingStatusAsync( | userId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:621 | private async Task ChangePendingStatusAsync( | userId != recipientId)
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:631 | private async Task ChangePendingStatusAsync( | userId != request.InitiatedByUserId)
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:680 | private async Task<( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:713 | private async Task<( | !ride.DriverUserId.HasValue ||
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:714 | private async Task<( | !request.RiderUserId.HasValue)
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:723 | private async Task<( | if (userId != ride.DriverUserId &&
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:724 | private async Task<( | userId != request.RiderUserId)
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:737 | private async Task<( | p.UserId == request.RiderUserId
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:749 | private async Task<( | if (request.InitiatedByUserId !=
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:750 | private async Task<( | ride.DriverUserId &&
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:751 | private async Task<( | request.InitiatedByUserId !=
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:752 | private async Task<( | request.RiderUserId)
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:765 | private async Task<( | // 9. COMPARE PREFERENCE AGREEMENTS
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:827 | private static int GetRecipientId( | if (request.InitiatedByUserId ==
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:828 | private static int GetRecipientId( | request.RiderUserId)
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:830 | private static int GetRecipientId( | return ride.DriverUserId!.Value;
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:834 | private static int GetRecipientId( | return request.RiderUserId!.Value;
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:875 | private static RideRequestResponseDto MapResponse( | private static RideRequestResponseDto MapResponse(
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:880 | private static RideRequestResponseDto MapResponse( | int currentUserId)
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:888 | private static RideRequestResponseDto MapResponse( | request.InitiatedByUserId ==
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:889 | private static RideRequestResponseDto MapResponse( | request.RiderUserId;
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:899 | private static RideRequestResponseDto MapResponse( | return new RideRequestResponseDto
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:910 | private static RideRequestResponseDto MapResponse( | DriverUserId =
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:911 | private static RideRequestResponseDto MapResponse( | ride.DriverUserId!.Value,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:913 | private static RideRequestResponseDto MapResponse( | RiderUserId =
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:914 | private static RideRequestResponseDto MapResponse( | request.RiderUserId!.Value,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:916 | private static RideRequestResponseDto MapResponse( | InitiatedByUserId =
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:917 | private static RideRequestResponseDto MapResponse( | request.InitiatedByUserId ?? 0,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:919 | private static RideRequestResponseDto MapResponse( | RecipientUserId =
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:928 | private static RideRequestResponseDto MapResponse( | currentUserId ==
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:929 | private static RideRequestResponseDto MapResponse( | request.InitiatedByUserId
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:971 | private static RideRequestResponseDto MapResponse( | PreferenceAgreement =
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:973 | private static RideRequestResponseDto MapResponse( | request.PreferenceAgreementJson
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:998 | private static RideRequestResponseDto MapResponse( | currentUserId == recipientId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:1002 | private static RideRequestResponseDto MapResponse( | currentUserId == recipientId,
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:1006 | private static RideRequestResponseDto MapResponse( | currentUserId ==
D:\fyp_Humrah\fyp_Humrah\Services\Booking\RideRequest\RideRequestService.cs:1007 | private static RideRequestResponseDto MapResponse( | request.InitiatedByUserId
D:\fyp_Humrah\fyp_Humrah\Services\Booking\SeatAllocation\SeatAllocationService.cs:24 | public async Task<int> GetAvailableSeatsAsync( | return await _db.Set<RideSeat>()
D:\fyp_Humrah\fyp_Humrah\Services\Booking\SeatAllocation\SeatAllocationService.cs:53 | public async Task<List<int>> AllocateAsync( | await _db.Set<RideBooking>()
D:\fyp_Humrah\fyp_Humrah\Services\Booking\SeatAllocation\SeatAllocationService.cs:70 | public async Task<List<int>> AllocateAsync( | await _db.Set<RideSeat>()
D:\fyp_Humrah\fyp_Humrah\Services\Booking\SeatAllocation\SeatAllocationService.cs:84 | public async Task<List<int>> AllocateAsync( | var seats = await _db.Set<RideSeat>()
D:\fyp_Humrah\fyp_Humrah\Services\Booking\SeatAllocation\SeatAllocationService.cs:91 | public async Task<List<int>> AllocateAsync( | .ThenBy(s => s.RideSeatId)
D:\fyp_Humrah\fyp_Humrah\Services\Booking\SeatAllocation\SeatAllocationService.cs:129 | public async Task ReleaseAsync( | var seats = await _db.Set<RideSeat>()
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\IMessagingService.cs:8 | type initialization | Task<ConversationPageDto> GetConversationsAsync(int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\IMessagingService.cs:12 | type initialization | Task<RideMessagePageDto> GetMessagesAsync(int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\IMessagingService.cs:17 | type initialization | Task<RideMessageDto> SendAsync(int userId, int rideId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\IMessagingService.cs:18 | type initialization | int bookingId, SendRideMessageDto input);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\IMessagingService.cs:21 | type initialization | Task MarkReadAsync(int userId, int rideId, int bookingId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:9 | type initialization | using BookingEntity = fyp_Humrah.Models.RideBooking;
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:10 | type initialization | using MessageEntity = fyp_Humrah.Models.RideMessage;
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:33 | public async Task<ConversationPageDto> GetConversationsAsync( | int userId, int? beforeBookingId = null, int take = 20)
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:44 | public async Task<ConversationPageDto> GetConversationsAsync( | where ride.DriverUserId > 0 &&
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:45 | public async Task<ConversationPageDto> GetConversationsAsync( | booking.RiderUserId > 0 &&
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:46 | public async Task<ConversationPageDto> GetConversationsAsync( | ride.DriverUserId != booking.RiderUserId &&
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:47 | public async Task<ConversationPageDto> GetConversationsAsync( | (ride.DriverUserId == userId ||
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:48 | public async Task<ConversationPageDto> GetConversationsAsync( | booking.RiderUserId == userId) &&
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:71 | public async Task<ConversationPageDto> GetConversationsAsync( | int driver = Convert.ToInt32(row.Ride.DriverUserId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:72 | public async Task<ConversationPageDto> GetConversationsAsync( | int rider = Convert.ToInt32(row.Booking.RiderUserId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:73 | public async Task<ConversationPageDto> GetConversationsAsync( | int other = userId == driver ? rider : driver;
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:79 | public async Task<ConversationPageDto> GetConversationsAsync( | m.RecipientUserId == userId && m.ReadAt == null);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:85 | public async Task<ConversationPageDto> GetConversationsAsync( | OtherUserId = other,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:90 | public async Task<ConversationPageDto> GetConversationsAsync( | LastMessage = last == null ? null : Map(last, userId)
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:99 | public async Task<RideMessagePageDto> GetMessagesAsync(int userId, | public async Task<RideMessagePageDto> GetMessagesAsync(int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:110 | public async Task<RideMessagePageDto> GetMessagesAsync(int userId, | var booking = await GetBookingAsync(ride, bookingId, userId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:111 | public async Task<RideMessagePageDto> GetMessagesAsync(int userId, | int driver = Convert.ToInt32(ride.DriverUserId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:112 | public async Task<RideMessagePageDto> GetMessagesAsync(int userId, | int rider = Convert.ToInt32(booking.RiderUserId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:128 | public async Task<RideMessagePageDto> GetMessagesAsync(int userId, | .Select(m => Map(m, userId)).ToList();
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:130 | public async Task<RideMessagePageDto> GetMessagesAsync(int userId, | var result = new RideMessagePageDto
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:134 | public async Task<RideMessagePageDto> GetMessagesAsync(int userId, | OtherUserId = userId == driver ? rider : driver,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:148 | public async Task<RideMessageDto> SendAsync(int userId, int rideId, | public async Task<RideMessageDto> SendAsync(int userId, int rideId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:149 | public async Task<RideMessageDto> SendAsync(int userId, int rideId, | int bookingId, SendRideMessageDto input)
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:161 | public async Task<RideMessageDto> SendAsync(int userId, int rideId, | var booking = await GetBookingAsync(ride, bookingId, userId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:168 | public async Task<RideMessageDto> SendAsync(int userId, int rideId, | int driver = Convert.ToInt32(ride.DriverUserId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:169 | public async Task<RideMessageDto> SendAsync(int userId, int rideId, | int rider = Convert.ToInt32(booking.RiderUserId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:170 | public async Task<RideMessageDto> SendAsync(int userId, int rideId, | int recipient = userId == driver ? rider : driver;
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:175 | public async Task<RideMessageDto> SendAsync(int userId, int rideId, | SenderUserId = userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:176 | public async Task<RideMessageDto> SendAsync(int userId, int rideId, | RecipientUserId = recipient,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:191 | public async Task<RideMessageDto> SendAsync(int userId, int rideId, | UserId = recipient,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:206 | public async Task<RideMessageDto> SendAsync(int userId, int rideId, | await _realtime.UserChangedAsync(userId, "Messages");
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:208 | public async Task<RideMessageDto> SendAsync(int userId, int rideId, | return Map(message, userId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:212 | public async Task MarkReadAsync(int userId, int rideId, | public async Task MarkReadAsync(int userId, int rideId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:221 | public async Task MarkReadAsync(int userId, int rideId, | var booking = await GetBookingAsync(ride, bookingId, userId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:222 | public async Task MarkReadAsync(int userId, int rideId, | int driver = Convert.ToInt32(ride.DriverUserId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:223 | public async Task MarkReadAsync(int userId, int rideId, | int rider = Convert.ToInt32(booking.RiderUserId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:238 | public async Task MarkReadAsync(int userId, int rideId, | m.RecipientUserId == userId && m.ReadAt == null &&
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:248 | public async Task MarkReadAsync(int userId, int rideId, | int other = userId == driver ? rider : driver;
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:249 | public async Task MarkReadAsync(int userId, int rideId, | await _realtime.UserChangedAsync(userId, "Messages");
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:262 | private IQueryable<MessageEntity> ChatQuery(int rideId, | ((m.SenderUserId == driver && m.RecipientUserId == rider) ||
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:263 | private IQueryable<MessageEntity> ChatQuery(int rideId, | (m.SenderUserId == rider && m.RecipientUserId == driver)));
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:283 | private async Task<BookingEntity> GetBookingAsync(RideEntity ride, | int bookingId, int userId)
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:289 | private async Task<BookingEntity> GetBookingAsync(RideEntity ride, | // JWT user ko actual driver ya actual rider hona zaroori hai.
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:291 | private async Task<BookingEntity> GetBookingAsync(RideEntity ride, | if (booking == null || !(ride.DriverUserId > 0) ||
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:292 | private async Task<BookingEntity> GetBookingAsync(RideEntity ride, | !(booking.RiderUserId > 0) ||
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:293 | private async Task<BookingEntity> GetBookingAsync(RideEntity ride, | ride.DriverUserId == booking.RiderUserId ||
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:294 | private async Task<BookingEntity> GetBookingAsync(RideEntity ride, | (ride.DriverUserId != userId &&
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:295 | private async Task<BookingEntity> GetBookingAsync(RideEntity ride, | booking.RiderUserId != userId) ||
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:331 | private static RideMessageDto Map(MessageEntity m, int userId) | private static RideMessageDto Map(MessageEntity m, int userId)
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:333 | private static RideMessageDto Map(MessageEntity m, int userId) | return new RideMessageDto
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:338 | private static RideMessageDto Map(MessageEntity m, int userId) | SenderUserId = Convert.ToInt32(m.SenderUserId),
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:339 | private static RideMessageDto Map(MessageEntity m, int userId) | RecipientUserId = Convert.ToInt32(m.RecipientUserId),
D:\fyp_Humrah\fyp_Humrah\Services\Common\Messaging\MessagingService.cs:343 | private static RideMessageDto Map(MessageEntity m, int userId) | IsMine = m.SenderUserId == userId
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\INotificationService.cs:10 | type initialization | Task<NotificationPageDto> GetAsync(int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\INotificationService.cs:12 | type initialization | Task<NotificationDto> GetByIdAsync(int userId, int id);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\INotificationService.cs:13 | type initialization | Task<int> GetUnreadCountAsync(int userId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\INotificationService.cs:14 | type initialization | Task AcknowledgeAsync(int userId, int id);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\INotificationService.cs:15 | type initialization | Task MarkReadAsync(int userId, int id);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\INotificationService.cs:16 | type initialization | Task MarkAllReadAsync(int userId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationDeliveryWorker.cs:36 | public NotificationDeliveryWorker(IServiceScopeFactory scopeFactory, | public int UserId { get; set; }
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationDeliveryWorker.cs:70 | protected override async Task ExecuteAsync(CancellationToken stop) | // Private message ya JWT log nahi karna.
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationDeliveryWorker.cs:95 | private async Task<DeliveryAttempt?> ReserveAsync(CancellationToken ct) | // Due row claim: UPDLOCK/HOLDLOCK doosre worker ko
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationDeliveryWorker.cs:101 | private async Task<DeliveryAttempt?> ReserveAsync(CancellationToken ct) | AND AcknowledgedAt IS NULL AND UserId > 0
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationDeliveryWorker.cs:123 | private async Task<DeliveryAttempt?> ReserveAsync(CancellationToken ct) | UserId = Convert.ToInt32(n.UserId),
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationDeliveryWorker.cs:138 | private async Task DeliverAsync(DeliveryAttempt item, CancellationToken ct) | await _hub.Clients.User(item.UserId.ToString(
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationDeliveryWorker.cs:162 | private async Task DeliverAsync(DeliveryAttempt item, CancellationToken ct) | n.NotificationId == item.Id && n.UserId == item.UserId &&
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationService.cs:33 | public async Task EnqueueAsync(CreateNotificationDto input) | if (input.UserId <= 0 ||
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationService.cs:42 | public async Task EnqueueAsync(CreateNotificationDto input) | if (rows.Local.Any(n => n.UserId == input.UserId &&
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationService.cs:45 | public async Task EnqueueAsync(CreateNotificationDto input) | if (await rows.AnyAsync(n => n.UserId == input.UserId &&
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationService.cs:51 | public async Task EnqueueAsync(CreateNotificationDto input) | UserId = input.UserId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationService.cs:69 | public async Task<NotificationPageDto> GetAsync(int userId, | public async Task<NotificationPageDto> GetAsync(int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationService.cs:75 | public async Task<NotificationPageDto> GetAsync(int userId, | // Ownership: JWT user sirf apni notifications read kare.
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationService.cs:77 | public async Task<NotificationPageDto> GetAsync(int userId, | .Where(n => n.UserId == userId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationService.cs:93 | public async Task<NotificationDto> GetByIdAsync(int userId, int id) | public async Task<NotificationDto> GetByIdAsync(int userId, int id)
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationService.cs:96 | public async Task<NotificationDto> GetByIdAsync(int userId, int id) | .FirstOrDefaultAsync(n => n.UserId == userId &&
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationService.cs:103 | public Task<int> GetUnreadCountAsync(int userId) | public Task<int> GetUnreadCountAsync(int userId)
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationService.cs:106 | public Task<int> GetUnreadCountAsync(int userId) | n.UserId == userId && n.IsRead != true);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationService.cs:109 | public Task AcknowledgeAsync(int userId, int id) | public Task AcknowledgeAsync(int userId, int id)
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationService.cs:111 | public Task AcknowledgeAsync(int userId, int id) | return UpdateAsync(userId, id, false);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationService.cs:114 | public Task MarkReadAsync(int userId, int id) | public Task MarkReadAsync(int userId, int id)
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationService.cs:117 | public Task MarkReadAsync(int userId, int id) | return UpdateAsync(userId, id, true);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationService.cs:120 | private async Task UpdateAsync(int userId, int id, bool read) | private async Task UpdateAsync(int userId, int id, bool read)
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationService.cs:126 | private async Task UpdateAsync(int userId, int id, bool read) | // overwrite na karein. UserId SQL mein hi check karna.
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationService.cs:130 | private async Task UpdateAsync(int userId, int id, bool read) | WHERE NotificationId = {id} AND UserId = {userId}")
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationService.cs:142 | private async Task UpdateAsync(int userId, int id, bool read) | await _realtime.UserChangedAsync(userId, "Notifications");
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationService.cs:145 | public async Task MarkAllReadAsync(int userId) | public async Task MarkAllReadAsync(int userId)
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationService.cs:153 | public async Task MarkAllReadAsync(int userId) | WITH (UPDLOCK, HOLDLOCK) WHERE UserId = {userId}
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\NotificationService.cs:161 | public async Task MarkAllReadAsync(int userId) | await _realtime.UserChangedAsync(userId, "Notifications");
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:5 | type initialization | using RequestEntity = fyp_Humrah.Models.RideRequest;
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:24 | public async Task RequestAsync(RequestEntity request, RideShare ride, | int driver = Convert.ToInt32(ride.DriverUserId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:25 | public async Task RequestAsync(RequestEntity request, RideShare ride, | int rider = Convert.ToInt32(request.RiderUserId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:26 | public async Task RequestAsync(RequestEntity request, RideShare ride, | int sender = Convert.ToInt32(request.InitiatedByUserId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:37 | public async Task RequestAsync(RequestEntity request, RideShare ride, | type = sender == driver ? "RideInvitationReceived" : "RideRequestReceived";
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:43 | public async Task RequestAsync(RequestEntity request, RideShare ride, | type = "RideRequestRejected";
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:49 | public async Task RequestAsync(RequestEntity request, RideShare ride, | type = "RideRequestCancelled";
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:56 | public async Task RequestAsync(RequestEntity request, RideShare ride, | type = "RideRequestExpired";
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:63 | public async Task RequestAsync(RequestEntity request, RideShare ride, | type = "RideRequestCancelled";
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:74 | public async Task BookingConfirmedAsync(RideShare ride, RideBooking booking) | public async Task BookingConfirmedAsync(RideShare ride, RideBooking booking)
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:76 | public async Task BookingConfirmedAsync(RideShare ride, RideBooking booking) | foreach (int userId in new[] { Convert.ToInt32(ride.DriverUserId),
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:77 | public async Task BookingConfirmedAsync(RideShare ride, RideBooking booking) | Convert.ToInt32(booking.RiderUserId) }.Distinct())
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:79 | public async Task BookingConfirmedAsync(RideShare ride, RideBooking booking) | await AddAsync(userId, ride.RideShareId, booking.BookingId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:88 | public async Task BookingCancelledAsync(RideShare ride, RideBooking booking) | public async Task BookingCancelledAsync(RideShare ride, RideBooking booking)
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:90 | public async Task BookingCancelledAsync(RideShare ride, RideBooking booking) | foreach (int userId in new[] { Convert.ToInt32(ride.DriverUserId),
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:91 | public async Task BookingCancelledAsync(RideShare ride, RideBooking booking) | Convert.ToInt32(booking.RiderUserId) }.Where(id => id > 0).Distinct())
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:93 | public async Task BookingCancelledAsync(RideShare ride, RideBooking booking) | await AddAsync(userId, ride.RideShareId, booking.BookingId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:102 | public Task RideCancelledAsync(RideShare ride) | return AddAsync(Convert.ToInt32(ride.DriverUserId), ride.RideShareId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:122 | public async Task LifecycleAsync(RideShare ride, List<RideEvent> events) | var b = await _db.Set<RideBooking>().SingleAsync(x =>
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:124 | public async Task LifecycleAsync(RideShare ride, List<RideEvent> events) | recipients.Add(Convert.ToInt32(b.RiderUserId));
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:127 | public async Task LifecycleAsync(RideShare ride, List<RideEvent> events) | recipients.Add(Convert.ToInt32(ride.DriverUserId));
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:142 | public async Task LifecycleAsync(RideShare ride, List<RideEvent> events) | var bookings = await _db.Set<RideBooking>().AsNoTracking()
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:153 | public async Task LifecycleAsync(RideShare ride, List<RideEvent> events) | .Select(b => Convert.ToInt32(b.RiderUserId)));
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:157 | public async Task LifecycleAsync(RideShare ride, List<RideEvent> events) | recipients.Add(Convert.ToInt32(ride.DriverUserId));
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:160 | public async Task LifecycleAsync(RideShare ride, List<RideEvent> events) | .Select(b => Convert.ToInt32(b.RiderUserId)));
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:166 | public async Task LifecycleAsync(RideShare ride, List<RideEvent> events) | recipients.Add(Convert.ToInt32(ride.DriverUserId));
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:180 | public async Task FareFinalizedAsync(RideShare ride) | var bookings = await _db.Set<RideBooking>().AsNoTracking()
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:186 | public async Task FareFinalizedAsync(RideShare ride) | await AddAsync(Convert.ToInt32(b.RiderUserId), ride.RideShareId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:195 | public async Task PickupEstimateAsync(RideBooking booking, | public async Task PickupEstimateAsync(RideBooking booking,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:199 | public async Task PickupEstimateAsync(RideBooking booking, | int userId = Convert.ToInt32(booking.RiderUserId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:202 | public async Task PickupEstimateAsync(RideBooking booking, | await AddAsync(userId, rideId, booking.BookingId, null,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:207 | public async Task PickupEstimateAsync(RideBooking booking, | await AddAsync(userId, rideId, booking.BookingId, null,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:212 | private Task AddAsync(int userId, int rideId, int? bookingId, | private Task AddAsync(int userId, int rideId, int? bookingId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideNotificationService.cs:217 | private Task AddAsync(int userId, int rideId, int? bookingId, | UserId = userId, RideShareId = rideId, BookingId = bookingId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideReminderService.cs:61 | private async Task GenerateForRideAsync(int id, CancellationToken ct) | if (ride.DriverUserId.HasValue)
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideReminderService.cs:62 | private async Task GenerateForRideAsync(int id, CancellationToken ct) | await AddReminderAsync(ride.DriverUserId.Value, id, null, key);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideReminderService.cs:64 | private async Task GenerateForRideAsync(int id, CancellationToken ct) | var bookings = await _db.Set<RideBooking>().AsNoTracking()
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideReminderService.cs:69 | private async Task GenerateForRideAsync(int id, CancellationToken ct) | if (b.RiderUserId.HasValue)
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideReminderService.cs:70 | private async Task GenerateForRideAsync(int id, CancellationToken ct) | await AddReminderAsync(b.RiderUserId.Value, id, b.BookingId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideReminderService.cs:77 | private Task AddReminderAsync(int userId, int rideId, | private Task AddReminderAsync(int userId, int rideId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Notifications\RideReminderService.cs:82 | private Task AddReminderAsync(int userId, int rideId, | UserId = userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Ratings\IRatingService.cs:22 | public record SubmitRatingResult( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Ratings\IRatingService.cs:27 | public record SubmitRatingResult( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Ratings\RatingService.cs:34 | public async Task<RatingStatusDto?> GetMyRatingStatusAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Ratings\RatingService.cs:38 | public async Task<RatingStatusDto?> GetMyRatingStatusAsync( | var booking = await _db.RideBookings
D:\fyp_Humrah\fyp_Humrah\Services\Common\Ratings\RatingService.cs:43 | public async Task<RatingStatusDto?> GetMyRatingStatusAsync( | !booking.RiderUserId.HasValue ||
D:\fyp_Humrah\fyp_Humrah\Services\Common\Ratings\RatingService.cs:55 | public async Task<RatingStatusDto?> GetMyRatingStatusAsync( | if (ride == null || !ride.DriverUserId.HasValue)
D:\fyp_Humrah\fyp_Humrah\Services\Common\Ratings\RatingService.cs:58 | public async Task<RatingStatusDto?> GetMyRatingStatusAsync( | int riderId = booking.RiderUserId.Value;
D:\fyp_Humrah\fyp_Humrah\Services\Common\Ratings\RatingService.cs:59 | public async Task<RatingStatusDto?> GetMyRatingStatusAsync( | int driverId = ride.DriverUserId.Value;
D:\fyp_Humrah\fyp_Humrah\Services\Common\Ratings\RatingService.cs:66 | public async Task<RatingStatusDto?> GetMyRatingStatusAsync( | bool isRider = userId == riderId;
D:\fyp_Humrah\fyp_Humrah\Services\Common\Ratings\RatingService.cs:67 | public async Task<RatingStatusDto?> GetMyRatingStatusAsync( | bool isDriver = userId == driverId;
D:\fyp_Humrah\fyp_Humrah\Services\Common\Ratings\RatingService.cs:73 | public async Task<RatingStatusDto?> GetMyRatingStatusAsync( | int reviewedUserId = isRider
D:\fyp_Humrah\fyp_Humrah\Services\Common\Ratings\RatingService.cs:84 | public async Task<RatingStatusDto?> GetMyRatingStatusAsync( | .Where(u => u.UserId == reviewedUserId)
D:\fyp_Humrah\fyp_Humrah\Services\Common\Ratings\RatingService.cs:93 | public async Task<RatingStatusDto?> GetMyRatingStatusAsync( | r.ReviewerUserId == userId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\Ratings\RatingService.cs:155 | public async Task<RatingStatusDto?> GetMyRatingStatusAsync( | ReviewedUserId = reviewedUserId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Ratings\RatingService.cs:180 | public async Task<SubmitRatingResult> SubmitRatingAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Ratings\RatingService.cs:193 | public async Task<SubmitRatingResult> SubmitRatingAsync( | userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Ratings\RatingService.cs:283 | public async Task<SubmitRatingResult> SubmitRatingAsync( | // ReviewedUserId frontend se nahi, booking se mila
D:\fyp_Humrah\fyp_Humrah\Services\Common\Ratings\RatingService.cs:287 | public async Task<SubmitRatingResult> SubmitRatingAsync( | ReviewerUserId = userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Ratings\RatingService.cs:288 | public async Task<SubmitRatingResult> SubmitRatingAsync( | ReviewedUserId = status.ReviewedUserId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\Ratings\RatingService.cs:320 | public async Task<SubmitRatingResult> SubmitRatingAsync( | userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\IRealtimeService.cs:27 | type initialization | Task UserChangedAsync(int userId, string resource);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:9 | type initialization | using RequestEntity = fyp_Humrah.Models.RideRequest;
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:36 | public Task RequestChangedAsync(int requestId) | return PublishAsync("RideRequests", async db =>
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:50 | public Task RequestChangedAsync(int requestId) | if (ride != null) AddId(ids, ride.DriverUserId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:51 | public Task RequestChangedAsync(int requestId) | AddId(ids, request.RiderUserId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:62 | public async Task BookingChangedAsync(int bookingId) | var booking = await db.Set<RideBooking>().AsNoTracking()
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:70 | public async Task BookingChangedAsync(int bookingId) | if (ride != null) AddId(ids, ride.DriverUserId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:71 | public async Task BookingChangedAsync(int bookingId) | AddId(ids, booking.RiderUserId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:73 | public async Task BookingChangedAsync(int bookingId) | var riders = await db.Set<RideBooking>().AsNoTracking()
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:76 | public async Task BookingChangedAsync(int bookingId) | .Select(b => b.RiderUserId).ToListAsync();
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:81 | public async Task BookingChangedAsync(int bookingId) | await PublishAsync("RideRequests", async db =>
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:83 | public async Task BookingChangedAsync(int bookingId) | var request = await (from b in db.Set<RideBooking>()
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:91 | public async Task BookingChangedAsync(int bookingId) | AddId(ids, request.RiderUserId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:98 | public async Task BookingChangedAsync(int bookingId) | select ride.DriverUserId).ToListAsync();
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:116 | public Task LifecycleChangedAsync( | AddId(ids, ride.DriverUserId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:118 | public Task LifecycleChangedAsync( | var query = db.Set<RideBooking>().AsNoTracking()
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:135 | public Task LifecycleChangedAsync( | var riders = await query.Select(b => b.RiderUserId)
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:144 | public Task LifecycleChangedAsync( | .Select(r => r.RiderUserId).ToListAsync();
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:160 | public Task TrackingChangedAsync(int rideId, int? bookingId) | AddId(ids, ride.DriverUserId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:166 | public Task TrackingChangedAsync(int rideId, int? bookingId) | var booking = await db.Set<RideBooking>()
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:170 | public Task TrackingChangedAsync(int rideId, int? bookingId) | if (booking != null) AddId(ids, booking.RiderUserId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:178 | public Task TrackingChangedAsync(int rideId, int? bookingId) | var riders = await db.Set<RideBooking>().AsNoTracking()
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:183 | public Task TrackingChangedAsync(int rideId, int? bookingId) | .Select(b => b.RiderUserId).ToListAsync();
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:197 | public Task PickupEtaChangedAsync(int rideId) | AddId(ids, ride.DriverUserId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:201 | public Task PickupEtaChangedAsync(int rideId) | var riders = await db.Set<RideBooking>().AsNoTracking()
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:205 | public Task PickupEtaChangedAsync(int rideId) | .Select(b => b.RiderUserId).ToListAsync();
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:218 | public Task NavigationChangedAsync(int rideId) | if (ride != null) AddId(ids, ride.DriverUserId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:224 | public Task UserChangedAsync(int userId, string resource) | public Task UserChangedAsync(int userId, string resource)
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:228 | public Task UserChangedAsync(int userId, string resource) | resource != "Groups" && resource != "GroupInvitations")
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:232 | public Task UserChangedAsync(int userId, string resource) | Task.FromResult(new List<int> { userId }));
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:236 | private static void AddId(List<int> ids, int? userId) | private static void AddId(List<int> ids, int? userId)
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:238 | private static void AddId(List<int> ids, int? userId) | if (userId.HasValue && userId.Value > 0)
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:239 | private static void AddId(List<int> ids, int? userId) | ids.Add(userId.Value);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RealTime\RealtimeService.cs:276 | private async Task PublishAsync(string resource, | // JWT, coordinates ya private payload log nahi karna.
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\IPickupEtaService.cs:9 | type initialization | int userId, int rideId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\IPickupEtaService.cs:13 | type initialization | Task<PickupEtaDto> GetAsync(int userId, int rideId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\IPickupEtaService.cs:17 | type initialization | int userId, int rideId, int stopId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\IRideNavigationService.cs:9 | type initialization | int userId, int rideId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\IRideNavigationService.cs:13 | type initialization | Task<NavigationDto> GetAsync(int userId, int rideId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\IRideTrackingService.cs:9 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\IRideTrackingService.cs:16 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\IRideTrackingService.cs:23 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\PickupEtaService.cs:53 | public List<Stopover> Stops { get; set; } = new(); | public Dictionary<int, RideBooking> Bookings { get; set; }
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\PickupEtaService.cs:69 | public async Task<PickupEtaDto> RefreshAsync( | int userId, int rideId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\PickupEtaService.cs:73 | public async Task<PickupEtaDto> RefreshAsync( | var snapshot = await CaptureAsync(userId, rideId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\PickupEtaService.cs:75 | public async Task<PickupEtaDto> RefreshAsync( | return await GetAsync(userId, rideId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\PickupEtaService.cs:128 | public async Task<PickupEtaDto> RefreshAsync( | userId, rideId, snapshot, predictions, calculatedAt);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\PickupEtaService.cs:130 | public async Task<PickupEtaDto> RefreshAsync( | return await GetAsync(userId, rideId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\PickupEtaService.cs:137 | private async Task<EtaSnapshot?> CaptureAsync( | int userId, int rideId)
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\PickupEtaService.cs:143 | private async Task<EtaSnapshot?> CaptureAsync( | EnsureDriver(ride, userId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\PickupEtaService.cs:147 | private async Task<EtaSnapshot?> CaptureAsync( | var bookings = await _db.Set<RideBooking>()
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\PickupEtaService.cs:300 | private async Task SavePredictionsAsync( | int userId, int rideId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\PickupEtaService.cs:310 | private async Task SavePredictionsAsync( | EnsureDriver(ride, userId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\PickupEtaService.cs:327 | private async Task SavePredictionsAsync( | var bookingIds = await _db.Set<RideBooking>()
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\PickupEtaService.cs:343 | private async Task SavePredictionsAsync( | .Where(e => _db.Set<RideBooking>().Any(b =>
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\PickupEtaService.cs:386 | private async Task SavePredictionsAsync( | var currentBooking = await _db.Set<RideBooking>().SingleAsync(b =>
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\PickupEtaService.cs:404 | public async Task<PickupEtaDto> GetAsync(int userId, int rideId) | public async Task<PickupEtaDto> GetAsync(int userId, int rideId)
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\PickupEtaService.cs:410 | public async Task<PickupEtaDto> GetAsync(int userId, int rideId) | bool isDriver = ride.DriverUserId == userId;
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\PickupEtaService.cs:419 | public async Task<PickupEtaDto> GetAsync(int userId, int rideId) | var bookings = await _db.Set<RideBooking>()
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\PickupEtaService.cs:422 | public async Task<PickupEtaDto> GetAsync(int userId, int rideId) | (isDriver || b.RiderUserId == userId) &&
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\PickupEtaService.cs:512 | public async Task<PickupEtaDto> CompleteDriverStopAsync( | int userId, int rideId, int stopId)
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\PickupEtaService.cs:519 | public async Task<PickupEtaDto> CompleteDriverStopAsync( | EnsureDriver(ride, userId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\PickupEtaService.cs:536 | public async Task<PickupEtaDto> CompleteDriverStopAsync( | UserId = userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\PickupEtaService.cs:558 | public async Task<PickupEtaDto> CompleteDriverStopAsync( | return await GetAsync(userId, rideId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\PickupEtaService.cs:570 | private Task<RideLiveStatus?> ReadDriverLocationAsync(RideShare ride) | s.UserId == ride.DriverUserId &&
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\PickupEtaService.cs:638 | private static void EnsureDriver(RideShare ride, int userId) | private static void EnsureDriver(RideShare ride, int userId)
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\PickupEtaService.cs:640 | private static void EnsureDriver(RideShare ride, int userId) | if (ride.DriverUserId != userId)
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RemainingRideStops.cs:23 | public static async Task<List<Stopover>> LoadAsync( | var bookings = await db.Set<RideBooking>()
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RemainingRideStops.cs:134 | public static async Task InvalidateEstimatesAsync( | .Where(e => db.Set<RideBooking>().Any(b =>
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideNavigationService.cs:56 | public async Task<NavigationDto> ProcessAsync( | int userId, int rideId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideNavigationService.cs:60 | public async Task<NavigationDto> ProcessAsync( | var snapshot = await CaptureAsync(userId, rideId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideNavigationService.cs:62 | public async Task<NavigationDto> ProcessAsync( | return await GetAsync(userId, rideId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideNavigationService.cs:93 | public async Task<NavigationDto> ProcessAsync( | await MarkFailureAsync(userId, rideId, snapshot);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideNavigationService.cs:98 | public async Task<NavigationDto> ProcessAsync( | await MarkFailureAsync(userId, rideId, snapshot);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideNavigationService.cs:104 | public async Task<NavigationDto> ProcessAsync( | await MarkFailureAsync(userId, rideId, snapshot);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideNavigationService.cs:109 | public async Task<NavigationDto> ProcessAsync( | await MarkFailureAsync(userId, rideId, snapshot);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideNavigationService.cs:115 | public async Task<NavigationDto> ProcessAsync( | userId, rideId, snapshot, selected, projection);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideNavigationService.cs:117 | public async Task<NavigationDto> ProcessAsync( | return await GetAsync(userId, rideId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideNavigationService.cs:124 | private async Task<RouteSnapshot?> CaptureAsync( | int userId, int rideId)
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideNavigationService.cs:129 | private async Task<RouteSnapshot?> CaptureAsync( | var ride = await LockRideAsync(rideId, userId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideNavigationService.cs:333 | private async Task InstallRouteAsync( | int userId, int rideId, RouteSnapshot snapshot,
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideNavigationService.cs:339 | private async Task InstallRouteAsync( | var ride = await LockRideAsync(rideId, userId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideNavigationService.cs:384 | private async Task MarkFailureAsync( | int userId, int rideId, RouteSnapshot snapshot)
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideNavigationService.cs:391 | private async Task MarkFailureAsync( | if (ride == null || ride.DriverUserId != userId ||
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideNavigationService.cs:416 | public async Task<NavigationDto> GetAsync(int userId, int rideId) | public async Task<NavigationDto> GetAsync(int userId, int rideId)
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideNavigationService.cs:421 | public async Task<NavigationDto> GetAsync(int userId, int rideId) | var ride = await LockRideAsync(rideId, userId);
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideNavigationService.cs:604 | private Task<RideLiveStatus?> ReadDriverAsync(RideShare ride, bool track) | s.UserId == ride.DriverUserId &&
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideNavigationService.cs:647 | private async Task<RideShare> LockRideAsync(int rideId, int userId) | private async Task<RideShare> LockRideAsync(int rideId, int userId)
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideNavigationService.cs:651 | private async Task<RideShare> LockRideAsync(int rideId, int userId) | if (ride == null || ride.DriverUserId != userId)
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:41 | public async Task<ParticipantLocationDto> SetSharingAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:66 | public async Task<ParticipantLocationDto> SetSharingAsync( | userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:75 | public async Task<ParticipantLocationDto> SetSharingAsync( | userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:86 | public async Task<ParticipantLocationDto> SetSharingAsync( | UserId = userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:166 | public async Task<ParticipantLocationDto> UpdateLocationAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:185 | public async Task<ParticipantLocationDto> UpdateLocationAsync( | userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:193 | public async Task<ParticipantLocationDto> UpdateLocationAsync( | userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:316 | public async Task<RideTrackingDto> GetTrackingAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:331 | public async Task<RideTrackingDto> GetTrackingAsync( | ride.DriverUserId == userId;
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:344 | public async Task<RideTrackingDto> GetTrackingAsync( | var bookings = await _db.Set<RideBooking>()
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:361 | public async Task<RideTrackingDto> GetTrackingAsync( | b.RiderUserId == userId
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:381 | public async Task<RideTrackingDto> GetTrackingAsync( | s.UserId == userId ||
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:385 | public async Task<RideTrackingDto> GetTrackingAsync( | s.UserId == ride.DriverUserId
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:406 | public async Task<RideTrackingDto> GetTrackingAsync( | s.UserId == ride.DriverUserId
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:426 | public async Task<RideTrackingDto> GetTrackingAsync( | booking.RiderUserId != userId)
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:438 | public async Task<RideTrackingDto> GetTrackingAsync( | s.UserId == booking.RiderUserId &&
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:477 | private async Task<RideBooking?> ValidateParticipantAsync( | private async Task<RideBooking?> ValidateParticipantAsync(
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:479 | private async Task<RideBooking?> ValidateParticipantAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:487 | private async Task<RideBooking?> ValidateParticipantAsync( | if (ride.DriverUserId != userId)
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:519 | private async Task<RideBooking?> ValidateParticipantAsync( | var booking = await _db.Set<RideBooking>()
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:524 | private async Task<RideBooking?> ValidateParticipantAsync( | b.RiderUserId == userId
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:528 | private async Task<RideBooking?> ValidateParticipantAsync( | ride.DriverUserId == userId)
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:556 | private bool CanTrackRider( | RideBooking booking,
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:597 | private async Task<RideLiveStatus?> FindStatusAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:607 | private async Task<RideLiveStatus?> FindStatusAsync( | s.UserId == userId &&
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:690 | private static void UpdateTravelStatus( | RideBooking? booking,
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:743 | private ParticipantLocationDto MapLocation( | RideBooking? booking,
D:\fyp_Humrah\fyp_Humrah\Services\Common\RideTracking\RideTrackingService.cs:782 | private ParticipantLocationDto MapLocation( | UserId = Convert.ToInt32(status.UserId),
D:\fyp_Humrah\fyp_Humrah\Services\CostSharing\CostEstimation\CostEstimationService.cs:127 | public async Task<FareQuoteDto?> QuoteAsync( | var allocatedSeats = await _db.Set<RideSeat>()
D:\fyp_Humrah\fyp_Humrah\Services\CostSharing\CostEstimation\CostEstimationService.cs:144 | public async Task<FareQuoteDto?> QuoteAsync( | await _db.Set<RideBooking>()
D:\fyp_Humrah\fyp_Humrah\Services\CostSharing\CostEstimation\CostEstimationService.cs:159 | public async Task<FareQuoteDto?> QuoteAsync( | await _db.Set<RideRequest>()
D:\fyp_Humrah\fyp_Humrah\Services\CostSharing\CostEstimation\CostEstimationService.cs:164 | public async Task<FareQuoteDto?> QuoteAsync( | r.RiderUserId == booking.RiderUserId,
D:\fyp_Humrah\fyp_Humrah\Services\CostSharing\CostEstimation\CostEstimationService.cs:178 | public async Task<FareQuoteDto?> QuoteAsync( | request.RiderUserId == plan.UserId)
D:\fyp_Humrah\fyp_Humrah\Services\CostSharing\CostFinalization\CostFinalizationService.cs:62 | public CostFinalizationService( | await _db.Set<RideRequest>()
D:\fyp_Humrah\fyp_Humrah\Services\CostSharing\CostFinalization\CostFinalizationService.cs:417 | private async Task ValidatePassengerAsync( | await _db.Set<RideRequest>()
D:\fyp_Humrah\fyp_Humrah\Services\CostSharing\CostFinalization\JourneyFareUpdater.cs:51 | public async Task UpdateAsync( | var bookings = await _db.Set<RideBooking>()
D:\fyp_Humrah\fyp_Humrah\Services\CostSharing\CostFinalization\JourneyFareUpdater.cs:80 | public async Task UpdateAsync( | var request = await _db.Set<RideRequest>()
D:\fyp_Humrah\fyp_Humrah\Services\CostSharing\CostFinalization\JourneyFareUpdater.cs:84 | public async Task UpdateAsync( | r.RiderUserId == booking.RiderUserId &&
D:\fyp_Humrah\fyp_Humrah\Services\CostSharing\CostFinalization\JourneyFareUpdater.cs:100 | public async Task UpdateAsync( | int seats = await _db.Set<RideSeat>()
D:\fyp_Humrah\fyp_Humrah\Services\CostSharing\CostFinalization\RideFareSettlementService.cs:10 | type initialization | using RequestEntity = fyp_Humrah.Models.RideRequest;
D:\fyp_Humrah\fyp_Humrah\Services\CostSharing\CostFinalization\RideFareSettlementService.cs:64 | public async Task SettleAsync( | var bookings = await _db.Set<RideBooking>()
D:\fyp_Humrah\fyp_Humrah\Services\CostSharing\CostFinalization\RideFareSettlementService.cs:115 | public async Task SettleAsync( | r.RiderUserId == booking.RiderUserId &&
D:\fyp_Humrah\fyp_Humrah\Services\CostSharing\CostFinalization\RideFareSettlementService.cs:132 | public async Task SettleAsync( | await _db.Set<RideSeat>()
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\DriverDocumentService.cs:3 | type initialization | using fyp_Humrah.DTOs.DriverDocuments;
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\DriverDocumentService.cs:7 | type initialization | namespace fyp_Humrah.Services.DriverDocuments;
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\DriverDocumentService.cs:9 | type initialization | public class DriverDocumentService : IDriverDocumentService
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\DriverDocumentService.cs:15 | public DriverDocumentService( | public DriverDocumentService(
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\DriverDocumentService.cs:27 | public DriverDocumentService( | public async Task<List<DriverDocumentDto>>
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\DriverDocumentService.cs:28 | public DriverDocumentService( | GetMyDocumentsAsync(int userId)
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\DriverDocumentService.cs:31 | public DriverDocumentService( | var documents = await _db.DriverDocuments
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\DriverDocumentService.cs:33 | public DriverDocumentService( | .Where(d => d.UserId == userId)
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\DriverDocumentService.cs:35 | public DriverDocumentService( | .Select(d => new DriverDocumentDto
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\DriverDocumentService.cs:39 | public DriverDocumentService( | VerificationStatus = d.VerificationStatus,
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\DriverDocumentService.cs:40 | public DriverDocumentService( | ExpiryDate = d.ExpiryDate,
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\DriverDocumentService.cs:59 | public DriverDocumentService( | public async Task<DriverDocumentDto?>
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\DriverDocumentService.cs:61 | public DriverDocumentService( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\DriverDocumentService.cs:65 | public DriverDocumentService( | var document = await _db.DriverDocuments
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\DriverDocumentService.cs:69 | public DriverDocumentService( | d.UserId == userId)
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\DriverDocumentService.cs:70 | public DriverDocumentService( | .Select(d => new DriverDocumentDto
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\DriverDocumentService.cs:74 | public DriverDocumentService( | VerificationStatus = d.VerificationStatus,
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\DriverDocumentService.cs:75 | public DriverDocumentService( | ExpiryDate = d.ExpiryDate,
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\DriverDocumentService.cs:95 | public async Task<(byte[] Content, string ContentType)?> | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\DriverDocumentService.cs:99 | public async Task<(byte[] Content, string ContentType)?> | // UserId check se ownership verify hogi
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\DriverDocumentService.cs:100 | public async Task<(byte[] Content, string ContentType)?> | string? fileName = await _db.DriverDocuments
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\DriverDocumentService.cs:104 | public async Task<(byte[] Content, string ContentType)?> | d.UserId == userId)
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\DriverDocumentService.cs:114 | public async Task<(byte[] Content, string ContentType)?> | .ReadDriverDocumentAsync(fileName);
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\IDriverDocumentService.cs:2 | type initialization | using fyp_Humrah.DTOs.DriverDocuments;
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\IDriverDocumentService.cs:4 | type initialization | namespace fyp_Humrah.Services.DriverDocuments;
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\IDriverDocumentService.cs:6 | type initialization | public interface IDriverDocumentService
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\IDriverDocumentService.cs:9 | type initialization | Task<List<DriverDocumentDto>> GetMyDocumentsAsync(
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\IDriverDocumentService.cs:10 | type initialization | int userId);
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\IDriverDocumentService.cs:13 | type initialization | Task<DriverDocumentDto?> GetDocumentByIdAsync(
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\IDriverDocumentService.cs:14 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\DriverDocuments\IDriverDocumentService.cs:20 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\FileStorage\IPrivateFileStorageService.cs:33 | type initialization | Task<(byte[] Content, string ContentType)?>ReadDriverDocumentAsync(string storedFileName,CancellationToken cancellationToken = default);
D:\fyp_Humrah\fyp_Humrah\Services\FileStorage\PrivateFileStorageService.cs:31 | public PrivateFileStorageService(IHostEnvironment environment) | "DriverDocuments"
D:\fyp_Humrah\fyp_Humrah\Services\FileStorage\PrivateFileStorageService.cs:322 | public async Task<(byte[] Content, string ContentType)?> | ReadDriverDocumentAsync(
D:\fyp_Humrah\fyp_Humrah\Services\FileStorage\PrivateFileStorageService.cs:349 | public async Task<(byte[] Content, string ContentType)?> | // 4. DriverDocuments folder ka path create karo
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupRideAccessService.cs:28 | public async Task<MatchSnapshot?> PrepareMatchAsync( | if (ride == null || plan?.UserId is not int riderId ||
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupRideAccessService.cs:29 | public async Task<MatchSnapshot?> PrepareMatchAsync( | (actorId != riderId && actorId != ride.DriverUserId) ||
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupRideAccessService.cs:47 | public async Task<RideMatchDto?> RecheckMatchAsync(MatchSnapshot? snapshot, | return agreement != null && agreement.Count == snapshot.Match.PreferenceAgreement.Count &&
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupRideAccessService.cs:48 | public async Task<RideMatchDto?> RecheckMatchAsync(MatchSnapshot? snapshot, | agreement.All(pair => snapshot.Match.PreferenceAgreement.TryGetValue(
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupRideAccessService.cs:63 | public IQueryable<RideShare> VisibleRides( | r.GroupId.HasValue && r.DriverUserId.HasValue &&
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupRideAccessService.cs:66 | public IQueryable<RideShare> VisibleRides( | _db.Set<GroupMember>().Any(m => m.GroupId == r.GroupId &&
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupRideAccessService.cs:67 | public IQueryable<RideShare> VisibleRides( | m.UserId == r.DriverUserId && m.MembershipStatus == "Active") &&
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupRideAccessService.cs:68 | public IQueryable<RideShare> VisibleRides( | (_db.Set<GroupMember>().Any(m => m.GroupId == r.GroupId &&
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupRideAccessService.cs:69 | public IQueryable<RideShare> VisibleRides( | m.UserId == riderId && m.MembershipStatus == "Active") ||
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupRideAccessService.cs:92 | public IQueryable<RiderTripPlan> VisibleRiderPlans( | int? driverId = ride.DriverUserId;
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupRideAccessService.cs:95 | public IQueryable<RiderTripPlan> VisibleRiderPlans( | // Driver ka ID sirf offer eligibility ke liye; audience plan ke UserId se.
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupRideAccessService.cs:99 | public IQueryable<RiderTripPlan> VisibleRiderPlans( | _db.Set<GroupMember>().Any(m => m.GroupId == groupId &&
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupRideAccessService.cs:100 | public IQueryable<RiderTripPlan> VisibleRiderPlans( | m.UserId == driverId && m.MembershipStatus == "Active") &&
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupRideAccessService.cs:101 | public IQueryable<RiderTripPlan> VisibleRiderPlans( | (release || _db.Set<GroupMember>().Any(m => m.GroupId == groupId &&
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupRideAccessService.cs:102 | public IQueryable<RiderTripPlan> VisibleRiderPlans( | m.UserId == p.UserId && m.MembershipStatus == "Active")));
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupRideAccessService.cs:139 | public async Task ValidatePublishAsync(int driverId, int? groupId, | if (!await _db.Set<GroupMember>().AnyAsync(m =>
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupRideAccessService.cs:140 | public async Task ValidatePublishAsync(int driverId, int? groupId, | m.GroupId == groupId && m.UserId == driverId &&
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:35 | public async Task<GroupDto> CreateAsync(int userId, | public async Task<GroupDto> CreateAsync(int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:43 | public async Task<GroupDto> CreateAsync(int userId, | CreatedByUserId = userId,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:51 | public async Task<GroupDto> CreateAsync(int userId, | _db.Set<GroupMember>().Add(new GroupMember
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:54 | public async Task<GroupDto> CreateAsync(int userId, | UserId = userId,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:60 | public async Task<GroupDto> CreateAsync(int userId, | await HintAsync(userId, "Groups");
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:61 | public async Task<GroupDto> CreateAsync(int userId, | return await GetAsync(userId, group.GroupId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:64 | public async Task<List<GroupDto>> GetMineAsync(int userId) | public async Task<List<GroupDto>> GetMineAsync(int userId)
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:70 | public async Task<List<GroupDto>> GetMineAsync(int userId) | _db.Set<GroupMember>().Any(m =>
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:71 | public async Task<List<GroupDto>> GetMineAsync(int userId) | m.GroupId == g.GroupId && m.UserId == userId &&
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:76 | public async Task<List<GroupDto>> GetMineAsync(int userId) | result.Add(await MapGroupAsync(group, userId));
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:81 | public async Task<GroupDto> GetAsync(int userId, int groupId) | public async Task<GroupDto> GetAsync(int userId, int groupId)
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:86 | public async Task<GroupDto> GetAsync(int userId, int groupId) | await RequireMemberAsync(group, userId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:87 | public async Task<GroupDto> GetAsync(int userId, int groupId) | var result = await MapGroupAsync(group, userId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:92 | public async Task<GroupDto> UpdateAsync(int userId, int groupId, | public async Task<GroupDto> UpdateAsync(int userId, int groupId,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:99 | public async Task<GroupDto> UpdateAsync(int userId, int groupId, | await RequireOwnerAsync(group, userId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:106 | public async Task<GroupDto> UpdateAsync(int userId, int groupId, | return await GetAsync(userId, groupId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:109 | public Task LeaveAsync(int userId, int groupId) | public Task LeaveAsync(int userId, int groupId)
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:111 | public Task LeaveAsync(int userId, int groupId) | return EndMembershipAsync(userId, groupId, userId, false);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:114 | public Task RemoveAsync(int userId, int groupId, int memberUserId) | public Task RemoveAsync(int userId, int groupId, int memberUserId)
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:116 | public Task RemoveAsync(int userId, int groupId, int memberUserId) | return EndMembershipAsync(userId, groupId, memberUserId, true);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:119 | private async Task EndMembershipAsync(int userId, int groupId, | private async Task EndMembershipAsync(int userId, int groupId,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:120 | private async Task EndMembershipAsync(int userId, int groupId, | int targetUserId, bool remove)
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:125 | private async Task EndMembershipAsync(int userId, int groupId, | if (remove) await RequireOwnerAsync(group, userId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:126 | private async Task EndMembershipAsync(int userId, int groupId, | else await RequireMemberAsync(group, userId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:127 | private async Task EndMembershipAsync(int userId, int groupId, | if (group.CreatedByUserId == targetUserId)
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:130 | private async Task EndMembershipAsync(int userId, int groupId, | var member = await _db.Set<GroupMember>()
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:132 | private async Task EndMembershipAsync(int userId, int groupId, | m.UserId == targetUserId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:139 | private async Task EndMembershipAsync(int userId, int groupId, | await NotifyAsync(targetUserId,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:140 | private async Task EndMembershipAsync(int userId, int groupId, | $"group-removed:{member.GroupMemberId}:{member.JoinedAt?.Ticks ?? 0}",
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:141 | private async Task EndMembershipAsync(int userId, int groupId, | "GroupMemberRemoved", "Group membership changed",
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:145 | private async Task EndMembershipAsync(int userId, int groupId, | users.Add(targetUserId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:150 | public async Task DeactivateAsync(int userId, int groupId) | public async Task DeactivateAsync(int userId, int groupId)
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:155 | public async Task DeactivateAsync(int userId, int groupId) | await RequireOwnerAsync(group, userId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:163 | public async Task DeactivateAsync(int userId, int groupId) | var pending = await _db.Set<GroupInvitation>().Where(i =>
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:169 | public async Task DeactivateAsync(int userId, int groupId) | if (invite.ReceiverUserId.HasValue)
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:170 | public async Task DeactivateAsync(int userId, int groupId) | users.Add(invite.ReceiverUserId.Value);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:189 | private async Task RequireMemberAsync(RideGroup group, int userId) | private async Task RequireMemberAsync(RideGroup group, int userId)
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:192 | private async Task RequireMemberAsync(RideGroup group, int userId) | !await _db.Set<GroupMember>().AnyAsync(m =>
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:193 | private async Task RequireMemberAsync(RideGroup group, int userId) | m.GroupId == group.GroupId && m.UserId == userId &&
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:198 | private async Task RequireOwnerAsync(RideGroup group, int userId) | private async Task RequireOwnerAsync(RideGroup group, int userId)
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:200 | private async Task RequireOwnerAsync(RideGroup group, int userId) | await RequireMemberAsync(group, userId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:201 | private async Task RequireOwnerAsync(RideGroup group, int userId) | if (group.CreatedByUserId != userId)
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:207 | private Task<List<int>> ActiveUsersAsync(int groupId) | return _db.Set<GroupMember>().Where(m => m.GroupId == groupId &&
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:208 | private Task<List<int>> ActiveUsersAsync(int groupId) | m.UserId.HasValue && m.MembershipStatus == "Active")
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:209 | private Task<List<int>> ActiveUsersAsync(int groupId) | .Select(m => m.UserId!.Value).Distinct().ToListAsync();
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:212 | private async Task<GroupDto> MapGroupAsync(RideGroup g, int userId) | private async Task<GroupDto> MapGroupAsync(RideGroup g, int userId)
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:217 | private async Task<GroupDto> MapGroupAsync(RideGroup g, int userId) | CreatorUserId = g.CreatedByUserId ?? 0,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:221 | private async Task<GroupDto> MapGroupAsync(RideGroup g, int userId) | CanManage = g.CreatedByUserId == userId,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:222 | private async Task<GroupDto> MapGroupAsync(RideGroup g, int userId) | MemberUserIds = await ActiveUsersAsync(g.GroupId)
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:235 | private async Task HintAsync(int userId, string resource) | private async Task HintAsync(int userId, string resource)
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:237 | private async Task HintAsync(int userId, string resource) | try { await _realtime.UserChangedAsync(userId, resource); }
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:249 | public async Task<GroupInvitationDto> InviteAsync(int userId, | public async Task<GroupInvitationDto> InviteAsync(int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:252 | public async Task<GroupInvitationDto> InviteAsync(int userId, | if (input.ReceiverUserId <= 0 || input.ReceiverUserId == userId)
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:257 | public async Task<GroupInvitationDto> InviteAsync(int userId, | await RequireOwnerAsync(group, userId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:258 | public async Task<GroupInvitationDto> InviteAsync(int userId, | int receiver = input.ReceiverUserId;
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:259 | public async Task<GroupInvitationDto> InviteAsync(int userId, | if (!await _db.Set<User>().AnyAsync(u => u.UserId == receiver))
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:261 | public async Task<GroupInvitationDto> InviteAsync(int userId, | if (await _db.Set<GroupMember>().AnyAsync(m =>
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:262 | public async Task<GroupInvitationDto> InviteAsync(int userId, | m.GroupId == groupId && m.UserId == receiver &&
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:266 | public async Task<GroupInvitationDto> InviteAsync(int userId, | var pending = await _db.Set<GroupInvitation>().Where(i =>
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:267 | public async Task<GroupInvitationDto> InviteAsync(int userId, | i.GroupId == groupId && i.ReceiverUserId == receiver &&
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:278 | public async Task<GroupInvitationDto> InviteAsync(int userId, | var invitation = new GroupInvitation
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:280 | public async Task<GroupInvitationDto> InviteAsync(int userId, | GroupId = groupId, SenderUserId = userId,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:281 | public async Task<GroupInvitationDto> InviteAsync(int userId, | ReceiverUserId = receiver, InvitationStatus = "Pending",
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:284 | public async Task<GroupInvitationDto> InviteAsync(int userId, | _db.Set<GroupInvitation>().Add(invitation);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:286 | public async Task<GroupInvitationDto> InviteAsync(int userId, | // Lecture 52: yahan persistent GroupInvitation notification
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:289 | public async Task<GroupInvitationDto> InviteAsync(int userId, | "GroupInvitation", "Group invitation",
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:293 | public async Task<GroupInvitationDto> InviteAsync(int userId, | await HintAsync(receiver, "GroupInvitations");
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:297 | public async Task<List<GroupInvitationDto>> GetInvitationsAsync( | public async Task<List<GroupInvitationDto>> GetInvitationsAsync(
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:298 | public async Task<List<GroupInvitationDto>> GetInvitationsAsync( | int userId)
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:300 | public async Task<List<GroupInvitationDto>> GetInvitationsAsync( | var rows = await _db.Set<GroupInvitation>().AsNoTracking()
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:301 | public async Task<List<GroupInvitationDto>> GetInvitationsAsync( | .Where(i => i.ReceiverUserId == userId ||
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:302 | public async Task<List<GroupInvitationDto>> GetInvitationsAsync( | i.SenderUserId == userId)
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:307 | public async Task<GroupInvitationDto> RespondAsync(int userId, | public async Task<GroupInvitationDto> RespondAsync(int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:311 | public async Task<GroupInvitationDto> RespondAsync(int userId, | var reference = await _db.Set<GroupInvitation>().AsNoTracking()
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:313 | public async Task<GroupInvitationDto> RespondAsync(int userId, | i.ReceiverUserId == userId)
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:320 | public async Task<GroupInvitationDto> RespondAsync(int userId, | var invite = await _db.Set<GroupInvitation>().SingleAsync(i =>
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:321 | public async Task<GroupInvitationDto> RespondAsync(int userId, | i.InvitationId == invitationId && i.ReceiverUserId == userId &&
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:335 | public async Task<GroupInvitationDto> RespondAsync(int userId, | var member = await _db.Set<GroupMember>().SingleOrDefaultAsync(m =>
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:336 | public async Task<GroupInvitationDto> RespondAsync(int userId, | m.GroupId == group.GroupId && m.UserId == userId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:339 | public async Task<GroupInvitationDto> RespondAsync(int userId, | member = new GroupMember { GroupId = group.GroupId,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:340 | public async Task<GroupInvitationDto> RespondAsync(int userId, | UserId = userId };
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:341 | public async Task<GroupInvitationDto> RespondAsync(int userId, | _db.Set<GroupMember>().Add(member);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:349 | public async Task<GroupInvitationDto> RespondAsync(int userId, | if (invite.SenderUserId is int senderId)
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:352 | public async Task<GroupInvitationDto> RespondAsync(int userId, | "GroupInvitationResponse", "Group invitation updated",
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:357 | public async Task<GroupInvitationDto> RespondAsync(int userId, | users.Add(userId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:358 | public async Task<GroupInvitationDto> RespondAsync(int userId, | if (invite.SenderUserId.HasValue) users.Add(invite.SenderUserId.Value);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:361 | public async Task<GroupInvitationDto> RespondAsync(int userId, | await HintManyAsync(users, "GroupInvitations");
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:365 | private static GroupInvitationDto MapInvitation(GroupInvitation i) | private static GroupInvitationDto MapInvitation(GroupInvitation i)
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:371 | private static GroupInvitationDto MapInvitation(GroupInvitation i) | return new GroupInvitationDto
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:374 | private static GroupInvitationDto MapInvitation(GroupInvitation i) | SenderUserId = i.SenderUserId ?? 0,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:375 | private static GroupInvitationDto MapInvitation(GroupInvitation i) | ReceiverUserId = i.ReceiverUserId ?? 0,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:380 | public async Task<GroupRouteDto> CreateRouteAsync(int userId, | public async Task<GroupRouteDto> CreateRouteAsync(int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:384 | public async Task<GroupRouteDto> CreateRouteAsync(int userId, | var groupView = await GetAsync(userId, groupId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:414 | public async Task<GroupRouteDto> CreateRouteAsync(int userId, | await RequireOwnerAsync(group, userId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:449 | public async Task<List<GroupRouteDto>> GetRoutesAsync(int userId, | public async Task<List<GroupRouteDto>> GetRoutesAsync(int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:455 | public async Task<List<GroupRouteDto>> GetRoutesAsync(int userId, | await RequireMemberAsync(group, userId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:503 | public async Task<GroupScheduleDto> CreateScheduleAsync(int userId, | public async Task<GroupScheduleDto> CreateScheduleAsync(int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:520 | public async Task<GroupScheduleDto> CreateScheduleAsync(int userId, | await RequireOwnerAsync(group, userId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:539 | public async Task<GroupScheduleDto> CreateScheduleAsync(int userId, | await NotifyScheduleAsync(users, userId, schedule.GroupScheduleId, "created");
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:546 | public async Task<List<GroupScheduleDto>> GetSchedulesAsync(int userId, | public async Task<List<GroupScheduleDto>> GetSchedulesAsync(int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:552 | public async Task<List<GroupScheduleDto>> GetSchedulesAsync(int userId, | await RequireMemberAsync(group, userId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:579 | public async Task DeactivateRouteAsync(int userId, int groupId, | public async Task DeactivateRouteAsync(int userId, int groupId,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:585 | public async Task DeactivateRouteAsync(int userId, int groupId, | await RequireOwnerAsync(group, userId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:597 | public async Task DeactivateRouteAsync(int userId, int groupId, | await NotifyScheduleAsync(users, userId, s.GroupScheduleId, "deactivated");
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:605 | public async Task DeactivateScheduleAsync(int userId, int groupId, | public async Task DeactivateScheduleAsync(int userId, int groupId,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:611 | public async Task DeactivateScheduleAsync(int userId, int groupId, | await RequireOwnerAsync(group, userId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:620 | public async Task DeactivateScheduleAsync(int userId, int groupId, | await NotifyScheduleAsync(users, userId, scheduleId, "deactivated");
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:627 | private Task NotifyAsync(int userId, string key, string type, string title, string message) | private Task NotifyAsync(int userId, string key, string type, string title, string message)
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:632 | private Task NotifyAsync(int userId, string key, string type, string title, string message) | UserId = userId, DedupKey = key, NotificationType = type,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:647 | public async Task<List<GroupOccurrenceDto>> GetOccurrencesAsync( | int userId, int groupId, int scheduleId, int days)
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:653 | public async Task<List<GroupOccurrenceDto>> GetOccurrencesAsync( | await RequireMemberAsync(group, userId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\GroupService.cs:686 | public async Task<List<GroupOccurrenceDto>> GetOccurrencesAsync( | RideShareId = r.RideShareId, DriverUserId = r.DriverUserId,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\IGroupService.cs:7 | type initialization | Task<GroupDto> CreateAsync(int userId, CreateGroupDto input);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\IGroupService.cs:8 | type initialization | Task<List<GroupDto>> GetMineAsync(int userId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\IGroupService.cs:9 | type initialization | Task<GroupDto> GetAsync(int userId, int groupId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\IGroupService.cs:10 | type initialization | Task<GroupDto> UpdateAsync(int userId, int groupId,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\IGroupService.cs:12 | type initialization | Task LeaveAsync(int userId, int groupId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\IGroupService.cs:13 | type initialization | Task RemoveAsync(int userId, int groupId, int memberUserId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\IGroupService.cs:14 | type initialization | Task DeactivateAsync(int userId, int groupId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\IGroupService.cs:15 | type initialization | Task<GroupInvitationDto> InviteAsync(int userId, int groupId,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\IGroupService.cs:17 | type initialization | Task<List<GroupInvitationDto>> GetInvitationsAsync(int userId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\IGroupService.cs:18 | type initialization | Task<GroupInvitationDto> RespondAsync(int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\IGroupService.cs:20 | type initialization | Task<GroupRouteDto> CreateRouteAsync(int userId, int groupId,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\IGroupService.cs:22 | type initialization | Task<List<GroupRouteDto>> GetRoutesAsync(int userId, int groupId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\IGroupService.cs:23 | type initialization | Task<GroupScheduleDto> CreateScheduleAsync(int userId, int groupId,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\IGroupService.cs:25 | type initialization | Task<List<GroupScheduleDto>> GetSchedulesAsync(int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\IGroupService.cs:27 | type initialization | Task DeactivateRouteAsync(int userId, int groupId, int routeId);
D:\fyp_Humrah\fyp_Humrah\Services\Groups\IGroupService.cs:28 | type initialization | Task DeactivateScheduleAsync(int userId, int groupId,
D:\fyp_Humrah\fyp_Humrah\Services\Groups\IGroupService.cs:31 | type initialization | int userId, int groupId, int scheduleId, int days);
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\IMatchingFilterService.cs:15 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\IMatchingFilterService.cs:18 | type initialization | // Compatible group ki agreed Boolean preferences retrieve karna
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:31 | public MatchingFilterService( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:41 | public MatchingFilterService( | p.UserId == userId
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:75 | public MatchingFilterService( | _db.Set<RideShare>().AsNoTracking(), userId, now)
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:79 | public MatchingFilterService( | r.DriverUserId != null &&
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:81 | public MatchingFilterService( | r.DriverUserId != userId &&
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:92 | public MatchingFilterService( | r.RideSeats.Count(s =>
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:131 | public MatchingFilterService( | !ride.DriverUserId.HasValue ||
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:132 | public MatchingFilterService( | !ride.VehicleId.HasValue ||
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:145 | public MatchingFilterService( | if (!plan.UserId.HasValue ||
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:146 | public MatchingFilterService( | ride.DriverUserId == plan.UserId)
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:152 | public MatchingFilterService( | ride.RideShareId, plan.UserId.Value, now))
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:165 | public MatchingFilterService( | v.VehicleId == ride.VehicleId &&
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:166 | public MatchingFilterService( | v.UserId == ride.DriverUserId &&
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:167 | public MatchingFilterService( | v.IsVerified == true &&
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:177 | public MatchingFilterService( | var seats = await _db.Set<RideSeat>()
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:193 | public MatchingFilterService( | // Preference catalog retrieve karna
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:194 | public MatchingFilterService( | var catalog = await _db.Set<Preference>()
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:197 | public MatchingFilterService( | p => p.PreferenceId
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:200 | public MatchingFilterService( | var smokingPreference = catalog.Values
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:202 | public MatchingFilterService( | p.PreferenceCode ==
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:204 | public MatchingFilterService( | p.CreatedByUserId == null
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:207 | public MatchingFilterService( | if (smokingPreference == null)
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:211 | public MatchingFilterService( | "Smoking preference is not configured."
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:215 | public MatchingFilterService( | // Tamam participants ki preferences
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:216 | public MatchingFilterService( | List<List<JourneyPreference>> participants =
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:217 | public MatchingFilterService( | new List<List<JourneyPreference>>();
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:219 | public MatchingFilterService( | // Driver ki saved journey preferences
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:220 | public MatchingFilterService( | var driverPreferences =
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:221 | public MatchingFilterService( | await _db.Set<JourneyPreference>()
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:228 | public MatchingFilterService( | participants.Add(driverPreferences);
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:230 | public MatchingFilterService( | // New rider ki saved journey preferences
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:231 | public MatchingFilterService( | var riderPreferences =
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:232 | public MatchingFilterService( | await _db.Set<JourneyPreference>()
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:240 | public MatchingFilterService( | participants.Add(riderPreferences);
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:257 | public MatchingFilterService( | // Existing bookings ki confirmed preferences
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:260 | public MatchingFilterService( | // Har existing booking ki preferences load karna
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:264 | public MatchingFilterService( | await _db.Set<RideBooking>()
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:280 | public MatchingFilterService( | if (booking.RiderUserId == plan.UserId)
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:287 | public MatchingFilterService( | await _db.Set<RideRequest>()
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:296 | public MatchingFilterService( | r.RiderUserId ==
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:297 | public MatchingFilterService( | booking.RiderUserId
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:306 | public MatchingFilterService( | request.PreferenceAgreementJson))
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:318 | public MatchingFilterService( | request.PreferenceAgreementJson
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:329 | public MatchingFilterService( | smokingPreference.PreferenceId))
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:336 | public MatchingFilterService( | // Confirmed preference ko validate karna
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:364 | public MatchingFilterService( | p.UserId ==
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:365 | public MatchingFilterService( | booking.RiderUserId
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:373 | public MatchingFilterService( | // Passenger ki saved journey preferences
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:374 | public MatchingFilterService( | var passengerPreferences =
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:375 | public MatchingFilterService( | await _db.Set<JourneyPreference>()
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:384 | public MatchingFilterService( | passengerPreferences
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:410 | public MatchingFilterService( | PreferenceCompatibilityCalculator
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:414 | public MatchingFilterService( | smokingPreference.PreferenceId,
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:423 | public MatchingFilterService( | // Confirmed aur strict preferences se agreement banana
D:\fyp_Humrah\fyp_Humrah\Services\Matching\MatchingFilters\MatchingFilterService.cs:424 | public MatchingFilterService( | return PreferenceCompatibilityCalculator
D:\fyp_Humrah\fyp_Humrah\Services\Matching\RideMatching\IRideMatchingService.cs:10 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Matching\RideMatching\IRideMatchingService.cs:18 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Matching\RideMatching\RideMatchingService.cs:45 | public RideMatchingService( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Matching\RideMatching\RideMatchingService.cs:56 | public RideMatchingService( | p.UserId == userId,
D:\fyp_Humrah\fyp_Humrah\Services\Matching\RideMatching\RideMatchingService.cs:86 | public RideMatchingService( | _db.Set<RideShare>().AsNoTracking(), userId, now)
D:\fyp_Humrah\fyp_Humrah\Services\Matching\RideMatching\RideMatchingService.cs:90 | public RideMatchingService( | r.DriverUserId != null &&
D:\fyp_Humrah\fyp_Humrah\Services\Matching\RideMatching\RideMatchingService.cs:92 | public RideMatchingService( | r.DriverUserId != userId &&
D:\fyp_Humrah\fyp_Humrah\Services\Matching\RideMatching\RideMatchingService.cs:103 | public RideMatchingService( | r.RideSeats.Count(s =>
D:\fyp_Humrah\fyp_Humrah\Services\Matching\RideMatching\RideMatchingService.cs:156 | public RideMatchingService( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Matching\RideMatching\RideMatchingService.cs:167 | public RideMatchingService( | r.DriverUserId == userId,
D:\fyp_Humrah\fyp_Humrah\Services\Matching\RideMatching\RideMatchingService.cs:190 | public RideMatchingService( | int availableSeats = await _db.Set<RideSeat>()
D:\fyp_Humrah\fyp_Humrah\Services\Matching\RideMatching\RideMatchingService.cs:206 | public RideMatchingService( | p.UserId != null &&
D:\fyp_Humrah\fyp_Humrah\Services\Matching\RideMatching\RideMatchingService.cs:208 | public RideMatchingService( | p.UserId != userId &&
D:\fyp_Humrah\fyp_Humrah\Services\Matching\RouteMatching\RouteMatchingService.cs:75 | public async Task<RideMatchDto?> EvaluateAsync( | // ki preference compatibility check karna
D:\fyp_Humrah\fyp_Humrah\Services\Matching\RouteMatching\RouteMatchingService.cs:441 | public async Task<RideMatchDto?> EvaluateAsync( | (!plan.UserId.HasValue || !await _groupAccess.IsVisibleAsync(
D:\fyp_Humrah\fyp_Humrah\Services\Matching\RouteMatching\RouteMatchingService.cs:442 | public async Task<RideMatchDto?> EvaluateAsync( | ride.RideShareId, plan.UserId.Value, DateTime.UtcNow,
D:\fyp_Humrah\fyp_Humrah\Services\Matching\RouteMatching\RouteMatchingService.cs:517 | private async Task<List<PlannedPoint>?>BuildExistingPointsAsync(RideShare ride,RoutePath driverPath,double originalKm,CancellationToken cancellationToken) | var bookingIds = await _db.Set<RideSeat>()
D:\fyp_Humrah\fyp_Humrah\Services\Matching\RouteMatching\RouteMatchingService.cs:530 | private async Task<List<PlannedPoint>?>BuildExistingPointsAsync(RideShare ride,RoutePath driverPath,double originalKm,CancellationToken cancellationToken) | await _db.Set<RideBooking>()
D:\fyp_Humrah\fyp_Humrah\Services\Matching\RouteMatching\RouteMatchingService.cs:544 | private async Task<List<PlannedPoint>?>BuildExistingPointsAsync(RideShare ride,RoutePath driverPath,double originalKm,CancellationToken cancellationToken) | await _db.Set<RideRequest>()
D:\fyp_Humrah\fyp_Humrah\Services\Matching\RouteMatching\RouteMatchingService.cs:549 | private async Task<List<PlannedPoint>?>BuildExistingPointsAsync(RideShare ride,RoutePath driverPath,double originalKm,CancellationToken cancellationToken) | r.RiderUserId == booking.RiderUserId,
D:\fyp_Humrah\fyp_Humrah\Services\Matching\RouteMatching\RouteMatchingService.cs:566 | private async Task<List<PlannedPoint>?>BuildExistingPointsAsync(RideShare ride,RoutePath driverPath,double originalKm,CancellationToken cancellationToken) | p.UserId == booking.RiderUserId,
D:\fyp_Humrah\fyp_Humrah\Services\Matching\RouteMatching\RouteMatchingService.cs:877 | private RideMatchDto? BuildMatchResult( | DriverUserId = ride.DriverUserId!.Value,
D:\fyp_Humrah\fyp_Humrah\Services\Matching\RouteMatching\RouteMatchingService.cs:879 | private RideMatchDto? BuildMatchResult( | RiderUserId = plan.UserId!.Value,
D:\fyp_Humrah\fyp_Humrah\Services\Matching\RouteMatching\RouteMatchingService.cs:949 | private RideMatchDto? BuildMatchResult( | PreferenceAgreement = agreement,
D:\fyp_Humrah\fyp_Humrah\Services\ProfileActivity\IProfileActivityService.cs:9 | type initialization | Task<ActivityOverviewDto?> GetRiderActivityAsync(int userId);
D:\fyp_Humrah\fyp_Humrah\Services\ProfileActivity\IProfileActivityService.cs:12 | type initialization | Task<ActivityOverviewDto?> GetDriverActivityAsync(int userId);
D:\fyp_Humrah\fyp_Humrah\Services\ProfileActivity\ProfileActivityService.cs:22 | public async Task<ActivityOverviewDto?> GetRiderActivityAsync( | int userId)
D:\fyp_Humrah\fyp_Humrah\Services\ProfileActivity\ProfileActivityService.cs:26 | public async Task<ActivityOverviewDto?> GetRiderActivityAsync( | .AnyAsync(u => u.UserId == userId);
D:\fyp_Humrah\fyp_Humrah\Services\ProfileActivity\ProfileActivityService.cs:33 | public async Task<ActivityOverviewDto?> GetRiderActivityAsync( | from booking in _db.RideBookings.AsNoTracking()
D:\fyp_Humrah\fyp_Humrah\Services\ProfileActivity\ProfileActivityService.cs:36 | public async Task<ActivityOverviewDto?> GetRiderActivityAsync( | where booking.RiderUserId == userId
D:\fyp_Humrah\fyp_Humrah\Services\ProfileActivity\ProfileActivityService.cs:64 | public async Task<ActivityOverviewDto?> GetRiderActivityAsync( | userId, false);
D:\fyp_Humrah\fyp_Humrah\Services\ProfileActivity\ProfileActivityService.cs:84 | public async Task<ActivityOverviewDto?> GetDriverActivityAsync( | int userId)
D:\fyp_Humrah\fyp_Humrah\Services\ProfileActivity\ProfileActivityService.cs:88 | public async Task<ActivityOverviewDto?> GetDriverActivityAsync( | .AnyAsync(u => u.UserId == userId);
D:\fyp_Humrah\fyp_Humrah\Services\ProfileActivity\ProfileActivityService.cs:96 | public async Task<ActivityOverviewDto?> GetDriverActivityAsync( | .Where(r => r.DriverUserId == userId);
D:\fyp_Humrah\fyp_Humrah\Services\ProfileActivity\ProfileActivityService.cs:123 | public async Task<ActivityOverviewDto?> GetDriverActivityAsync( | userId, true);
D:\fyp_Humrah\fyp_Humrah\Services\ProfileActivity\ProfileActivityService.cs:146 | private async Task<( | GetReceivedRatingsAsync(int userId, bool asDriver)
D:\fyp_Humrah\fyp_Humrah\Services\ProfileActivity\ProfileActivityService.cs:151 | private async Task<( | join booking in _db.RideBookings.AsNoTracking()
D:\fyp_Humrah\fyp_Humrah\Services\ProfileActivity\ProfileActivityService.cs:155 | private async Task<( | where rating.ReviewedUserId == userId
D:\fyp_Humrah\fyp_Humrah\Services\ProfileActivity\ProfileActivityService.cs:164 | private async Task<( | x.ride.DriverUserId == userId);
D:\fyp_Humrah\fyp_Humrah\Services\ProfileActivity\ProfileActivityService.cs:169 | private async Task<( | x.booking.RiderUserId == userId);
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:68 | public async Task<DriverRideResponseDto> PublishRideAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:69 | public async Task<DriverRideResponseDto> PublishRideAsync( | PublishRideRequestDto request)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:75 | public async Task<DriverRideResponseDto> PublishRideAsync( | await ValidateDriverAsync(userId);
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:78 | public async Task<DriverRideResponseDto> PublishRideAsync( | int? templateId = await ApplyGroupTemplateAsync(userId, request);
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:90 | public async Task<DriverRideResponseDto> PublishRideAsync( | await ValidateGroupOfferAsync(userId, request, templateId);
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:93 | public async Task<DriverRideResponseDto> PublishRideAsync( | await ValidateVehicleAsync(userId, request);
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:95 | public async Task<DriverRideResponseDto> PublishRideAsync( | // Journey preferences validate karna
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:96 | public async Task<DriverRideResponseDto> PublishRideAsync( | await ValidatePreferencesAsync(
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:97 | public async Task<DriverRideResponseDto> PublishRideAsync( | userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:104 | public async Task<DriverRideResponseDto> PublishRideAsync( | ride.DriverUserId = userId;
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:117 | public async Task<DriverRideResponseDto> PublishRideAsync( | // Seats, stopovers aur preferences banana
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:129 | public async Task<DriverRideResponseDto> PublishRideAsync( | memberIds = await _db.Set<GroupMember>().Where(m =>
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:131 | public async Task<DriverRideResponseDto> PublishRideAsync( | m.UserId.HasValue && m.UserId.Value > 0 && m.UserId != userId)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:132 | public async Task<DriverRideResponseDto> PublishRideAsync( | .Select(m => m.UserId!.Value).Distinct().ToListAsync();
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:136 | public async Task<DriverRideResponseDto> PublishRideAsync( | UserId = memberId, RideShareId = ride.RideShareId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:159 | public async Task<DriverRideResponseDto> PublishRideAsync( | GetMyRidesAsync(int userId)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:164 | public async Task<DriverRideResponseDto> PublishRideAsync( | .Where(r => r.DriverUserId == userId)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:185 | public async Task<DriverRideResponseDto> PublishRideAsync( | GetRideByIdAsync(int userId, int rideId)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:192 | public async Task<DriverRideResponseDto> PublishRideAsync( | r.DriverUserId == userId
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:210 | public async Task<DriverRideResponseDto> PublishRideAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:212 | public async Task<DriverRideResponseDto> PublishRideAsync( | PublishRideRequestDto request,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:224 | public async Task<DriverRideResponseDto> PublishRideAsync( | r.DriverUserId == userId
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:233 | public async Task<DriverRideResponseDto> PublishRideAsync( | await ValidateDriverAsync(userId, requireDriverMode: false);
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:243 | public async Task<DriverRideResponseDto> PublishRideAsync( | int? templateId = await ApplyGroupTemplateAsync(userId, request);
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:254 | public async Task<DriverRideResponseDto> PublishRideAsync( | await ValidateGroupOfferAsync(userId, request, templateId, rideId);
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:260 | public async Task<DriverRideResponseDto> PublishRideAsync( | r.DriverUserId == userId
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:276 | public async Task<DriverRideResponseDto> PublishRideAsync( | await EnsureNoRideRequestsAsync(ride);
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:278 | public async Task<DriverRideResponseDto> PublishRideAsync( | await ValidateVehicleAsync(userId, request);
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:280 | public async Task<DriverRideResponseDto> PublishRideAsync( | await ValidatePreferencesAsync(userId, request);
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:283 | public async Task<DriverRideResponseDto> PublishRideAsync( | _db.RideSeats.RemoveRange(
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:284 | public async Task<DriverRideResponseDto> PublishRideAsync( | ride.RideSeats.ToList()
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:292 | public async Task<DriverRideResponseDto> PublishRideAsync( | // Purani preferences remove karna
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:293 | public async Task<DriverRideResponseDto> PublishRideAsync( | _db.JourneyPreferences.RemoveRange(
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:294 | public async Task<DriverRideResponseDto> PublishRideAsync( | ride.JourneyPreferences.ToList()
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:297 | public async Task<DriverRideResponseDto> PublishRideAsync( | ride.RideSeats.Clear();
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:301 | public async Task<DriverRideResponseDto> PublishRideAsync( | ride.JourneyPreferences.Clear();
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:314 | public async Task<DriverRideResponseDto> PublishRideAsync( | // Updated seats, stops aur preferences banana
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:330 | public async Task<bool> CancelRideAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:337 | public async Task<bool> CancelRideAsync( | await _lifecycle.CancelAsync(userId, rideId, rowVersion);
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:352 | private async Task<int?> ApplyGroupTemplateAsync( | int userId, PublishRideRequestDto request, bool apply = true)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:365 | private async Task<int?> ApplyGroupTemplateAsync( | g.IsActive == true && _db.Set<GroupMember>().Any(m =>
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:366 | private async Task<int?> ApplyGroupTemplateAsync( | m.GroupId == g.GroupId && m.UserId == userId &&
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:438 | private async Task ValidateGroupOfferAsync(int userId, | private async Task ValidateGroupOfferAsync(int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:439 | private async Task ValidateGroupOfferAsync(int userId, | PublishRideRequestDto request, int? templateId, int? existingRideId = null)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:442 | private async Task ValidateGroupOfferAsync(int userId, | await _groupAccess.ValidatePublishAsync(userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:447 | private async Task ValidateGroupOfferAsync(int userId, | if (await ApplyGroupTemplateAsync(userId, request, apply: false) != templateId)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:454 | private async Task ValidateGroupOfferAsync(int userId, | r.DriverUserId == userId && r.GroupId == request.GroupId &&
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:463 | private static void ValidateRequest( | PublishRideRequestDto request)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:529 | private static void ValidateRequest( | if (request.VehicleId <= 0 ||
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:618 | private async Task ValidateDriverAsync(int userId, bool requireDriverMode = true) | private async Task ValidateDriverAsync(int userId, bool requireDriverMode = true)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:623 | private async Task ValidateDriverAsync(int userId, bool requireDriverMode = true) | userId
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:636 | private async Task ValidateDriverAsync(int userId, bool requireDriverMode = true) | !profile.DriverVerified || profile.EmergencyContactCount < 1)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:651 | private async Task ValidateVehicleAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:652 | private async Task ValidateVehicleAsync( | PublishRideRequestDto request)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:657 | private async Task ValidateVehicleAsync( | v.VehicleId == request.VehicleId &&
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:658 | private async Task ValidateVehicleAsync( | v.UserId == userId
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:669 | private async Task ValidateVehicleAsync( | if (vehicle.IsVerified != true)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:697 | private async Task ValidateVehicleAsync( | bool validLicense = await _db.DriverDocuments
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:699 | private async Task ValidateVehicleAsync( | d.UserId == userId &&
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:701 | private async Task ValidateVehicleAsync( | d.VerificationStatus == "Approved" &&
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:702 | private async Task ValidateVehicleAsync( | d.ExpiryDate.HasValue &&
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:703 | private async Task ValidateVehicleAsync( | d.ExpiryDate.Value >= departureDate
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:717 | private async Task ValidateVehicleAsync( | // 9. VALIDATE JOURNEY PREFERENCES
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:720 | private async Task ValidatePreferencesAsync( | private async Task ValidatePreferencesAsync(
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:721 | private async Task ValidatePreferencesAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:722 | private async Task ValidatePreferencesAsync( | PublishRideRequestDto request)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:724 | private async Task ValidatePreferencesAsync( | if (request.Preferences == null)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:728 | private async Task ValidatePreferencesAsync( | "Invalid preferences."
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:734 | private async Task ValidatePreferencesAsync( | foreach (var item in request.Preferences)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:737 | private async Task ValidatePreferencesAsync( | !usedIds.Add(item.PreferenceId))
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:741 | private async Task ValidatePreferencesAsync( | "Duplicate or invalid preference."
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:745 | private async Task ValidatePreferencesAsync( | // Database se preference retrieve karna
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:746 | private async Task ValidatePreferencesAsync( | var preference = await _db.Preferences
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:748 | private async Task ValidatePreferencesAsync( | p.PreferenceId == item.PreferenceId &&
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:749 | private async Task ValidatePreferencesAsync( | (p.CreatedByUserId == null ||
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:750 | private async Task ValidatePreferencesAsync( | p.CreatedByUserId == userId)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:753 | private async Task ValidatePreferencesAsync( | if (preference == null)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:757 | private async Task ValidatePreferencesAsync( | "Invalid preference ID."
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:761 | private async Task ValidatePreferencesAsync( | // Boolean preference validate karna
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:762 | private async Task ValidatePreferencesAsync( | if (preference.ValueType == "Boolean")
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:769 | private async Task ValidatePreferencesAsync( | "Boolean preference value is required."
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:773 | private async Task ValidatePreferencesAsync( | // Numeric preference validate karna
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:774 | private async Task ValidatePreferencesAsync( | else if (preference.ValueType == "Number")
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:782 | private async Task ValidatePreferencesAsync( | "Valid numeric preference is required."
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:790 | private async Task ValidatePreferencesAsync( | "Unsupported preference type."
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:793 | private async Task ValidatePreferencesAsync( | // Smoking preference ki ID database se lena
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:794 | private async Task ValidatePreferencesAsync( | int smokingPreferenceId = await _db.Set<Preference>()
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:796 | private async Task ValidatePreferencesAsync( | p.PreferenceCode == "JOURNEY_SMOKING_ALLOWED" &&
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:797 | private async Task ValidatePreferencesAsync( | p.CreatedByUserId == null)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:798 | private async Task ValidatePreferencesAsync( | .Select(p => p.PreferenceId)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:801 | private async Task ValidatePreferencesAsync( | if (smokingPreferenceId == 0)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:805 | private async Task ValidatePreferencesAsync( | "Smoking preference is not configured."
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:809 | private async Task ValidatePreferencesAsync( | // Driver ya rider ne smoking preference select ki hai
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:810 | private async Task ValidatePreferencesAsync( | if (!usedIds.Contains(smokingPreferenceId))
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:814 | private async Task ValidatePreferencesAsync( | "Smoking preference is required."
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:827 | private async Task ValidatePreferencesAsync( | PublishRideRequestDto request)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:926 | private  void SetRideDetails( | PublishRideRequestDto request,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:929 | private  void SetRideDetails( | ride.VehicleId = request.VehicleId;
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:983 | private  void SetRideDetails( | // 13. CREATE SEATS, STOPS AND PREFERENCES
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:988 | private static void AddRideChildren( | PublishRideRequestDto request,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:996 | private static void AddRideChildren( | RideSeat seat = new RideSeat();
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1002 | private static void AddRideChildren( | ride.RideSeats.Add(seat);
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1059 | private static void AddRideChildren( | // Journey-specific preferences save karna
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1060 | private static void AddRideChildren( | foreach (var input in request.Preferences)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1062 | private static void AddRideChildren( | JourneyPreference preference =
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1063 | private static void AddRideChildren( | new JourneyPreference();
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1065 | private static void AddRideChildren( | preference.PreferenceId =
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1066 | private static void AddRideChildren( | input.PreferenceId;
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1068 | private static void AddRideChildren( | preference.BooleanValue =
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1071 | private static void AddRideChildren( | preference.NumberValue =
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1074 | private static void AddRideChildren( | preference.RiderTripPlanId = null;
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1075 | private static void AddRideChildren( | preference.AllowCompromise = input.AllowCompromise;
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1077 | private static void AddRideChildren( | ride.JourneyPreferences.Add(preference);
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1127 | private async Task EnsureNoRideRequestsAsync( | private async Task EnsureNoRideRequestsAsync(
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1133 | private async Task EnsureNoRideRequestsAsync( | r.RideRequests.Any()
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1136 | private async Task EnsureNoRideRequestsAsync( | bool hasBookings = ride.RideSeats
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1155 | private IQueryable<RideShare> GetRideQuery() | // Related seats, stops aur preferences load karna
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1157 | private IQueryable<RideShare> GetRideQuery() | .Include(r => r.RideSeats)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1159 | private IQueryable<RideShare> GetRideQuery() | .Include(r => r.JourneyPreferences)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1176 | private static DriverRideResponseDto MapResponse( | result.DriverUserId =
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1177 | private static DriverRideResponseDto MapResponse( | ride.DriverUserId ?? 0;
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1181 | private static DriverRideResponseDto MapResponse( | result.VehicleId = ride.VehicleId;
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1204 | private static DriverRideResponseDto MapResponse( | ride.RideSeats.Count;
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1207 | private static DriverRideResponseDto MapResponse( | result.AvailableSeats = ride.RideSeats
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1284 | private static DriverRideResponseDto MapResponse( | // Saved preferences return karna
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1285 | private static DriverRideResponseDto MapResponse( | foreach (var preference in
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1286 | private static DriverRideResponseDto MapResponse( | ride.JourneyPreferences)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1288 | private static DriverRideResponseDto MapResponse( | if (!preference.PreferenceId.HasValue)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1293 | private static DriverRideResponseDto MapResponse( | result.Preferences.Add(
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1294 | private static DriverRideResponseDto MapResponse( | new RidePreferenceInputDto
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1296 | private static DriverRideResponseDto MapResponse( | PreferenceId =
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1297 | private static DriverRideResponseDto MapResponse( | preference.PreferenceId.Value,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1300 | private static DriverRideResponseDto MapResponse( | preference.BooleanValue,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1303 | private static DriverRideResponseDto MapResponse( | preference.NumberValue,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1304 | private static DriverRideResponseDto MapResponse( | AllowCompromise=preference.AllowCompromise,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\DriverRideService.cs:1333 | private void PrepareDepartureTime( | PublishRideRequestDto request)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\IDriverRideService.cs:9 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\IDriverRideService.cs:10 | type initialization | PublishRideRequestDto request
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\IDriverRideService.cs:15 | type initialization | int userId
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\IDriverRideService.cs:20 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\IDriverRideService.cs:26 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\IDriverRideService.cs:28 | type initialization | PublishRideRequestDto request,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\IDriverRideService.cs:34 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\UpdateRideRequestDto.cs:5 | type initialization | public class UpdateRideRequestDto
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\UpdateRideRequestDto.cs:6 | type initialization | : PublishRideRequestDto
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\DriverRide\UpdateRideRequestDto.cs:14 | type initialization | public class CancelRideRequestDto
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\IRideLifecycleService.cs:9 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\IRideLifecycleService.cs:15 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\IRideLifecycleService.cs:22 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\IRideLifecycleService.cs:29 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\IRideLifecycleService.cs:36 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\IRideLifecycleService.cs:43 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\IRideLifecycleService.cs:49 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\IRideLifecycleService.cs:56 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\IRideLifecycleService.cs:67 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\IRideLifecycleService.cs:73 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\IRideLifecycleService.cs:81 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:19 | type initialization | using RequestEntity = fyp_Humrah.Models.RideRequest;
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:61 | public async Task StartAsync(int userId, int rideId) | public async Task StartAsync(int userId, int rideId)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:64 | public async Task StartAsync(int userId, int rideId) | userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:73 | public async Task ArriveAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:78 | public async Task ArriveAsync( | userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:88 | public async Task PickupAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:93 | public async Task PickupAsync( | userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:103 | public async Task DropoffAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:108 | public async Task DropoffAsync( | userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:118 | public async Task NoShowAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:123 | public async Task NoShowAsync( | userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:133 | public async Task CompleteAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:137 | public async Task CompleteAsync( | userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:146 | public async Task CancelAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:160 | public async Task CancelAsync( | userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:170 | public Task<RideLifecycleDto> GetAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:173 | public Task<RideLifecycleDto> GetAsync( | return GetStateAsync(userId, rideId);
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:182 | public async Task<RideLifecycleDto> ChangeRideAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:198 | public async Task<RideLifecycleDto> ChangeRideAsync( | if (ride.DriverUserId != userId)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:229 | public async Task<RideLifecycleDto> ChangeRideAsync( | var passengerIds = await _db.Set<RideBooking>()
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:231 | public async Task<RideLifecycleDto> ChangeRideAsync( | booking.RiderUserId.HasValue &&
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:234 | public async Task<RideLifecycleDto> ChangeRideAsync( | .Select(booking => booking.RiderUserId!.Value)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:238 | public async Task<RideLifecycleDto> ChangeRideAsync( | foreach (int participantId in passengerIds.Append(userId).Distinct().Order())
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:241 | public async Task<RideLifecycleDto> ChangeRideAsync( | await StartRideAsync(ride, userId);
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:245 | public async Task<RideLifecycleDto> ChangeRideAsync( | await CompleteRideAsync(ride, userId);
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:249 | public async Task<RideLifecycleDto> ChangeRideAsync( | await CancelRideAsync(ride, userId);
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:303 | public async Task<RideLifecycleDto> ChangeRideAsync( | return await GetStateAsync(userId, rideId);
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:352 | private async Task StartRideAsync( | v.VehicleId == ride.VehicleId &&
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:353 | private async Task StartRideAsync( | v.UserId == driverId &&
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:354 | private async Task StartRideAsync( | v.IsVerified == true
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:362 | private async Task StartRideAsync( | await _db.Set<DriverDocument>()
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:364 | private async Task StartRideAsync( | d.UserId == driverId &&
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:366 | private async Task StartRideAsync( | d.VerificationStatus == "Approved" &&
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:367 | private async Task StartRideAsync( | d.ExpiryDate.HasValue &&
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:368 | private async Task StartRideAsync( | d.ExpiryDate.Value >= today
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:416 | public async Task<RideLifecycleDto> ChangePassengerAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:431 | public async Task<RideLifecycleDto> ChangePassengerAsync( | await _db.Set<RideBooking>()
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:446 | public async Task<RideLifecycleDto> ChangePassengerAsync( | bool isDriver = ride.DriverUserId == userId;
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:448 | public async Task<RideLifecycleDto> ChangePassengerAsync( | bool isRider = booking.RiderUserId == userId;
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:481 | public async Task<RideLifecycleDto> ChangePassengerAsync( | userId
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:491 | public async Task<RideLifecycleDto> ChangePassengerAsync( | userId
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:501 | public async Task<RideLifecycleDto> ChangePassengerAsync( | userId
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:512 | public async Task<RideLifecycleDto> ChangePassengerAsync( | userId
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:523 | public async Task<RideLifecycleDto> ChangePassengerAsync( | userId
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:578 | public async Task<RideLifecycleDto> ChangePassengerAsync( | return await GetStateAsync(userId, rideId);
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:588 | private async Task ArriveAsync( | RideBooking booking,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:634 | private async Task PickupAsync( | RideBooking booking,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:752 | private async Task DropoffAsync( | RideBooking booking,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:813 | private async Task<bool> NoShowAsync( | RideBooking booking,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:892 | private async Task<bool> CancelPassengerAsync( | RideBooking booking,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:893 | private async Task<bool> CancelPassengerAsync( | int userId)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:913 | private async Task<bool> CancelPassengerAsync( | userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:920 | private static bool CanCancelBooking(RideShare ride, RideBooking booking, DateTime now) | private static bool CanCancelBooking(RideShare ride, RideBooking booking, DateTime now)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:933 | private async Task RemovePassengerAsync( | RideBooking booking,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:943 | private async Task RemovePassengerAsync( | r.RiderUserId == booking.RiderUserId
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:960 | private async Task RemovePassengerAsync( | p.UserId == booking.RiderUserId
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:1083 | private async Task CompleteRideAsync( | await _db.Set<RideBooking>()
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:1157 | private async Task CancelRideAsync( | await _db.Set<RideBooking>()
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:1177 | private async Task CancelRideAsync( | await _db.Set<RideBooking>()
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:1276 | public async Task<RideLifecycleDto> GetStateAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:1296 | public async Task<RideLifecycleDto> GetStateAsync( | bool isDriver = ride.DriverUserId == userId;
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:1301 | public async Task<RideLifecycleDto> GetStateAsync( | await _db.Set<RideBooking>()
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:1307 | public async Task<RideLifecycleDto> GetStateAsync( | b.RiderUserId == userId
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:1346 | public async Task<RideLifecycleDto> GetStateAsync( | DriverUserId =
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:1347 | public async Task<RideLifecycleDto> GetStateAsync( | Convert.ToInt32(ride.DriverUserId),
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:1428 | public async Task<RideLifecycleDto> GetStateAsync( | r.RiderUserId == booking.RiderUserId
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:1499 | public async Task<RideLifecycleDto> GetStateAsync( | RiderUserId =
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:1500 | public async Task<RideLifecycleDto> GetStateAsync( | Convert.ToInt32(booking.RiderUserId),
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:1627 | private void AddEvent( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RideLifecycle\RideLifecycleService.cs:1638 | private void AddEvent( | UserId = userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\IRiderTripPlanService.cs:9 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\IRiderTripPlanService.cs:15 | type initialization | int userId
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\IRiderTripPlanService.cs:20 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\IRiderTripPlanService.cs:26 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\IRiderTripPlanService.cs:33 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:34 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:49 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | .AnyAsync(u => u.UserId == userId);
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:59 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | // Preferences validate karna
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:60 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | await ValidatePreferencesAsync(
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:61 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:69 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | plan.UserId = userId;
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:78 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | // Journey preferences attach karna
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:79 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | AddPreferences(plan, request);
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:98 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | GetMyTripPlansAsync(int userId)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:103 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | .Where(p => p.UserId == userId)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:127 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:135 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | p.UserId == userId
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:153 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:170 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | p.UserId == userId
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:182 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | await EnsureNoRideRequestsAsync(plan);
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:184 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | // New preferences validate karna
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:185 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | await ValidatePreferencesAsync(
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:186 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:190 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | // Purani journey preferences remove karna
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:191 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | _db.Set<JourneyPreference>()
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:193 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | plan.JourneyPreferences.ToList()
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:196 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | plan.JourneyPreferences.Clear();
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:201 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | // Purane preference records remove karna
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:204 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | // Updated preferences add karna
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:205 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | AddPreferences(plan, request);
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:221 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:233 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | p.UserId == userId
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:251 | public RiderTripPlanService(customDbContext db, IOptions<JourneyTimingOptions> timing) | await EnsureNoRideRequestsAsync(plan);
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:390 | private static void ValidateRequest( | // Preferences ki list validate karna
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:391 | private static void ValidateRequest( | if (request.Preferences == null ||
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:392 | private static void ValidateRequest( | request.Preferences.Count > 20)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:396 | private static void ValidateRequest( | "Invalid preference list."
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:403 | private static void ValidateRequest( | // 7. VALIDATE PREFERENCES
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:406 | private async Task ValidatePreferencesAsync( | private async Task ValidatePreferencesAsync(
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:407 | private async Task ValidatePreferencesAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:410 | private async Task ValidatePreferencesAsync( | // Duplicate preference IDs check karne ke liye
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:414 | private async Task ValidatePreferencesAsync( | foreach (var input in request.Preferences)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:417 | private async Task ValidatePreferencesAsync( | input.PreferenceId <= 0 ||
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:418 | private async Task ValidatePreferencesAsync( | !usedIds.Add(input.PreferenceId))
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:422 | private async Task ValidatePreferencesAsync( | "Duplicate or invalid preference."
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:426 | private async Task ValidatePreferencesAsync( | // Preference database se retrieve karna
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:427 | private async Task ValidatePreferencesAsync( | var preference =
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:428 | private async Task ValidatePreferencesAsync( | await _db.Set<Preference>()
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:430 | private async Task ValidatePreferencesAsync( | p.PreferenceId ==
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:431 | private async Task ValidatePreferencesAsync( | input.PreferenceId &&
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:432 | private async Task ValidatePreferencesAsync( | (p.CreatedByUserId == null ||
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:433 | private async Task ValidatePreferencesAsync( | p.CreatedByUserId == userId)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:436 | private async Task ValidatePreferencesAsync( | if (preference == null)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:440 | private async Task ValidatePreferencesAsync( | "Preference not found."
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:444 | private async Task ValidatePreferencesAsync( | // Boolean preference validate karna
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:445 | private async Task ValidatePreferencesAsync( | if (preference.ValueType == "Boolean")
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:452 | private async Task ValidatePreferencesAsync( | "Boolean preference value is required."
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:457 | private async Task ValidatePreferencesAsync( | // Number preference validate karna
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:458 | private async Task ValidatePreferencesAsync( | else if (preference.ValueType == "Number")
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:466 | private async Task ValidatePreferencesAsync( | "Valid numeric preference is required."
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:475 | private async Task ValidatePreferencesAsync( | "Unsupported preference type."
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:478 | private async Task ValidatePreferencesAsync( | // Smoking preference ki ID database se lena
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:479 | private async Task ValidatePreferencesAsync( | int smokingPreferenceId = await _db.Set<Preference>()
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:481 | private async Task ValidatePreferencesAsync( | p.PreferenceCode == "JOURNEY_SMOKING_ALLOWED" &&
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:482 | private async Task ValidatePreferencesAsync( | p.CreatedByUserId == null)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:483 | private async Task ValidatePreferencesAsync( | .Select(p => p.PreferenceId)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:486 | private async Task ValidatePreferencesAsync( | if (smokingPreferenceId == 0)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:490 | private async Task ValidatePreferencesAsync( | "Smoking preference is not configured."
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:494 | private async Task ValidatePreferencesAsync( | // Driver ya rider ne smoking preference select ki hai
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:495 | private async Task ValidatePreferencesAsync( | if (!usedIds.Contains(smokingPreferenceId))
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:499 | private async Task ValidatePreferencesAsync( | "Smoking preference is required."
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:564 | private static void SetTripPlanDetails( | // 9. ADD JOURNEY PREFERENCES
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:567 | private static void AddPreferences( | private static void AddPreferences(
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:571 | private static void AddPreferences( | foreach (var input in request.Preferences)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:573 | private static void AddPreferences( | JourneyPreference preference =
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:574 | private static void AddPreferences( | new JourneyPreference();
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:576 | private static void AddPreferences( | preference.PreferenceId =
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:577 | private static void AddPreferences( | input.PreferenceId;
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:579 | private static void AddPreferences( | preference.BooleanValue =
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:582 | private static void AddPreferences( | preference.NumberValue =
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:585 | private static void AddPreferences( | // Yeh preference rider plan ki hai
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:587 | private static void AddPreferences( | preference.RideShareId = null;
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:588 | private static void AddPreferences( | preference.AllowCompromise = input.AllowCompromise;
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:590 | private static void AddPreferences( | plan.JourneyPreferences.Add(
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:591 | private static void AddPreferences( | preference
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:630 | private async Task EnsureNoRideRequestsAsync( | private async Task EnsureNoRideRequestsAsync(
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:638 | private async Task EnsureNoRideRequestsAsync( | p.RideRequests.Any()
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:658 | private async Task EnsureNoRideRequestsAsync( | // Trip plan ke saath preferences load karna
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:660 | private async Task EnsureNoRideRequestsAsync( | .Include(p => p.JourneyPreferences);
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:700 | private static TripPlanResponseDto MapResponse( | result.UserId = plan.UserId ?? 0;
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:738 | private static TripPlanResponseDto MapResponse( | // Saved preferences return karna
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:739 | private static TripPlanResponseDto MapResponse( | foreach (var preference in
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:740 | private static TripPlanResponseDto MapResponse( | plan.JourneyPreferences)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:742 | private static TripPlanResponseDto MapResponse( | if (!preference.PreferenceId.HasValue)
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:747 | private static TripPlanResponseDto MapResponse( | result.Preferences.Add(
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:748 | private static TripPlanResponseDto MapResponse( | new RidePreferenceInputDto
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:750 | private static TripPlanResponseDto MapResponse( | PreferenceId =
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:751 | private static TripPlanResponseDto MapResponse( | preference.PreferenceId.Value,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:754 | private static TripPlanResponseDto MapResponse( | preference.BooleanValue,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:757 | private static TripPlanResponseDto MapResponse( | preference.NumberValue,
D:\fyp_Humrah\fyp_Humrah\Services\RideManagement\RiderTripPlan\RiderTripPlanService.cs:758 | private static TripPlanResponseDto MapResponse( | AllowCompromise=preference.AllowCompromise,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\DriverPreferenceCatalog.cs:4 | type initialization | public static class DriverPreferenceCatalog
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\DriverPreferenceCatalog.cs:6 | type initialization | // Driver profile ke allowed preference codes
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\DriverPreferenceResult.cs:4 | type initialization | public enum DriverPreferenceResult
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\DriverPreferenceResult.cs:8 | type initialization | InvalidPreference
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\IProfileService.cs:7 | public Task<MyProfileDto?> GetMyProfileAsync(int userId); | public Task<MyProfileDto?> GetMyProfileAsync(int userId);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\IProfileService.cs:9 | public Task<MyProfileDto?> GetMyProfileAsync(int userId); | Task<string?> GetModeAsync(int userId);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\IProfileService.cs:10 | public Task<MyProfileDto?> GetMyProfileAsync(int userId); | Task<ModeChangeResult> ChangeModeAsync(int userId, string mode);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\IProfileService.cs:12 | public Task<bool> UpdatePersonalInfoAsync(int userId,UpdatePersonalInfoDto request); | public Task<bool> UpdatePersonalInfoAsync(int userId,UpdatePersonalInfoDto request);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\IProfileService.cs:14 | public Task<bool> UpdatePersonalInfoAsync(int userId,UpdatePersonalInfoDto request); | Task<List<EmergencyContactDto>> GetEmergencyContactsAsync(int userId);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\IProfileService.cs:16 | public Task<bool> UpdatePersonalInfoAsync(int userId,UpdatePersonalInfoDto request); | Task<AddEmergencyContactResult> AddEmergencyContactAsync(int userId,AddEmergencyContactDto request);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\IProfileService.cs:18 | public Task<bool> UpdatePersonalInfoAsync(int userId,UpdatePersonalInfoDto request); | Task<ContactChangeResult> UpdateEmergencyContactAsync(int userId,int contactId,AddEmergencyContactDto request);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\IProfileService.cs:20 | public Task<bool> UpdatePersonalInfoAsync(int userId,UpdatePersonalInfoDto request); | Task<ContactChangeResult> DeleteEmergencyContactAsync(int userId,int contactId);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\IProfileService.cs:22 | public Task<bool> UpdatePersonalInfoAsync(int userId,UpdatePersonalInfoDto request); | Task<ContactChangeResult> SetPrimaryEmergencyContactAsync(int userId,int contactId);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\IProfileService.cs:24 | public Task<bool> UpdatePersonalInfoAsync(int userId,UpdatePersonalInfoDto request); | Task<EmailUpdateResult> UpdateEmailAsync(int userId,UpdateEmailDto request);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\IProfileService.cs:27 | public Task<bool> UpdatePersonalInfoAsync(int userId,UpdatePersonalInfoDto request); | Task<PhoneUpdateResult> UpdatePhoneNumberAsync(int userId,UpdatePhoneNumberDto request);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\IProfileService.cs:28 | public Task<bool> UpdatePersonalInfoAsync(int userId,UpdatePersonalInfoDto request); | Task<EmailUpdateResult> AddEmailAsync(int userId, UpdateEmailDto request);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\IProfileService.cs:29 | public Task<bool> UpdatePersonalInfoAsync(int userId,UpdatePersonalInfoDto request); | Task<PhoneUpdateResult> AddPhoneNumberAsync(int userId, UpdatePhoneNumberDto request);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\IProfileService.cs:31 | public Task<bool> UpdatePersonalInfoAsync(int userId,UpdatePersonalInfoDto request); | Task<PasswordChangeResult> ChangePasswordAsync(int userId, ChangePasswordDto request);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\IProfileService.cs:34 | public Task<bool> UpdatePersonalInfoAsync(int userId,UpdatePersonalInfoDto request); | Task<ProfilePhotoUploadResult> UploadProfilePhotoAsync(int userId,IFormFile? image);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\IProfileService.cs:36 | public Task<bool> UpdatePersonalInfoAsync(int userId,UpdatePersonalInfoDto request); | Task<ProfilePhotoFile?> GetProfilePhotoAsync(int userId);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\IProfileService.cs:38 | public Task<bool> UpdatePersonalInfoAsync(int userId,UpdatePersonalInfoDto request); | Task<List<RiderPreferenceDto>> GetRiderPreferencesAsync(int userId);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\IProfileService.cs:40 | public Task<bool> UpdatePersonalInfoAsync(int userId,UpdatePersonalInfoDto request); | Task<RiderPreferenceResult> SaveRiderPreferencesAsync(int userId,SaveRiderPreferencesDto request);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\IProfileService.cs:42 | public Task<bool> UpdatePersonalInfoAsync(int userId,UpdatePersonalInfoDto request); | Task<List<DriverPreferenceDto>> GetDriverPreferencesAsync(int userId);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\IProfileService.cs:44 | public Task<bool> UpdatePersonalInfoAsync(int userId,UpdatePersonalInfoDto request); | Task<DriverPreferenceResult> SaveDriverPreferencesAsync(int userId,SaveDriverPreferencesDto request);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:30 | public async Task<MyProfileDto?> GetMyProfileAsync(int userId) | public async Task<MyProfileDto?> GetMyProfileAsync(int userId)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:35 | public async Task<MyProfileDto?> GetMyProfileAsync(int userId) | .FirstOrDefaultAsync(u => u.UserId == userId);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:44 | public async Task<MyProfileDto?> GetMyProfileAsync(int userId) | c.UserId == userId &&
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:73 | public async Task<MyProfileDto?> GetMyProfileAsync(int userId) | user.CurrentMode,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:78 | public async Task<MyProfileDto?> GetMyProfileAsync(int userId) | bool driverVerified = user.DriverVerified == true;
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:88 | public async Task<MyProfileDto?> GetMyProfileAsync(int userId) | v.UserId == userId &&
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:89 | public async Task<MyProfileDto?> GetMyProfileAsync(int userId) | v.IsVerified == true);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:98 | public async Task<MyProfileDto?> GetMyProfileAsync(int userId) | driverVerified &&
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:107 | public async Task<MyProfileDto?> GetMyProfileAsync(int userId) | if (!driverVerified)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:124 | public async Task<MyProfileDto?> GetMyProfileAsync(int userId) | DriverVerified = driverVerified,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:130 | public async Task<MyProfileDto?> GetMyProfileAsync(int userId) | Status = driverVerified
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:142 | public async Task<MyProfileDto?> GetMyProfileAsync(int userId) | UserId = user.UserId,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:147 | public async Task<MyProfileDto?> GetMyProfileAsync(int userId) | CurrentMode = user.CurrentMode,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:148 | public async Task<MyProfileDto?> GetMyProfileAsync(int userId) | DriverVerified = user.DriverVerified == true,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:170 | public Task<string?> GetModeAsync(int userId) => | public Task<string?> GetModeAsync(int userId) =>
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:172 | public Task<string?> GetModeAsync(int userId) => | .Where(user => user.UserId == userId)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:173 | public Task<string?> GetModeAsync(int userId) => | .Select(user => user.CurrentMode)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:176 | public async Task<ModeChangeResult> ChangeModeAsync(int userId, string mode) | public async Task<ModeChangeResult> ChangeModeAsync(int userId, string mode)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:188 | public async Task<ModeChangeResult> ChangeModeAsync(int userId, string mode) | if (!await LockProfileOwnerAsync(userId))
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:191 | public async Task<ModeChangeResult> ChangeModeAsync(int userId, string mode) | var user = await _customDbContext.Users.SingleAsync(row => row.UserId == userId);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:193 | public async Task<ModeChangeResult> ChangeModeAsync(int userId, string mode) | if (string.Equals(user.CurrentMode, selected, StringComparison.OrdinalIgnoreCase))
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:197 | public async Task<ModeChangeResult> ChangeModeAsync(int userId, string mode) | bool driving = await startedRides.AnyAsync(ride => ride.DriverUserId == userId);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:198 | public async Task<ModeChangeResult> ChangeModeAsync(int userId, string mode) | bool travelling = await _customDbContext.RideBookings.AnyAsync(booking =>
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:199 | public async Task<ModeChangeResult> ChangeModeAsync(int userId, string mode) | booking.RiderUserId == userId &&
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:208 | public async Task<ModeChangeResult> ChangeModeAsync(int userId, string mode) | user.CurrentMode = selected;
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:215 | public async Task<bool> UpdatePersonalInfoAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:219 | public async Task<bool> UpdatePersonalInfoAsync( | .FirstOrDefaultAsync(u => u.UserId == userId);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:235 | public async Task<List<EmergencyContactDto>>GetEmergencyContactsAsync(int userId) | public async Task<List<EmergencyContactDto>>GetEmergencyContactsAsync(int userId)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:240 | public async Task<List<EmergencyContactDto>>GetEmergencyContactsAsync(int userId) | c.UserId == userId &&
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:257 | public async Task<List<EmergencyContactDto>>GetEmergencyContactsAsync(int userId) | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:262 | public async Task<List<EmergencyContactDto>>GetEmergencyContactsAsync(int userId) | bool userExists = await LockProfileOwnerAsync(userId);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:269 | public async Task<List<EmergencyContactDto>>GetEmergencyContactsAsync(int userId) | .Where(c => c.UserId == userId && c.IsActive == true)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:285 | public async Task<List<EmergencyContactDto>>GetEmergencyContactsAsync(int userId) | UserId = userId,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:301 | public async Task<ContactChangeResult> UpdateEmergencyContactAsync(int userId,int contactId,AddEmergencyContactDto request) | public async Task<ContactChangeResult> UpdateEmergencyContactAsync(int userId,int contactId,AddEmergencyContactDto request)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:304 | public async Task<ContactChangeResult> UpdateEmergencyContactAsync(int userId,int contactId,AddEmergencyContactDto request) | if (!await LockProfileOwnerAsync(userId))
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:311 | public async Task<ContactChangeResult> UpdateEmergencyContactAsync(int userId,int contactId,AddEmergencyContactDto request) | c.UserId == userId &&
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:321 | public async Task<ContactChangeResult> UpdateEmergencyContactAsync(int userId,int contactId,AddEmergencyContactDto request) | .Where(c => c.UserId == userId && c.ContactId != contactId && c.IsActive == true)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:340 | public async Task<ContactChangeResult> DeleteEmergencyContactAsync(int userId,int contactId) | public async Task<ContactChangeResult> DeleteEmergencyContactAsync(int userId,int contactId)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:343 | public async Task<ContactChangeResult> DeleteEmergencyContactAsync(int userId,int contactId) | if (!await LockProfileOwnerAsync(userId))
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:349 | public async Task<ContactChangeResult> DeleteEmergencyContactAsync(int userId,int contactId) | c.UserId == userId &&
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:392 | public async Task<ContactChangeResult> SetPrimaryEmergencyContactAsync(int userId,int contactId) | public async Task<ContactChangeResult> SetPrimaryEmergencyContactAsync(int userId,int contactId)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:395 | public async Task<ContactChangeResult> SetPrimaryEmergencyContactAsync(int userId,int contactId) | if (!await LockProfileOwnerAsync(userId))
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:401 | public async Task<ContactChangeResult> SetPrimaryEmergencyContactAsync(int userId,int contactId) | c.UserId == userId &&
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:423 | private async Task<bool> LockProfileOwnerAsync(int userId) | private async Task<bool> LockProfileOwnerAsync(int userId)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:426 | private async Task<bool> LockProfileOwnerAsync(int userId) | // Contact aur preference checks lock ke baad hi karni hain.
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:427 | private async Task<bool> LockProfileOwnerAsync(int userId) | return await AccountWriteLock.AcquireAsync(_customDbContext, userId);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:431 | public async Task<EmailUpdateResult> UpdateEmailAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:436 | public async Task<EmailUpdateResult> UpdateEmailAsync( | userId.ToString());
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:468 | public async Task<EmailUpdateResult> UpdateEmailAsync( | u.UserId != userId &&
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:481 | public async Task<EmailUpdateResult> UpdateEmailAsync( | user.SecurityStamp = Guid.NewGuid().ToString("N");
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:507 | public async Task<EmailUpdateResult> UpdateEmailAsync( | .Where(u => u.UserId == userId)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:522 | public async Task<PhoneUpdateResult> UpdatePhoneNumberAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:527 | public async Task<PhoneUpdateResult> UpdatePhoneNumberAsync( | userId.ToString());
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:551 | public async Task<PhoneUpdateResult> UpdatePhoneNumberAsync( | u.UserId != userId &&
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:564 | public async Task<PhoneUpdateResult> UpdatePhoneNumberAsync( | user.SecurityStamp = Guid.NewGuid().ToString("N");
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:583 | public async Task<PhoneUpdateResult> UpdatePhoneNumberAsync( | .Where(u => u.UserId == userId)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:595 | public async Task<EmailUpdateResult> AddEmailAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:600 | public async Task<EmailUpdateResult> AddEmailAsync( | userId.ToString());
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:627 | public async Task<EmailUpdateResult> AddEmailAsync( | u.UserId != userId &&
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:640 | public async Task<EmailUpdateResult> AddEmailAsync( | user.SecurityStamp = Guid.NewGuid().ToString("N");
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:665 | public async Task<EmailUpdateResult> AddEmailAsync( | .Where(u => u.UserId == userId)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:678 | public async Task<PhoneUpdateResult> AddPhoneNumberAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:683 | public async Task<PhoneUpdateResult> AddPhoneNumberAsync( | userId.ToString());
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:707 | public async Task<PhoneUpdateResult> AddPhoneNumberAsync( | u.UserId != userId &&
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:720 | public async Task<PhoneUpdateResult> AddPhoneNumberAsync( | user.SecurityStamp = Guid.NewGuid().ToString("N");
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:739 | public async Task<PhoneUpdateResult> AddPhoneNumberAsync( | .Where(u => u.UserId == userId)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:749 | public async Task<PasswordChangeResult> ChangePasswordAsync(int userId,ChangePasswordDto request) | public async Task<PasswordChangeResult> ChangePasswordAsync(int userId,ChangePasswordDto request)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:753 | public async Task<PasswordChangeResult> ChangePasswordAsync(int userId,ChangePasswordDto request) | userId.ToString());
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:790 | public async Task<ProfilePhotoUploadResult> UploadProfilePhotoAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:803 | public async Task<ProfilePhotoUploadResult> UploadProfilePhotoAsync( | .FirstOrDefaultAsync(u => u.UserId == userId);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:862 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | int userId)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:867 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | .Where(u => u.UserId == userId)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:889 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | public async Task<List<RiderPreferenceDto>>
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:890 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | GetRiderPreferencesAsync(int userId)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:892 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | // 1. Allowed Rider preference codes lo
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:893 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | var allowedCodes = RiderPreferenceCatalog.AllowedCodes;
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:895 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | // 2. Master Preference table se definitions lo
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:896 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | var options = await _customDbContext.Preferences
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:899 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | p.PreferenceCode != null &&
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:900 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | allowedCodes.Contains(p.PreferenceCode))
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:901 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | .OrderBy(p => p.PreferenceId)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:904 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | // 3. Allowed preference IDs lo
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:906 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | .Select(p => p.PreferenceId)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:910 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | var saved = await _customDbContext.UserPreferences
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:913 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | up.UserId == userId &&
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:914 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | optionIds.Contains(up.PreferenceId))
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:919 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | up => up.PreferenceId);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:925 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | option.PreferenceId,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:928 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | return new RiderPreferenceDto
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:930 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | PreferenceId = option.PreferenceId,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:931 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | PreferenceCode = option.PreferenceCode,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:932 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | PreferenceName = option.PreferenceName,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:944 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | public async Task<RiderPreferenceResult>
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:945 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | SaveRiderPreferencesAsync(
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:946 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:947 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | SaveRiderPreferencesDto request)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:950 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | if (request.Preferences == null)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:951 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | return RiderPreferenceResult.InvalidPreference;
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:955 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | bool userExists = await LockProfileOwnerAsync(userId);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:958 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | return RiderPreferenceResult.UserNotFound;
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:961 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | var allowedCodes = RiderPreferenceCatalog.AllowedCodes;
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:964 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | var definitions = await _customDbContext.Preferences
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:967 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | p.PreferenceCode != null &&
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:968 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | allowedCodes.Contains(p.PreferenceCode))
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:973 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | p => p.PreferenceId);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:975 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | // 6. Same preference ID dobara na aaye
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:976 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | bool hasDuplicates = request.Preferences
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:977 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | .GroupBy(p => p.PreferenceId)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:981 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | return RiderPreferenceResult.InvalidPreference;
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:983 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | // 7. Har submitted preference validate karo
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:984 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | foreach (var item in request.Preferences)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:986 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | // Preference master table mein allowed honi chahiye
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:988 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | item.PreferenceId,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:991 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | return RiderPreferenceResult.InvalidPreference;
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:997 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | // Boolean preference ka sirf BooleanValue hona chahiye
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1005 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | return RiderPreferenceResult.InvalidPreference;
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1008 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | // Numeric preference ka sirf NumberValue hona chahiye
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1017 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | return RiderPreferenceResult.InvalidPreference;
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1023 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | return RiderPreferenceResult.InvalidPreference;
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1030 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | var existing = await _customDbContext.UserPreferences
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1032 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | up.UserId == userId &&
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1033 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | riderIds.Contains(up.PreferenceId))
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1037 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | var requested = request.Preferences.ToDictionary(
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1038 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | p => p.PreferenceId);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1044 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | row.PreferenceId, out var value))
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1052 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | _customDbContext.UserPreferences.Remove(row);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1058 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | .Select(p => p.PreferenceId)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1061 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | // 12. New user preferences add karo
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1062 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | foreach (var item in request.Preferences)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1064 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | if (existingIds.Contains(item.PreferenceId))
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1067 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | _customDbContext.UserPreferences.Add(
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1068 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | new UserPreference
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1070 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | UserId = userId,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1071 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | PreferenceId = item.PreferenceId,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1081 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | return RiderPreferenceResult.Success;
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1084 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | public async Task<List<DriverPreferenceDto>>
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1085 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | GetDriverPreferencesAsync(int userId)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1087 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | // 1. Driver ke allowed preference codes
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1088 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | var allowedCodes = DriverPreferenceCatalog.AllowedCodes;
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1091 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | var options = await _customDbContext.Preferences
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1094 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | p.PreferenceCode != null &&
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1095 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | allowedCodes.Contains(p.PreferenceCode))
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1096 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | .OrderBy(p => p.PreferenceId)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1099 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | // 3. Allowed preference IDs
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1101 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | .Select(p => p.PreferenceId)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1105 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | var saved = await _customDbContext.UserPreferences
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1108 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | up.UserId == userId &&
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1109 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | ids.Contains(up.PreferenceId))
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1110 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | .ToDictionaryAsync(up => up.PreferenceId);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1116 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | option.PreferenceId, out var selected);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1118 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | return new DriverPreferenceDto
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1120 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | PreferenceId = option.PreferenceId,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1121 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | PreferenceCode = option.PreferenceCode,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1122 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | PreferenceName = option.PreferenceName,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1130 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | public async Task<DriverPreferenceResult>
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1131 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | SaveDriverPreferencesAsync(
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1132 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1133 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | SaveDriverPreferencesDto request)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1136 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | if (request.Preferences == null)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1137 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | return DriverPreferenceResult.InvalidPreference;
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1141 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | bool userExists = await LockProfileOwnerAsync(userId);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1144 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | return DriverPreferenceResult.UserNotFound;
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1146 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | // 3. Sirf allowed Driver preferences retrieve karo
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1147 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | var allowedCodes = DriverPreferenceCatalog.AllowedCodes;
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1149 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | var definitions = await _customDbContext.Preferences
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1152 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | p.PreferenceCode != null &&
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1153 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | allowedCodes.Contains(p.PreferenceCode))
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1157 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | p => p.PreferenceId);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1159 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | // 4. Duplicate preference IDs reject karo
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1160 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | bool duplicates = request.Preferences
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1161 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | .GroupBy(p => p.PreferenceId)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1165 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | return DriverPreferenceResult.InvalidPreference;
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1167 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | // 5. Submitted preference values validate karo
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1168 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | foreach (var item in request.Preferences)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1171 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | item.PreferenceId, out var definition))
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1173 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | return DriverPreferenceResult.InvalidPreference;
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1184 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | return DriverPreferenceResult.InvalidPreference;
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1193 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | return DriverPreferenceResult.InvalidPreference;
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1197 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | return DriverPreferenceResult.InvalidPreference;
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1201 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | // 6. User ki existing Driver preferences lo
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1204 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | var existing = await _customDbContext.UserPreferences
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1206 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | up.UserId == userId &&
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1207 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | driverIds.Contains(up.PreferenceId))
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1211 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | var requested = request.Preferences
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1212 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | .ToDictionary(p => p.PreferenceId);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1218 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | row.PreferenceId, out var value))
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1225 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | // Request mein missing preference remove karo
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1226 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | _customDbContext.UserPreferences.Remove(row);
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1232 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | .Select(p => p.PreferenceId)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1235 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | // 10. Nayi preferences add karo
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1236 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | foreach (var item in request.Preferences)
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1238 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | if (existingIds.Contains(item.PreferenceId))
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1241 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | _customDbContext.UserPreferences.Add(
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1242 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | new UserPreference
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1244 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | UserId = userId,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1245 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | PreferenceId = item.PreferenceId,
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\ProfileService.cs:1255 | public async Task<ProfilePhotoFile?> GetProfilePhotoAsync( | return DriverPreferenceResult.Success;
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\RiderPreferenceCatalog.cs:4 | type initialization | public static class RiderPreferenceCatalog
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\RiderPreferenceCatalog.cs:6 | type initialization | // Rider profile mein allow ki gayi preferences
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\RiderPreferenceResult.cs:3 | type initialization | public enum RiderPreferenceResult
D:\fyp_Humrah\fyp_Humrah\Services\UserManagement\Profile\RiderPreferenceResult.cs:7 | type initialization | InvalidPreference
D:\fyp_Humrah\fyp_Humrah\Services\VehicleManagement\DriverVehicleService.cs:23 | public async Task<List<VehicleDto>> GetMyVehiclesAsync( | int userId)
D:\fyp_Humrah\fyp_Humrah\Services\VehicleManagement\DriverVehicleService.cs:28 | public async Task<List<VehicleDto>> GetMyVehiclesAsync( | .Where(v => v.UserId == userId)
D:\fyp_Humrah\fyp_Humrah\Services\VehicleManagement\DriverVehicleService.cs:29 | public async Task<List<VehicleDto>> GetMyVehiclesAsync( | .OrderBy(v => v.VehicleId)
D:\fyp_Humrah\fyp_Humrah\Services\VehicleManagement\DriverVehicleService.cs:32 | public async Task<List<VehicleDto>> GetMyVehiclesAsync( | VehicleId = v.VehicleId,
D:\fyp_Humrah\fyp_Humrah\Services\VehicleManagement\DriverVehicleService.cs:37 | public async Task<List<VehicleDto>> GetMyVehiclesAsync( | RegistrationNumber = v.RegistrationNumber,
D:\fyp_Humrah\fyp_Humrah\Services\VehicleManagement\DriverVehicleService.cs:40 | public async Task<List<VehicleDto>> GetMyVehiclesAsync( | IsVerified = v.IsVerified == true
D:\fyp_Humrah\fyp_Humrah\Services\VehicleManagement\DriverVehicleService.cs:50 | public async Task<VehicleDto?> GetVehicleByIdAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\VehicleManagement\DriverVehicleService.cs:51 | public async Task<VehicleDto?> GetVehicleByIdAsync( | int vehicleId)
D:\fyp_Humrah\fyp_Humrah\Services\VehicleManagement\DriverVehicleService.cs:53 | public async Task<VehicleDto?> GetVehicleByIdAsync( | // UserId aur VehicleId dono match honi chahiye
D:\fyp_Humrah\fyp_Humrah\Services\VehicleManagement\DriverVehicleService.cs:57 | public async Task<VehicleDto?> GetVehicleByIdAsync( | v.VehicleId == vehicleId &&
D:\fyp_Humrah\fyp_Humrah\Services\VehicleManagement\DriverVehicleService.cs:58 | public async Task<VehicleDto?> GetVehicleByIdAsync( | v.UserId == userId)
D:\fyp_Humrah\fyp_Humrah\Services\VehicleManagement\DriverVehicleService.cs:61 | public async Task<VehicleDto?> GetVehicleByIdAsync( | VehicleId = v.VehicleId,
D:\fyp_Humrah\fyp_Humrah\Services\VehicleManagement\DriverVehicleService.cs:66 | public async Task<VehicleDto?> GetVehicleByIdAsync( | RegistrationNumber = v.RegistrationNumber,
D:\fyp_Humrah\fyp_Humrah\Services\VehicleManagement\DriverVehicleService.cs:69 | public async Task<VehicleDto?> GetVehicleByIdAsync( | IsVerified = v.IsVerified == true
D:\fyp_Humrah\fyp_Humrah\Services\VehicleManagement\DriverVehicleService.cs:79 | public async Task<VehicleUpdateResult> UpdateVehicleAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\VehicleManagement\DriverVehicleService.cs:80 | public async Task<VehicleUpdateResult> UpdateVehicleAsync( | int vehicleId,
D:\fyp_Humrah\fyp_Humrah\Services\VehicleManagement\DriverVehicleService.cs:87 | public async Task<VehicleUpdateResult> UpdateVehicleAsync( | v.VehicleId == vehicleId &&
D:\fyp_Humrah\fyp_Humrah\Services\VehicleManagement\DriverVehicleService.cs:88 | public async Task<VehicleUpdateResult> UpdateVehicleAsync( | v.UserId == userId);
D:\fyp_Humrah\fyp_Humrah\Services\VehicleManagement\DriverVehicleService.cs:97 | public async Task<VehicleUpdateResult> UpdateVehicleAsync( | r.VehicleId == vehicleId);
D:\fyp_Humrah\fyp_Humrah\Services\VehicleManagement\DriverVehicleService.cs:125 | public async Task<VehicleUpdateResult> UpdateVehicleAsync( | // vehicle.IsVerified ko modify nahi karna
D:\fyp_Humrah\fyp_Humrah\Services\VehicleManagement\IDriverVehicleService.cs:9 | type initialization | Task<List<VehicleDto>> GetMyVehiclesAsync(int userId);
D:\fyp_Humrah\fyp_Humrah\Services\VehicleManagement\IDriverVehicleService.cs:12 | type initialization | Task<VehicleDto?> GetVehicleByIdAsync(int userId,int vehicleId);
D:\fyp_Humrah\fyp_Humrah\Services\VehicleManagement\IDriverVehicleService.cs:15 | type initialization | Task<VehicleUpdateResult> UpdateVehicleAsync(int userId,int vehicleId,UpdateVehicleDto request);
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:24 | private Vehicle BuildVehicle( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:29 | private Vehicle BuildVehicle( | UserId = userId,
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:34 | private Vehicle BuildVehicle( | RegistrationNumber = request.RegistrationNumber,
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:36 | private Vehicle BuildVehicle( | IsVerified = false,
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:45 | public async Task<bool> CanSubmitAsync(int userId) | public async Task<bool> CanSubmitAsync(int userId)
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:49 | public async Task<bool> CanSubmitAsync(int userId) | .FirstOrDefaultAsync(u => u.UserId == userId);
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:51 | public async Task<bool> CanSubmitAsync(int userId) | if (user == null || user.DriverVerified == true)
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:54 | public async Task<bool> CanSubmitAsync(int userId) | bool alreadySubmitted = await _db.DriverDocuments
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:57 | public async Task<bool> CanSubmitAsync(int userId) | d.UserId == userId &&
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:58 | public async Task<bool> CanSubmitAsync(int userId) | (d.VerificationStatus == "Pending" ||
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:59 | public async Task<bool> CanSubmitAsync(int userId) | d.VerificationStatus == "Approved"));
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:117 | public async Task<DriverVerificationStatusDto?> GetStatusAsync( | public async Task<DriverVerificationStatusDto?> GetStatusAsync(
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:118 | public async Task<DriverVerificationStatusDto?> GetStatusAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:124 | public async Task<DriverVerificationStatusDto?> GetStatusAsync( | u => u.UserId == userId,
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:130 | public async Task<DriverVerificationStatusDto?> GetStatusAsync( | bool verified = user.DriverVerified == true;
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:132 | public async Task<DriverVerificationStatusDto?> GetStatusAsync( | bool canSubmit = await CanSubmitAsync(userId);
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:134 | public async Task<DriverVerificationStatusDto?> GetStatusAsync( | return new DriverVerificationStatusDto
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:136 | public async Task<DriverVerificationStatusDto?> GetStatusAsync( | DriverVerified = verified,
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:143 | public async Task<int> SubmitDriverVerificationAsync( | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:150 | public async Task<int> SubmitDriverVerificationAsync( | if (userId <= 0)
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:171 | public async Task<int> SubmitDriverVerificationAsync( | string.IsNullOrWhiteSpace(request.RegistrationNumber) ||
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:177 | public async Task<int> SubmitDriverVerificationAsync( | if (string.IsNullOrWhiteSpace(request.RegistrationNumber.Replace("-", "").Replace(" ", "")))
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:180 | public async Task<int> SubmitDriverVerificationAsync( | if (request.LicenseExpiryDate is null ||
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:181 | public async Task<int> SubmitDriverVerificationAsync( | request.LicenseExpiryDate.Value.Date < DateTime.UtcNow.Date)
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:189 | public async Task<int> SubmitDriverVerificationAsync( | if (!await CanSubmitAsync(userId))
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:208 | public async Task<int> SubmitDriverVerificationAsync( | u => u.UserId == userId,
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:211 | public async Task<int> SubmitDriverVerificationAsync( | if (user == null || user.DriverVerified == true)
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:215 | public async Task<int> SubmitDriverVerificationAsync( | bool existingDocuments = await _db.DriverDocuments
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:217 | public async Task<int> SubmitDriverVerificationAsync( | d.UserId == userId &&
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:218 | public async Task<int> SubmitDriverVerificationAsync( | (d.VerificationStatus == "Pending" ||
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:219 | public async Task<int> SubmitDriverVerificationAsync( | d.VerificationStatus == "Approved"),
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:227 | public async Task<int> SubmitDriverVerificationAsync( | var vehicle = BuildVehicle(userId, request);
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:229 | public async Task<int> SubmitDriverVerificationAsync( | vehicle.IsVerified = true;
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:239 | public async Task<int> SubmitDriverVerificationAsync( | var document = new DriverDocument
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:241 | public async Task<int> SubmitDriverVerificationAsync( | UserId = userId,
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:254 | public async Task<int> SubmitDriverVerificationAsync( | => request.RegistrationNumber,
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:260 | public async Task<int> SubmitDriverVerificationAsync( | ExpiryDate = type == "LICENSE" && request.LicenseExpiryDate.HasValue
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:261 | public async Task<int> SubmitDriverVerificationAsync( | ? DateOnly.FromDateTime(request.LicenseExpiryDate.Value): null,
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:264 | public async Task<int> SubmitDriverVerificationAsync( | VerificationStatus = "Approved",
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:268 | public async Task<int> SubmitDriverVerificationAsync( | _db.DriverDocuments.Add(document);
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:272 | public async Task<int> SubmitDriverVerificationAsync( | user.DriverVerified = true;
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\DriverVerificationService.cs:280 | public async Task<int> SubmitDriverVerificationAsync( | return vehicle.VehicleId;
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\IDriverVerificationService.cs:8 | type initialization | Task<bool> CanSubmitAsync(int userId);
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\IDriverVerificationService.cs:10 | type initialization | int userId,
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\IDriverVerificationService.cs:14 | type initialization | Task<DriverVerificationStatusDto?> GetStatusAsync(
D:\fyp_Humrah\fyp_Humrah\Services\Verification\DriverVerification\IDriverVerificationService.cs:15 | type initialization | int userId,

## Independent review follow-up
The split proposals, live SQL compatibility, existing vehicle owner key and remaining approval gates are documented in [Final SQL review](HUMRAH-SQL-FINAL-REVIEW.md). The dependency inventory above is retained. The complete bundle remains REVISE; no schema was executed.
