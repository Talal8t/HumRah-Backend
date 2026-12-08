#region 01 - Namespace imports
// Microsoft, EF Core aur HumRah ki classes import karna.

using fyp_humrah.Data;
using fyp_humrah.Services.Authentication.Signup;
using fyp_Humrah.Authentication;
using fyp_Humrah.Data;
using fyp_Humrah.DTOs.CostSharing;
using fyp_Humrah.DTOs.Matching;
using fyp_Humrah.DTOs.Notifications;
using fyp_Humrah.DTOs.RideLifecycle;
using fyp_Humrah.DTOs.RideTracking;
using fyp_Humrah.Hubs;
using fyp_Humrah.Infrastructure;
using fyp_Humrah.Middleware;
using fyp_Humrah.Models.Identity;
using fyp_Humrah.Services.Authentication.Jwt;
using fyp_Humrah.Services.Authentication.Login;
using fyp_Humrah.Services.Authentication.Signup;
using fyp_Humrah.Services.Booking.BookingManagement;
using fyp_Humrah.Services.Booking.RideRequest;
using fyp_Humrah.Services.Booking.SeatAllocation;
using fyp_Humrah.Services.Common.Messaging;
using fyp_Humrah.Services.Common.Notifications;
using fyp_Humrah.Services.Common.Ratings;
using fyp_Humrah.Services.Common.RealTime;
using fyp_Humrah.Services.Common.RideTracking;
using fyp_Humrah.Services.CostSharing.CostAllocation;
using fyp_Humrah.Services.CostSharing.CostEstimation;
using fyp_Humrah.Services.CostSharing.CostFinalization;
using fyp_Humrah.Services.CostSharing.DriverFinancialSummary;
using fyp_Humrah.Services.DriverDocuments;
using fyp_Humrah.Services.FileStorage;
using fyp_Humrah.Services.Groups;
using fyp_Humrah.Services.Matching.MatchingFilters;
using fyp_Humrah.Services.Matching.RideMatching;
using fyp_Humrah.Services.Matching.RouteMatching;
using fyp_Humrah.Services.ProfileActivity;
using fyp_Humrah.Services.RideManagement.DriverRide;
using fyp_Humrah.Services.RideManagement.RideLifecycle;
using fyp_Humrah.Services.RideManagement.RiderTripPlan;
using fyp_Humrah.Services.UserManagement.Profile;
using fyp_Humrah.Services.VehicleManagement;
using fyp_Humrah.Services.Verification.DriverVerification;
using HumRah.Locations;
using HumRah.Mapping;
using HumRah.Routing;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Threading.RateLimiting;

#endregion

#region 02 - Application builder and environment safety
// Application builder create karna aur Testing isolation/feature approval check karna.

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped<fyp_Humrah.Services.SavedPlaces.ISavedPlacesService, fyp_Humrah.Services.SavedPlaces.SavedPlacesService>();
// Testing environment mein ghalat database par write nahi karni.
if (builder.Environment.IsEnvironment("Testing"))
{
    await TestEnvironmentGuard.ConfigureAsync(builder);
}
// Development aur Production mein approved main database
// ke features activate karne ki permission.
bool approvedMain =
    (builder.Environment.IsDevelopment() ||
     builder.Environment.IsProduction())
    && builder.Configuration.GetValue<bool>(
        "MainDatabaseUpgrade:Approved"
    );

//if (approvedMain) await MainDatabaseSchemaGuard.VerifyAsync(builder.Configuration.GetConnectionString("DefaultConnection")!);

#endregion

#region 03 - Feature activation: messaging and vehicles
// Existing approved environment mein messaging aur vehicle features activate karna.

// Coordinated cutover: default false; main catalog aur existing client contract safe rahen.
builder.Services.Configure<fyp_Humrah.DTOs.Messaging.MessageIdempotencyOptions>(
    builder.Configuration.GetSection("MessageIdempotency"));
