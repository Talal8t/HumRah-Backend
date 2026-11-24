using System.Security.Claims;
using fyp_Humrah.Controllers;
using fyp_Humrah.DTOs.Rides;
using fyp_Humrah.Services.Booking.RideRequest;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Humrah.Backend.Tests;

public class RideRequestTests
{
    [Fact]
    public async Task SubmitDerivesRiderFromJwt()
    {
        var service = new Fixture();
        var response = Assert.IsType<ObjectResult>(
            await Controller(service, "7").Submit(42, new(null, null), default));
        Assert.Equal(201, response.StatusCode);
        Assert.Equal(7, service.Caller);
        Assert.Equal("Pending", Assert.IsType<RideRequestDto>(response.Value).Status);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-a-user")]
    [InlineData("0")]
    public async Task InvalidJwtSubjectDoesNotInvokeService(string? subject)
    {
        var service = new Fixture();
        Assert.IsType<UnauthorizedResult>(await Controller(service, subject).Submit(42, new(null, null), default));
        Assert.Equal(0, service.Caller);
    }

    [Theory]
    [InlineData(true, "Withdrawn")]
    [InlineData(false, "Rejected")]
    public async Task ClosePassesTheActorAndRequestedTransition(bool withdraw, string status)
    {
        var service = new Fixture();
        var controller = Controller(service, "12");
        var response = Assert.IsType<ObjectResult>(withdraw
            ? await controller.Withdraw(42, 8, default)
            : await controller.Reject(42, 8, default));
        Assert.Equal(200, response.StatusCode);
        Assert.Equal(12, service.Caller);
        Assert.Equal(status, Assert.IsType<RideRequestDto>(response.Value).Status);
    }

    [Theory]
    [InlineData("7", true)]
    [InlineData("9", false)]
    public async Task RiderCanPollOnlyTheirOwnRequest(string subject, bool found)
    {
        var service = new Fixture();
        var response = await Controller(service, subject).GetMine(42, 8, default);
        if (found)
            Assert.Equal(8, Assert.IsType<RideRequestDto>(Assert.IsType<OkObjectResult>(response).Value).RequestId);
        else
            Assert.IsType<NotFoundResult>(response);
        Assert.Equal(int.Parse(subject), service.Caller);
    }

    private static RideRequestsController Controller(Fixture service, string? subject)
    {
        var identity = new ClaimsIdentity(subject is null ? [] : [new Claim("sub", subject)]);
        return new(service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            }
        };
    }

    private sealed class Fixture : IRideRequestService
    {
        public int Caller { get; private set; }

        public Task<RideRequestResult> SubmitAsync(int rideId, int riderId, JoinRideRequest request, CancellationToken cancellationToken)
        {
            Caller = riderId;
            return Task.FromResult(new RideRequestResult(new(8, rideId, riderId, "Pending", null, null, 1, 0), 201));
        }

        public Task<RideRequestResult> CloseAsync(int rideId, int requestId, int userId, bool withdraw, CancellationToken cancellationToken)
        {
            Caller = userId;
            return Task.FromResult(new RideRequestResult(
                new(requestId, rideId, userId, withdraw ? "Withdrawn" : "Rejected", null, null, 1, 0), 200));
        }

        public Task<RideRequestDto?> GetMineAsync(int rideId, int requestId, int riderId, CancellationToken cancellationToken)
        {
            Caller = riderId;
            return Task.FromResult<RideRequestDto?>(riderId == 7
                ? new(requestId, rideId, riderId, "Pending", null, null, 1, 0) : null);
        }

        public Task<IReadOnlyList<RideRequestDto>?> ListPendingAsync(int rideId, int driverId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
