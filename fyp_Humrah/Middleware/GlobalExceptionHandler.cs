
using Microsoft.AspNetCore.Diagnostics;

namespace fyp_Humrah.Middleware;

public class GlobalExceptionHandler : IExceptionHandler
{

    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken)
    {

        // Expected business conflict ko unexpected HTTP 500 nahi banana.
        if(exception is fyp_Humrah.Services.RideManagement.DriverRide.RideOperationException business)
        {
            context.Response.StatusCode=business.StatusCode;
            await context.Response.WriteAsJsonAsync(new { message=business.Message },cancellationToken);
            return true;
        }
        _logger.LogError(
            exception,
            "HumRah API Error | TraceId: {TraceId}",
            context.TraceIdentifier
        );


        context.Response.StatusCode =
            StatusCodes.Status500InternalServerError;

        await context.Response.WriteAsJsonAsync(new
        {
            Message = "An unexpected server error occurred.",
            TraceId = context.TraceIdentifier
        }, cancellationToken);

        return true;
    }

}