if (builder.Configuration.GetValue<bool>("MessageIdempotency:Enabled"))
{
    if (!builder.Environment.IsEnvironment("Testing") && !approvedMain)
        throw new InvalidOperationException("Message UUID cutover is Testing-only at this stage.");
    //await MessageSchemaGuard.VerifyAsync(builder.Configuration.GetConnectionString("DefaultConnection")!, approvedMain);
}
builder.Services.Configure<fyp_Humrah.DTOs.Vehicle.VehicleManagementOptions>(builder.Configuration.GetSection("VehicleManagement"));
if (builder.Configuration.GetValue<bool>("VehicleManagement:Enabled"))
{
    if (!builder.Environment.IsEnvironment("Testing") && !approvedMain)
        throw new InvalidOperationException("Vehicle completion is Testing-only pending migration approval.");
    // await fyp_Humrah.Services.VehicleManagement.VehicleSchemaGuard.VerifyAsync(builder.Configuration.GetConnectionString("DefaultConnection")!, approvedMain);
}

#endregion

#region 04 - Safety, sessions, rate limiting and journey sharing
// Emergency service, session services, request limits aur journey sharing configure karna.

builder.Services.AddScoped<fyp_Humrah.Services.Common.Emergency.IEmergencyService, fyp_Humrah.Services.Common.Emergency.EmergencyService>();
builder.Services.Configure<fyp_Humrah.Services.Authentication.Sessions.AuthCompletionOptions>(builder.Configuration.GetSection("AuthCompletion"));
builder.Services.AddScoped<fyp_Humrah.Services.Authentication.Sessions.AuthSessionService>();
builder.Services.AddSingleton<fyp_Humrah.Services.Authentication.Sessions.SessionConnections>();
builder.Services.AddScoped<fyp_Humrah.Services.Authentication.Sessions.SessionHubFilter>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddPolicy("journey-share", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "local",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 60,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
    options.AddPolicy("auth-sensitive", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "local",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});
if (builder.Configuration.GetValue<bool>("AuthCompletion:Enabled"))
{
    if (!builder.Environment.IsEnvironment("Testing") && !approvedMain)
        throw new InvalidOperationException("Session completion is Testing-only pending schema approval.");
    // await fyp_Humrah.Services.Authentication.Sessions.AuthSchemaGuard.VerifyAsync(builder.Configuration.GetConnectionString("DefaultConnection")!, approvedMain);
}
builder.Services.Configure<fyp_Humrah.Services.Common.RideSharing.JourneyShareOptions>(builder.Configuration.GetSection("JourneyShare"));
builder.Services.AddScoped<fyp_Humrah.Services.Common.RideSharing.IRideSharingService, fyp_Humrah.Services.Common.RideSharing.RideSharingService>();
if (builder.Configuration.GetValue<bool>("JourneyShare:Enabled"))
{
    if (!builder.Environment.IsEnvironment("Testing") && !approvedMain)
        throw new InvalidOperationException("Journey sharing is Testing-only pending schema approval.");
    //await fyp_Humrah.Services.Common.RideSharing.JourneyShareSchemaGuard.VerifyAsync(builder.Configuration.GetConnectionString("DefaultConnection")!, approvedMain);
}

#endregion

#region 05 - Identity database and account registration
// Identity DbContext, password rules, lockout aur signup services register karna.

// Add services to the container.
//registering the identitydbconext using sqlserver and default connectionstring
builder.Services.AddDbContext<HumrahIdentityDbContext>(
    options => options.UseSqlServer(
        builder.Configuration.GetConnectionString(
            "DefaultConnection"
        ),
        sqlOptions =>
        {
            // SQL command ko complete hone ke liye aik minute do.
            sqlOptions.CommandTimeout(60);
        }
    )
);

//registering the identity service via custom implementation of our user class wrapping
builder.Services.AddScoped<IUserValidator<HumrahIdentityUser>, OptionalEmailUserValidator>();
builder.Services
    .AddIdentityCore<HumrahIdentityUser>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = true;

        options.User.RequireUniqueEmail = true;

        options.Stores.SchemaVersion =
            IdentitySchemaVersions.Version1;

        options.Lockout.DefaultLockoutTimeSpan =
            TimeSpan.FromMinutes(15);

        options.Lockout.MaxFailedAccessAttempts = 5;

        options.Lockout.AllowedForNewUsers = true;

    })
    .AddSignInManager()//identity ki sign in manager service ko register krna which provide working like lockout and etc
    .AddEntityFrameworkStores<HumrahIdentityDbContext>().AddDefaultTokenProviders();
