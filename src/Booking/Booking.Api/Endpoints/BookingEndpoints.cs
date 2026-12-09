using Booking.Application.DTOs;
using Booking.Application.Exceptions;
using Booking.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Booking.Api.Endpoints;

public static class BookingEndpoints
{
    public static void MapBookingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/bookings")
            .WithTags("Bookings");

        group.MapPost("/", async (
            CreateBookingRequest request,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            IBookingService service,
            CancellationToken cancellationToken) =>
        {
            if (!Guid.TryParseExact(idempotencyKey, "D", out var parsedKey) || parsedKey == Guid.Empty)
                throw new InvalidBookingRequestException(
                    "The Idempotency-Key header must contain a non-empty UUID.");

            var response = await service.CreateAsync(
                request,
                parsedKey,
                cancellationToken);

            return Results.Json(response, statusCode: StatusCodes.Status201Created);
        })
            .WithName("CreateBooking")
            .WithSummary("Create a booking")
            .WithDescription("Creates a booking after checking the room in Catalog and reserving availability.");
    }
}
