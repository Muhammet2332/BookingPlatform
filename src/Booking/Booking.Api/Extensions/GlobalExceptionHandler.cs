
using Booking.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Booking.Api.Extensions;

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            InvalidBookingRequestException or ArgumentException =>
                (StatusCodes.Status400BadRequest, "Bad Request", exception.Message),
            KeyNotFoundException =>
                (StatusCodes.Status404NotFound, "Resource not found", exception.Message),
            InvalidOperationException =>
                (StatusCodes.Status409Conflict, "Conflict", exception.Message),
            DependencyUnavailableException =>
                (StatusCodes.Status503ServiceUnavailable, "Service unavailable", exception.Message),
            UpstreamServiceException =>
                (StatusCodes.Status502BadGateway, "Invalid upstream response", exception.Message),
            _ =>
                (StatusCodes.Status500InternalServerError,
                    "Internal Server Error",
                    "An unexpected error occurred.")
        };

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(
                exception,
                "Request failed with status code {StatusCode} at {RequestPath}.",
                statusCode,
                httpContext.Request.Path);
        }
        else
        {
            _logger.LogWarning(
                "Request failed with status code {StatusCode} at {RequestPath}.",
                statusCode,
                httpContext.Request.Path);
        }

        await Results.Problem(
            statusCode: statusCode,
            title: title,
            detail: detail,
            instance: httpContext.Request.Path
        ).ExecuteAsync(httpContext);

        return true;
    }
}