//signup service register
builder.Services.AddScoped<ISignupService, SignupService>();

builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();

#endregion

#region 06 - JWT authentication, login and authorization
// Token ki signature, expiry, user aur active session verify karna.

//jwt authentication register 

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException(
        "JWT key is missing."
    );

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = builder.Configuration["Jwt:Issuer"],

                ValidateAudience = true,
                ValidAudience = builder.Configuration["Jwt:Audience"],

                ValidateLifetime = true,

                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(
                    Convert.FromBase64String(jwtKey)
                ),

                ClockSkew = TimeSpan.FromSeconds(30)
            };

        options.Events = new JwtBearerEvents
        {

            OnMessageReceived = context =>
            {
                var request = context.Request;

                bool headerExists =
                    request.Headers.ContainsKey("Authorization");

                string authorization =
                    request.Headers.Authorization.ToString();

                Console.WriteLine($"PATH: {request.Path}");
                Console.WriteLine($"SCHEME: {request.Scheme}");
                Console.WriteLine($"HOST: {request.Host}");

                Console.WriteLine(
                    $"Authorization Header Exists: {headerExists}");

                Console.WriteLine(
                    $"Authorization Length: {authorization.Length}");

                Console.WriteLine(
                    $"Bearer Found: {authorization.StartsWith(
                        "Bearer ",
                        StringComparison.OrdinalIgnoreCase)}");

                return Task.CompletedTask;
            },

            OnAuthenticationFailed = context =>
            {
                Console.WriteLine(
                    $"JWT ERROR: {context.Exception.Message}"
                );

                return Task.CompletedTask;
            },

            OnTokenValidated = async context =>
            {
                // JWT ka subject isi database ke maujooda user ko represent kare.
                string? subject = context.Principal?.FindFirst("sub")?.Value;
                if (!int.TryParse(subject, out int userId) || userId <= 0)
                {
                    context.Fail("Invalid token subject.");
                    return;
                }

                var db = context.HttpContext.RequestServices
                    .GetRequiredService<customDbContext>();
                if (!await db.Users.AnyAsync(user => user.UserId == userId,
                    context.HttpContext.RequestAborted))
                {
                    context.Fail("Invalid token subject.");
                    return;
                }

                var sessions = context.HttpContext.RequestServices
                    .GetRequiredService<fyp_Humrah.Services.Authentication.Sessions.AuthSessionService>();
                if (!await sessions.IsActiveAsync(context.Principal))
                {
                    context.Fail("Session expired or revoked.");
                    return;
                }
                Console.WriteLine("JWT VALIDATED SUCCESSFULLY");
            },

            OnChallenge = context =>
            {
                Console.WriteLine("JWT CHALLENGE TRIGGERED");
                Console.WriteLine($"ERROR: {context.Error}");
                Console.WriteLine(
                    $"REASON: {context.AuthenticateFailure?.Message}"
                );

                return Task.CompletedTask;
            }
        };

    });
//loogin service 

builder.Services.AddScoped<ILoginService, LoginService>();

builder.Services.AddAuthorization();

#endregion

#region 07 - Exception handling, verification, storage and business database
// Errors handle karna, private files manage karna aur business DbContext register karna.

//global exception handling

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddProblemDetails();

//driver verification register

builder.Services.AddScoped<IDriverVerificationService, DriverVerificationService>();

//private file storage 

builder.Services.AddScoped<IPrivateFileStorageService, PrivateFileStorageService>();
//custom dbcontext
builder.Services.AddDbContext<customDbContext>(
    options => options.UseSqlServer(
        builder.Configuration.GetConnectionString(
            "DefaultConnection"
        ),
        sqlOptions =>
        {
            // SQL command ko complete hone ke liye aik minute do.
            sqlOptions.CommandTimeout(60);
        }
    )
);

#endregion

#region 08 - Profile, vehicles, documents, history and ratings
// User profile aur driver/rider ke supporting services register karna.

//profile service
builder.Services.AddScoped<IProfileService, ProfileService>();

// Driver vehicle management service
builder.Services.AddScoped<IDriverVehicleService, DriverVehicleService>();

// Driver documents retrieve/view service
builder.Services.AddScoped<IDriverDocumentService, DriverDocumentService>();

