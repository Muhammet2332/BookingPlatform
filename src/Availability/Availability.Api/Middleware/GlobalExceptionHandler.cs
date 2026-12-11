using Availability.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;

namespace Availability.Api.Middleware;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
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
            InvalidReservationRequestException or ArgumentException =>
                (StatusCodes.Status400BadRequest, "Bad Request", exception.Message),
            ReservationConflictException =>
                (StatusCodes.Status409Conflict, "Conflict", exception.Message),
            _ =>
                (StatusCodes.Status500InternalServerError,
                    "Internal Server Error",
                    "An unexpected error occurred.")
        };

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(
                exception,
                "An unexpected error occurred while processing the request.");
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
