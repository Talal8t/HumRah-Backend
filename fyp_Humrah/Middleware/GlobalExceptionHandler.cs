using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;
using fyp_Humrah.Services.RideManagement.DriverRide;

namespace fyp_Humrah.Middleware;

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    // SQL timeout aur temporary connection errors check karo
    private static bool IsDatabaseUnavailable(Exception exception)
    {
        Exception? current = exception;

        while (current != null)
        {
            if (current is SqlException sqlException)
            {
                if (sqlException.Number is
                    -2 or 53 or 64 or 233 or 1205
                    or 1222
                    or 10053 or 10054
                    or 10060 or 10061)
                {
                    return true;
                }
            }

            // Inner exception bhi check karo
            current = current.InnerException;
        }

        return false;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken)
    {
        // 1. Client ne request cancel kar di
        if (context.RequestAborted.IsCancellationRequested)
        {
            _logger.LogInformation(
                "Request cancelled | TraceId: {TraceId}",
                context.TraceIdentifier
            );

            if (exception is not OperationCanceledException &&
                exception is not IOException)
            {
                _logger.LogWarning(
                    exception,
                    "Error during cancelled request"
                );
            }

            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = 499;
            }

            return true;
        }

        // 2. Response already start ho chuka hai
        if (context.Response.HasStarted)
        {
            return false;
        }

        // 3. Business logic exceptions
        if (exception is RideOperationException business)
        {
            context.Response.StatusCode =
                business.StatusCode;

            await context.Response.WriteAsJsonAsync(
                new
                {
                    message = business.Message
                },
                cancellationToken
            );

            return true;
        }

        // 4. SQL Server temporarily unavailable
        if (IsDatabaseUnavailable(exception))
        {
            _logger.LogWarning(
                exception,
                "Database unavailable | Path: {Path} | TraceId: {TraceId}",
                context.Request.Path,
                context.TraceIdentifier
            );

            context.Response.StatusCode =
                StatusCodes.Status503ServiceUnavailable;

            await context.Response.WriteAsJsonAsync(
                new
                {
                    message = "Database is temporarily unavailable. Please try again.",
                    code = "DATABASE_UNAVAILABLE",
                    traceId = context.TraceIdentifier
                },
                cancellationToken
            );

            return true;
        }

        // 5. Invalid HTTP request
        if (exception is BadHttpRequestException badRequest)
        {
            context.Response.StatusCode =
                badRequest.StatusCode;

            await context.Response.WriteAsJsonAsync(
                new
                {
                    message = "Invalid request."
                },
                cancellationToken
            );

            return true;
        }

        // 6. Unexpected server error
        _logger.LogError(
            exception,
            "HumRah API Error | Path: {Path} | TraceId: {TraceId}",
            context.Request.Path,
            context.TraceIdentifier
        );

        context.Response.StatusCode =
            StatusCodes.Status500InternalServerError;

        await context.Response.WriteAsJsonAsync(
            new
            {
                message = "An unexpected server error occurred.",
                traceId = context.TraceIdentifier
            },
            cancellationToken
        );

        return true;
    }
}