// Rider aur Driver activity service
builder.Services.AddScoped<IProfileActivityService, ProfileActivityService>();

// Completed ride ke Rider/Driver ratings
builder.Services.AddScoped<IRideRatingService, RideRatingService>();

#endregion

#region 09 - Controllers, web CORS and OpenAPI
// REST controllers aur development web access configure karna.

builder.Services.AddControllers();
builder.Services.AddCors(options =>
{
    options.AddPolicy("FlutterWebDevelopment", policy =>
        policy.WithOrigins("http://localhost:8085")
            .AllowAnyHeader()
            .AllowAnyMethod());
});
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

#endregion
// Driver ki journey financial summary service register karna.
builder.Services.AddScoped<DriverFinancialSummaryService>();
#region 10 - Offline maps, OSRM routing and location search
// Local map tiles, routing HttpClient aur location search register karna.

// Map tile service ko dependency injection mein register karna
// Interface ko uski implementation ke saath register karna
builder.Services.AddSingleton<IMapTileService, MapTileService>();
// OSRM server ka address configuration se lena
string osrmBaseUrl =
    builder.Configuration["OSRM:BaseUrl"]
    ?? throw new InvalidOperationException(
        "OSRM BaseUrl is missing."
    );

// Routing request ka timeout lena
int osrmTimeout =
    builder.Configuration.GetValue<int>(
        "OSRM:TimeoutSeconds",
        20
    );

// Routing service aur HttpClient register karna
builder.Services.AddHttpClient<
    IRoutingService,
    OsrmRoutingService>(client =>
    {
        client.BaseAddress = new Uri(osrmBaseUrl);

        client.Timeout = TimeSpan.FromSeconds(osrmTimeout);
    });
// Offline location search service register karna
builder.Services.AddSingleton<
    ILocationService,
    LocationService>();

#endregion

#region 11 - Ride publication, trip planning and matching options
// Driver ride, rider trip aur matching settings configure karna.

// Driver ride service register karna
builder.Services.AddScoped<
    IDriverRideService,
    DriverRideService>();
// Rider trip planning service register karna
builder.Services.AddScoped<
    IRiderTripPlanService,
    RiderTripPlanService>();
// Driver aur rider compatibility service
builder.Services.AddScoped<
    IMatchingFilterService,
    MatchingFilterService>();
// Matching ki settings appsettings se lena
builder.Services.AddScoped<HumRah.Routing.PlannedStopRouteService>();
builder.Services.AddOptions<MatchingOptions>()
    .Bind(
        builder.Configuration.GetSection("Matching")
    )
    .Validate(o =>
        o.DefaultDriverDetourKm >= 0 && o.DefaultDriverDetourKm <= o.MaximumDriverDetourKm &&
        o.MaximumDriverDetourKm > 0 && o.MaximumDriverDetourKm <= 100 &&
        o.RiderLocationFlexibilityMeters > 0 && o.RiderLocationFlexibilityMeters <= o.MaximumRiderLocationFlexibilityMeters &&
        double.IsFinite(o.MaximumRiderLocationFlexibilityMeters) &&
        o.StopoverCorridorKm > 0 && o.StopoverCorridorKm <= o.MaximumStopoverCorridorKm &&
        double.IsFinite(o.MaximumStopoverCorridorKm) &&
        o.MaximumPlannedExtraPercent > 0 && o.MaximumPlannedExtraPercent <= 100 &&
        o.MaximumPlannedExtraKm > 0 && double.IsFinite(o.MaximumPlannedExtraKm) &&
        double.IsFinite(o.MaximumEndpointDistanceMeters) &&
        o.MaximumEndpointDistanceMeters > 0 &&

        double.IsFinite(o.OverlapCorridorMeters) &&
        o.OverlapCorridorMeters > 0 &&

        o.MinimumOverlapPercent > 0 &&
        o.MinimumOverlapPercent <= 100 &&

        o.MinimumDriverRetentionPercent > 0 &&
        o.MinimumDriverRetentionPercent <= 100 &&

        double.IsFinite(o.MaximumSnapDistanceMeters) &&
        o.MaximumSnapDistanceMeters > 0 &&

        o.MaximumCandidates >= 1 &&
        o.MaximumCandidates <= 100 &&

        o.MaximumResults >= 1 &&
        o.MaximumResults <= o.MaximumCandidates,

        "Invalid matching configuration."
    )
    .ValidateOnStart();

