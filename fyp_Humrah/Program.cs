using fyp_Humrah.Services.Routing;
using fyp_Humrah.Services.Common.RideTracking;
using fyp_Humrah.Services.RideManagement.RideLifecycle;
using fyp_Humrah.Services.CostSharing.CostEstimation;
using fyp_Humrah.Services.CostSharing.CostAllocation;
using fyp_Humrah.Services.CostSharing.CostFinalization;
using fyp_Humrah.Services.Booking.RideRequest;
using fyp_Humrah.Services.Booking.BookingManagement;
using fyp_Humrah.Services.Booking.SeatAllocation;
using fyp_Humrah.Services.RideManagement.DriverRide;
using fyp_Humrah.Services.Matching.RideMatching;
using fyp_Humrah.Services.Matching.RouteMatching;
using fyp_humrah.Data;
using fyp_humrah.Services.Authentication.Signup;
using fyp_Humrah.Data;
using fyp_Humrah.Middleware;
using fyp_Humrah.Models.Identity;
using fyp_Humrah.Services.Authentication.Jwt;
using fyp_Humrah.Services.Authentication.Login;
using fyp_Humrah.Services.Authentication.Signup;
using fyp_Humrah.Services.Common.Ratings;
using fyp_Humrah.Services.DriverDocuments;
using fyp_Humrah.Services.FileStorage;
using fyp_Humrah.Services.ProfileActivity;
using fyp_Humrah.Services.UserManagement.Profile;
using fyp_Humrah.Services.VehicleManagement;
using fyp_Humrah.Services.Verification.DriverVerification;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
//registering the identitydbconext using sqlserver and default connectionstring
builder.Services.AddDbContext<HumrahIdentityDbContext>(
    options =>
        options.UseSqlServer(
            builder.Configuration.GetConnectionString(
                "DefaultConnection"
            )
        )
);

//registering the identity service via custom implementation of our user class wrapping
builder.Services
    .AddIdentityCore<HumrahIdentityUser>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = true;

        // Identity ka built-in email rule phone-only signup par bhi email maangta hai.
        // Signup aur profile services email verify karti hain, SQL uniqueness enforce karta hai.
        options.User.RequireUniqueEmail = false;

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

            OnTokenValidated = context =>
            {
                Console.WriteLine("JWT VALIDATED SUCCESSFULLY");

                return Task.CompletedTask;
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
//global exception handling

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddProblemDetails();

//driver verification register

builder.Services.AddScoped<IDriverVerificationService,DriverVerificationService>();

//private file storage 

builder.Services.AddScoped<IPrivateFileStorageService,PrivateFileStorageService>();
//custom dbcontext
builder.Services.AddDbContext<customDbContext>(options => options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

//profile service
builder.Services.AddScoped<IProfileService,ProfileService>();

// Driver vehicle management service
builder.Services.AddScoped<IDriverVehicleService,DriverVehicleService>();

// Driver documents retrieve/view service
builder.Services.AddScoped<IDriverDocumentService,DriverDocumentService>();

// Rider aur Driver activity service
builder.Services.AddScoped<IProfileActivityService,ProfileActivityService>();


// Completed ride ke Rider/Driver ratings
builder.Services.AddScoped<IRideRatingService,RideRatingService>();

builder.Services.AddHttpClient<IRoutingService, OsrmRoutingService>(client =>
{
    var endpoint = builder.Configuration["Routing:OsrmBaseUrl"] ?? "https://router.project-osrm.org/";
    client.BaseAddress = new Uri(endpoint.TrimEnd('/') + "/");
    // OSRM ko app ka User-Agent bhejo; khali header par request reject hoti hai.
    client.DefaultRequestHeaders.UserAgent.ParseAdd("HumRah-FYP/1.0");
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddScoped<IDriverRideService, DriverRideService>();
builder.Services.AddScoped<IRideMatchingService, RideMatchingService>();
builder.Services.AddSingleton<IRouteMatchingService, RouteMatchingService>();
builder.Services.AddScoped<IRideRequestService, RideRequestService>();
builder.Services.AddScoped<BookingItineraryService>();
builder.Services.AddScoped<RequestItineraryPreviewService>();
builder.Services.AddScoped<RideQuoteService>();
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddSingleton<ISeatAllocationService, SeatAllocationService>();
builder.Services.AddScoped<IRideLifecycleService, RideLifecycleService>();
builder.Services.AddOptions<TrackingOptions>().BindConfiguration("Tracking")
    .Validate(settings => settings.MaxSampleAgeSeconds > 0 && settings.FutureSkewSeconds >= 0 &&
        settings.StaleAfterSeconds > 0 && settings.MaxAccuracyMeters is > 0 and <= 999999 &&
        settings.MaxSpeedKmh is > 0 and <= 9999 && settings.JumpSlackMeters >= 0 &&
        settings.RouteCorridorMeters > 0 && settings.EtaCacheSeconds is > 0 and <= 120)
    .ValidateOnStart();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<RouteProgressService>();
builder.Services.AddScoped<RideTrackingService>();
builder.Services.AddScoped<IRideTrackingService>(services => services.GetRequiredService<RideTrackingService>());
builder.Services.AddScoped<EtaService>();
builder.Services.AddSingleton<ICostAllocationService, CostAllocationService>();
builder.Services.AddScoped<ICostFinalizationService, CostFinalizationService>();
builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Local Android testing HTTP par hoti hai. Development mein redirect se
// phone HTTPS dev certificate wale port par chala jata tha.
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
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

app.Run();
