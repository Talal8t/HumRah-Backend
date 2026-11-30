using System.Text.Json;
using fyp_Humrah.DTOs.Matching;
using fyp_Humrah.Models;
using fyp_Humrah.Services.Groups;
using fyp_Humrah.Services.Matching.RouteMatching;
using fyp_Humrah.Services.RideManagement.DriverRide;
using HumRah.Routing;
using Xunit;

namespace HumRah.Tests.Completion;

public class DelayedPublicRouteTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DelayedRouteIsReusedOnlyWhenOrderedInputsMatch(bool changeStops)
    {
        var first = new CoordinateDto { Latitude = 33.60, Longitude = 73.05 };
        var second = new CoordinateDto { Latitude = 33.61, Longitude = 73.06 };
        var request = new RouteRequestDto { Stopovers = [first, second] };
        var delayed = new TaskCompletionSource<RouteResponseDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        var answers = new Dictionary<string, Task<RouteResponseDto>>
        {
            [JsonSerializer.Serialize(request)] = delayed.Task
        };

        // OSRM rukay huay stop order change ho sakti hai. Jawab purani request ka hai.
        Assert.False(delayed.Task.IsCompleted);
        if (changeStops) request.Stopovers!.Reverse();
        var reply = new RouteResponseDto();
        delayed.SetResult(reply);
        var matcher = new TestMatcher(request);
        var access = new GroupRideAccessService(null!);
        Task<RideMatchDto?> Recheck() =>
            access.RecheckPublicMatchAsync(answers, new RideShare(), new RiderTripPlan(), matcher, default);

        if (changeStops)
        {
            var conflict = await Assert.ThrowsAsync<RideOperationException>(Recheck);
            Assert.Equal(409, conflict.StatusCode);
            Assert.Null(matcher.Observed);
        }
        else
        {
            await Recheck();
            Assert.Same(reply, matcher.Observed);
        }
    }

    private sealed class TestMatcher(RouteRequestDto request) : IRouteMatchingService
    {
        public RouteResponseDto? Observed { get; private set; }

        public async Task<RideMatchDto?> EvaluateWithRoutesAsync(RideShare ride, RiderTripPlan plan,
            Func<RouteRequestDto, CancellationToken, Task<RouteResponseDto>> route, CancellationToken ct)
        {
            Observed = await route(request, ct);
            return null;
        }

        public Task<RideMatchDto?> EvaluateAsync(RideShare ride, RiderTripPlan plan,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