#endregion

#region 12 - Cost sharing and fare calculation
// Fuel estimate, segment cost allocation aur fare finalization register karna.

// Fuel price aur vehicle average configuration
builder.Services.AddOptions<CostSharingOptions>()
    .Bind(
        builder.Configuration.GetSection("CostSharing")
    )
    .Validate(o =>
        o.FuelPricePerLiter > 0 &&
        o.DefaultFuelEfficiencyKmPerLiter > 0,

        "Invalid cost sharing configuration."
    )
    .ValidateOnStart();

// Segment based cost allocation 
builder.Services.AddSingleton<
    ICostAllocationService,
    CostAllocationService>();

// Fuel aur rider fare estimation
builder.Services.AddScoped<
    ICostEstimationService,
    CostEstimationService>();

// Cost snapshot, locking aur finalization
builder.Services.AddScoped<
    ICostFinalizationService,
    CostFinalizationService>();

#endregion

#region 13 - Compatibility, requests, seats, bookings and lifecycle
// Ride request se booking aur journey completion tak services register karna.

// Preference aur basic compatibility service
builder.Services.AddScoped<
    IMatchingFilterService,
    MatchingFilterService>();
// Ride requests aur invitations service
builder.Services.AddScoped<
    IRideRequestService,
    RideRequestService>();
// Ride ki available seats manage karna
builder.Services.AddScoped<
    ISeatAllocationService,
    SeatAllocationService>();

// Booking creation aur cancellation manage karna
builder.Services.AddScoped<
    IBookingService,
    BookingService>();

// Journey ki timing, fare settlement aur central lifecycle aik request scope mein.
builder.Services.Configure<JourneyTimingOptions>(
    builder.Configuration.GetSection("JourneyTiming"));
builder.Services.AddScoped<RideFareSettlementService>();
builder.Services.AddScoped<RideLifecycleService>();
builder.Services.AddScoped<IRideLifecycleService>(sp => sp.GetRequiredService<RideLifecycleService>());

#endregion

#region 14 - Route matching and ride recommendations
// Route compatibility, detour aur ride recommendations register karna.

// Route matching aur detour service
builder.Services.AddScoped<
    IRouteMatchingService,
    RouteMatchingService>();

// Complete recommendation service
builder.Services.AddScoped<
    IRideMatchingService,
    RideMatchingService>();

#endregion

#region 15 - GPS tracking, pickup ETA and navigation
// GPS validation, pickup estimates aur rerouting options configure karna.

// GPS tracking ki configurable settings
builder.Services.AddOptions<TrackingOptions>()
    .Bind(
        builder.Configuration.GetSection("Tracking")
    )
    .Validate(o =>

        o.StaleLocationSeconds > 0 &&

        o.MaximumFutureSeconds >= 0 &&

        o.MaximumFutureSeconds <
            o.StaleLocationSeconds &&

        o.MaximumAccuracyMeters > 0 &&

        o.MaximumAccuracyMeters <= 100 &&

        o.NavigationAccuracyMeters > 0 &&

        o.NavigationAccuracyMeters <=
            o.MaximumAccuracyMeters &&

        o.RiderEarlyTrackingMinutes > 0,

        "Invalid tracking configuration."
    )
    .ValidateOnStart();

// Live GPS tracking service register karna
builder.Services.AddScoped<
    IRideTrackingService,
    RideTrackingService>();

// Dynamic pickup ETA ki configurable settings
builder.Services.AddOptions<PickupEtaOptions>()
    .Bind(builder.Configuration.GetSection("PickupEta"))
    .Validate(o =>
        o.RefreshSeconds > 0 &&
        o.StaleSeconds > o.RefreshSeconds &&
        o.PickupDwellSeconds >= 0 &&
        o.DropoffDwellSeconds >= 0 &&
        o.DriverStopDwellSeconds >= 0 &&
        double.IsFinite(o.MaximumSnapDistanceMeters) &&
        o.MaximumSnapDistanceMeters > 0,
        "Invalid pickup ETA configuration.")
    .ValidateOnStart();

