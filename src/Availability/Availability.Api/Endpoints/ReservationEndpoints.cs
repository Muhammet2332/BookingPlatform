using Availability.Application.DTOs;
using Availability.Application.Exceptions;
using Availability.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Availability.Api.Endpoints;

public static class ReservationEndpoints
{
    public static void MapReservationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/availability/reservations")
            .WithTags("Availability");

        group.MapPost("/", async (
            CreateReservationRequest request,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            IReservationService service,
            CancellationToken cancellationToken) =>
        {
            if (!Guid.TryParseExact(idempotencyKey, "D", out var operationId)
                || operationId == Guid.Empty)
            {
                throw new InvalidReservationRequestException(
                    "The Idempotency-Key header must contain a non-empty UUID.");
            }

            var (response, created) = await service.CreateAsync(
                request,
                operationId,
                cancellationToken);

            IResult result = created
                ? Results.Json(response, statusCode: StatusCodes.Status201Created)
                : Results.Ok(response);

            return result;
        })
            .WithName("CreateAvailabilityReservation")
            .WithSummary("Reserve a room for a date range")
            .WithDescription("Creates an idempotent reservation if every requested night is available.");
    }
}
