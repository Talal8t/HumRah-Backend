using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using fyp_Humrah.Controllers;
using fyp_Humrah.DTOs.Routing;
using fyp_Humrah.Services.Routing;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace Humrah.Backend.Tests;

public class RoutePreviewHttpTests
{
    [Theory]
    [InlineData(null, 401)]
    [InlineData("invalid", 401)]
    [InlineData("12", 200)]
    public async Task PreviewEnforcesJwtSubjectAndSerializesResponse(string? subject, int expectedStatus)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            "humrah-test-only-signing-key-for-route-preview"));
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddControllers().AddApplicationPart(typeof(RoutingController).Assembly);
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                IssuerSigningKey = key,
                ValidateIssuerSigningKey = true,
                ValidIssuer = "routing-tests",
                ValidAudience = "routing-tests"
            };
        });
        builder.Services.AddSingleton<IRoutingService, FixtureRoutingService>();

        await using var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        await app.StartAsync();

        using var client = app.GetTestClient();
        if (subject is not null)
        {
            var token = new JwtSecurityToken("routing-tests", "routing-tests",
                [new Claim("sub", subject)], expires: DateTime.UtcNow.AddMinutes(5),
                signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
        }

        using var response = await client.PostAsJsonAsync("/api/routing/preview",
            new { origin = new { latitude = 33.5, longitude = 73.0 },
                destination = new { latitude = 33.7, longitude = 73.2 } });
        Assert.Equal((HttpStatusCode)expectedStatus, response.StatusCode);
        if (response.IsSuccessStatusCode)
        {
            var preview = await response.Content.ReadFromJsonAsync<RoutePreviewDto>();
            Assert.Equal("fixture-route", preview?.SelectedRouteId);
            Assert.Equal(33.5, preview?.Routes[0].Geometry[0].Latitude);
        }
    }

    private sealed class FixtureRoutingService : IRoutingService
    {
        public Task<RoutePreviewResult> PreviewAsync(RoutePreviewRequest request, CancellationToken cancellationToken)
        {
            Assert.Equal("fastest", request.RoutePreference);
            var candidate = new RouteCandidateDto("fixture-route", 1000, 120,
                [request.Origin!, request.Destination!], [new(1000, 120)]);
            return Task.FromResult(new RoutePreviewResult(
                new("osrm", DateTimeOffset.UtcNow, candidate.Id, [candidate]), null));
        }
    }
}