// Multi-passenger pickup estimate service
builder.Services.AddScoped<IPickupEtaService, PickupEtaService>();

// Automatic navigation aur rerouting ki settings
builder.Services.AddOptions<NavigationOptions>()
    .Bind(builder.Configuration.GetSection("Navigation"))
    .Validate(o =>
        double.IsFinite(o.OffRouteMeters) && o.OffRouteMeters > 0 &&
        o.RequiredOffRouteFixes >= 2 && o.RequiredOffRouteFixes <= 10 &&
        o.MaximumFixGapSeconds > 0 && o.RerouteCooldownSeconds > 0 &&
        double.IsFinite(o.MaximumSnapDistanceMeters) &&
        o.MaximumSnapDistanceMeters >= o.OffRouteMeters &&
        double.IsFinite(o.BacktrackMeters) && o.BacktrackMeters >= 0 &&
        double.IsFinite(o.MinimumLookAheadMeters) && o.MinimumLookAheadMeters > 0 &&
        double.IsFinite(o.MaximumProgressSpeedMps) && o.MaximumProgressSpeedMps > 0,
        "Invalid navigation configuration.")
    .ValidateOnStart();

// Active route aur automatic rerouting service
builder.Services.AddScoped<IRideNavigationService, RideNavigationService>();

#endregion

#region 16 - SignalR and real-time authentication
// Real-time connections aur authorized hub token handling configure karna.

// AddSignalR: Hub, connection manager aur transports register karna.
// Negotiation: client/server supported transport choose karte hain.
// WebSocket preferred hai; client support par fallback depend karega.
builder.Services.AddSignalR(options =>
{
    options.AddFilter<fyp_Humrah.Services.Authentication.Sessions.SessionHubFilter>();
    // KeepAlive: connection idle ho toh bhi server ping bhejta hai.
    options.KeepAliveInterval = TimeSpan.FromSeconds(15);

    // Timeout: client se activity na aaye toh stale connection close.
    options.ClientTimeoutInterval = TimeSpan.FromSeconds(30);

    // Handshake: SignalR protocol establish karne ki time limit.
    options.HandshakeTimeout = TimeSpan.FromSeconds(15);

    // Client se bohat bara message receive nahi karna (16 KiB).
    options.MaximumReceiveMessageSize = 16 * 1024;

    // Production errors mein stack trace expose nahi karni.
    options.EnableDetailedErrors = false;
});

// Singleton: provider stateless hai, har connection ka sub read karega.
builder.Services.AddSingleton<IUserIdProvider, SignalRUserIdProvider>();

// Scoped publisher: current operation mein service use karna.
builder.Services.AddScoped<IRealtimeService, RealtimeService>();

// Existing JWT configuration ko preserve karte hue hub support add.
builder.Services.PostConfigure<JwtBearerOptions>(
    JwtBearerDefaults.AuthenticationScheme, options =>
    {
        var previous = options.Events.OnMessageReceived;
        options.Events.OnMessageReceived = async context =>
        {
            // Existing authentication handler pehle execute karna.
            await previous(context);
            if (context.Result != null ||
                !string.IsNullOrEmpty(context.Token))
                return;

            // Authorization header ko query token se overwrite nahi karna.
            if (context.Request.Headers.ContainsKey("Authorization"))
                return;

            // Sirf exact SignalR transport endpoint par token allow.
            if (string.Equals(context.Request.Path.Value,
                "/hubs/humrah", StringComparison.OrdinalIgnoreCase))
            {
                var token = context.Request.Query["access_token"];
                if (token.Count == 1 &&
                    !string.IsNullOrWhiteSpace(token[0]))
                    context.Token = token[0];
            }
        };
    });

#endregion

#region 17 - Flutter Web allowed origins
// Existing extended development CORS policy preserve karna.

// Flutter Web ke allowed origins
builder.Services.AddCors(options =>
{
    options.AddPolicy("FlutterWebDevelopment", policy =>
    {
        policy.WithOrigins(
            "http://localhost:3000",
            "http://127.0.0.1:3000",
            "http://localhost:8085",
            "http://localhost:3001"
        )
        .AllowAnyHeader()
        .AllowAnyMethod();
    });
});

