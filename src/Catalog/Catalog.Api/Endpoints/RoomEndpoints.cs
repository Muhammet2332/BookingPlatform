using Catalog.Application.DTOs.Rooms;
using Catalog.Api.Contracts.Rooms;
using Catalog.Application.Services.Interfaces;

namespace Catalog.Api.Endpoints;

public static class RoomEndpoints
{
    public static void MapRoomEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/rooms")
            .WithTags("Rooms");

        // GET /api/rooms
        group.MapGet("/", async (
            IRoomService service,
            CancellationToken ct) =>
        {
            var result = await service.GetAllAsync(ct);
            return Results.Ok(result);
        })
            .WithName("GetRooms")
            .WithSummary("Get all rooms")
            .WithDescription("Returns a list of all rooms.");

        // GET /api/rooms/{id}
        group.MapGet("/{id:int}", async (
            int id,
            IRoomService service,
            CancellationToken ct) =>
        {
            var result = await service.GetByIdAsync(id, ct);

            return result is null
                ? Results.NotFound()
                : Results.Ok(result);
        })
            .WithName("GetRoom")
            .WithSummary("Get a room")
            .WithDescription("Returns a specific room by its ID.");

        // POST /api/rooms
        group.MapPost("/", async (
    CreateRoomRequest request,
    IRoomService service,
    CancellationToken ct) =>
        {
            var dto = new CreateRoomDto(
                request.Number,
                request.RoomTypeId,
                request.BasePricePerNight,
                request.Description
            );

            var result = await service.CreateAsync(dto, ct);

            return Results.Created(
            $"/api/rooms/{result.Id}",
                result);
        })
            .WithName("CreateRoom")
            .WithSummary("Create a room")
            .WithDescription("Creates a new room.");

        // PUT /api/rooms/{id}
        group.MapPut("/{id:int}", async (
    int id,
    UpdateRoomRequest request,
    IRoomService service,
    CancellationToken ct) =>
        {
            var dto = new UpdateRoomDto(
                request.Number,
                request.RoomTypeId,
                request.BasePricePerNight,
                request.Description,
                request.Status
            );
            
            var result = await service.UpdateAsync(id, dto, ct);

            return result is null
                ? Results.NotFound()
                : Results.Ok(result);
        })
            .WithName("UpdateRoom") 
            .WithSummary("Update a room")
            .WithDescription("Updates an existing room.");

        // DELETE /api/rooms/{id}
        group.MapDelete("/{id:int}", async (
            int id,
            IRoomService service,
            CancellationToken ct) =>
        {
            var deleted = await service.DeactivateAsync(id, ct);

            return deleted
                ? Results.NoContent()
                : Results.NotFound();
        })
            .WithName("DeleteRoom")
            .WithSummary("Delete a room")
            .WithDescription("Deletes an existing room.");
    }
}