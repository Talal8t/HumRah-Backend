using System.Net;
using System.Text;
using fyp_Humrah.DTOs.Routing;
using fyp_Humrah.Services.Routing;
using Xunit;

namespace Humrah.Backend.Tests;

public class RoutingTests
{
    private static readonly RoutePreviewRequest Request =
        new(new(33.5, 73.0), new(33.7, 73.2), [new(33.6, 73.1)], IncludeAlternatives: true);

    private const string Geometry = "[[73.0,33.5],[73.1,33.6],[73.2,33.7]]";

    private static string Route(string geometry, int distance, int duration) => $$"""
        {"distance":{{distance}},"duration":{{duration}},
         "geometry":{"type":"LineString","coordinates":{{geometry}}},
         "legs":[{"distance":500,"duration":30},{"distance":500,"duration":30}]}
        """;

    [Fact]
    public async Task OrdersStopsAndSelectsFastestDistinctRoute()
    {
        var handler = new Handler((message, _) =>
        {
            Assert.Contains("/73,33.5;73.1,33.6;73.2,33.7?", message.RequestUri!.OriginalString);
            Assert.Contains("alternatives=true", message.RequestUri.Query);
            return Task.FromResult(Json("""{"code":"Ok","routes":[""" +
                string.Join(',', Route("[[73,33.5],[73.02,33.56],[73.1,33.6],[73.2,33.7]]", 1100, 72),
                    Route(Geometry, 1000, 60), Route(Geometry, 1000, 60),
                    Route("[[73,33.5],[73.1,33.6],[73.3,33.75],[73.2,33.7]]", 1900, 100)) + "]}"));
        });
        var preview = Assert.IsType<RoutePreviewDto>((await Service(handler).PreviewAsync(Request, default)).Preview);
        Assert.Equal(2, preview.Routes.Count);
        Assert.Equal(preview.Routes[0].Id, preview.SelectedRouteId);
        Assert.Equal(1000d, preview.Routes[0].DistanceMeters);
        Assert.Equal(new RoutePointDto(33.6, 73.1), preview.Routes[0].Geometry[1]);
        Assert.Equal(2, preview.Routes[0].Legs.Count);
    }

    [Fact]
    public async Task DuplicateStopIsRejectedBeforeCallingProvider()
    {
        var handler = new Handler((_, _) => throw new InvalidOperationException());
        var result = await Service(handler).PreviewAsync(Request with { Stopovers = [Request.Origin] }, default);
        Assert.Equal(RoutePreviewError.InvalidInput, result.Error);
    }

    [Theory]
    [InlineData("""{"code":"NoRoute"}""", 400, RoutePreviewError.NoRoute)]
    [InlineData("""{"code":"NoSegment"}""", 400, RoutePreviewError.NoRoute)]
    [InlineData("""{"code":"Ok","routes":[null]}""", 200, RoutePreviewError.Unavailable)]
    [InlineData("invalid json", 200, RoutePreviewError.Unavailable)]
    [InlineData("", 503, RoutePreviewError.Unavailable)]
    [InlineData("", 504, RoutePreviewError.Timeout)]
    public async Task MapsProviderFailures(string body, int status, RoutePreviewError expected)
    {
        var handler = new Handler((_, _) => Task.FromResult(Json(body, (HttpStatusCode)status)));
        Assert.Equal(expected, (await Service(handler).PreviewAsync(Request, default)).Error);
    }

    [Fact]
    public async Task PreservesCallerCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var handler = new Handler((_, token) => Task.FromCanceled<HttpResponseMessage>(token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Service(handler).PreviewAsync(Request, cancellation.Token));
    }

    [Fact]
    public async Task DoesNotFabricateAnAlternative()
    {
        var handler = new Handler((_, _) => Task.FromResult(Json(
            """{"code":"Ok","routes":[""" + Route(Geometry, 1000, 60) + "]}")));
        var preview = Assert.IsType<RoutePreviewDto>((await Service(handler).PreviewAsync(Request, default)).Preview);
        Assert.Single(preview.Routes);
    }

    private static OsrmRoutingService Service(Handler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://osrm.test/") });

    private static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private sealed class Handler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            send(request, cancellationToken);
    }
}