#endregion
builder.Services.AddScoped<GroupMessagingService>();
#region 18 - Notifications, messaging and regular groups
// Background notification worker, ride messaging aur group services register karna.

// Options validation: invalid retry timings par startup reject.
builder.Services.AddOptions<NotificationOptions>()
    .Bind(builder.Configuration.GetSection("Notifications"))
    .Validate(o => o.PollSeconds >= 1 && o.PollSeconds <= 60 &&
        o.BatchSize >= 1 && o.BatchSize <= 100 &&
        o.SendTimeoutSeconds >= 1 && o.SendTimeoutSeconds <= 10 &&
        o.RetrySeconds != null && o.RetrySeconds.Length >= 1 &&
        o.RetrySeconds.Length <= 10 &&
        o.RetrySeconds.All(s => s > o.SendTimeoutSeconds && s <= 3600),
        "Invalid notification options.")
    .ValidateOnStart();

// Scoped: current request/worker transaction ka DbContext share karega.
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<RideNotificationService>();
builder.Services.AddScoped<RideReminderService>();
// HostedService: application lifetime ke saath worker run hoga.
// Roman Urdu: read-only smoke check mein worker band; normal demo mein default true.
if (builder.Configuration.GetValue<bool>("Notifications:WorkerEnabled", true))
    builder.Services.AddHostedService<NotificationDeliveryWorker>();

// Scoped: har HTTP request apna service aur DbContext scope use karegi.
// Notification service bhi isi scope ki transaction share karegi.
builder.Services.AddScoped<IRideMessagingService, RideMessagingService>();

// Group service aur shared visibility policy scoped lifetime mein.
// DbContext har HTTP request ke scope mein share hota hai.
builder.Services.AddScoped<IGroupService, GroupService>();
builder.Services.AddScoped<GroupRideAccessService>();

#endregion

#region 19 - Build application and initialize testing evidence
// Application build karna, test evidence register karna aur PBF content type setup karna.

var app = builder.Build();
if (app.Environment.IsEnvironment("Testing"))
{
    TestEnvironmentGuard.RegisterSetupEvidence(app);
}
// Glyph PBF files ka content type register karna
var contentTypeProvider =
    new FileExtensionContentTypeProvider();

contentTypeProvider.Mappings[".pbf"] =
    "application/x-protobuf";

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

#endregion

#region 20 - HTTP request pipeline and security middleware
// HTTPS, routing, CORS, static files, authentication aur authorization ka existing order preserve karna.

// USB testing ke liye sirf Development aur loopback request par HTTP allow karo.
var allowLocalHttp = app.Environment.IsEnvironment("Testing") ||
    (app.Environment.IsDevelopment() &&
     app.Configuration.GetValue<bool>("AllowLocalHttp"));
app.UseWhen(context =>
{
    var remoteIp = context.Connection.RemoteIpAddress;
    return !allowLocalHttp || remoteIp is null ||
        !System.Net.IPAddress.IsLoopback(remoteIp.IsIPv4MappedToIPv6
            ? remoteIp.MapToIPv4()
            : remoteIp);
}, branch => branch.UseHttpsRedirection());

app.UseExceptionHandler();

app.UseRouting();

// Chrome ki cross-origin requests allow karo
if (app.Environment.IsDevelopment())
{
    app.UseCors("FlutterWebDevelopment");
}

// CORS ke baad local map files serve karo
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = contentTypeProvider
});

app.UseAuthentication();

app.UseRateLimiter();

app.UseAuthorization();

#endregion

#region 21 - API endpoints and SignalR hub
// REST controllers aur authorized SignalR endpoint map karna.

app.MapControllers();

// Hub endpoint REST controllers se alag hai, port same rahega.
// JWT expire ho toh long-lived connection ko bhi close karna.
app.MapHub<HumRahHub>("/hubs/humrah", options =>
{
    options.CloseOnAuthenticationExpiration = true;
}).RequireAuthorization();
//for global exception handling and log checking
//if (app.Environment.IsDevelopment())
//{
//    app.MapGet("/api/debug/error", () =>
//    {
//        throw new InvalidOperationException(
//            "Test exception from HumRah"
//        );
//    });
//}

#endregion

#region 22 - Run application
// Web server start karna.

app.Run();

#endregion
