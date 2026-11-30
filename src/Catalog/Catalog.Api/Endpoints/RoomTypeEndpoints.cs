using Catalog.Application.DTOs.Room_Types;
using Catalog.Api.Contracts.RoomTypes;
using Catalog.Application.Services.Interfaces;

namespace Catalog.Api.Endpoints;

public static class RoomTypeEndpoints
{
    public static void MapRoomTypeEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/room-types")
            .WithTags("Room Types");

        // GET /api/room-types
        group.MapGet("/", async (
            IRoomTypeService service,
            CancellationToken ct) =>
        {
            var result = await service.GetAllAsync(ct);
            return Results.Ok(result);
        }).WithName("GetRoomTypes")
        .WithSummary("Get all room types")
        .WithDescription("Returns a list of all room types.");

        // GET /api/room-types/{id}
        group.MapGet("/{id:int}", async (
            int id,
            IRoomTypeService service,
            CancellationToken ct) =>
        {
            var result = await service.GetByIdAsync(id, ct);

            return result is null
                ? Results.NotFound()
                : Results.Ok(result);
        })
            .WithName("GetRoomType")
            .WithSummary("Get a room type")
            .WithDescription("Returns a specific room type by its ID.");

        // POST /api/room-types
        group.MapPost("/", async (
    CreateRoomTypeRequest request,
    IRoomTypeService service,
    CancellationToken ct) =>
        {
            var dto = new CreateRoomTypeDto(
                request.Name,
                request.Description
            );

                var result = await service.CreateAsync(dto, ct);

                return Results.Created(
                    $"/api/room-types/{result.Id}",
                    result);
        })
            .WithName("CreateRoomType")
            .WithSummary("Create a room type")
            .WithDescription("Creates a new room type.");

        // PUT /api/room-types/{id}
        group.MapPut("/{id:int}", async (
    int id,
    UpdateRoomTypeRequest request,
    IRoomTypeService service,
    CancellationToken ct) =>
        {
            var dto = new UpdateRoomTypeDto(
                request.Name,
                request.Description
            );

                var result = await service.UpdateAsync(id, dto, ct);

                return result is null
                    ? Results.NotFound()
                    : Results.Ok(result);
            
        })
            .WithName("UpdateRoomType")
            .WithSummary("Update a room type")
            .WithDescription("Updates an existing room type.");

        // DELETE /api/room-types/{id}
        group.MapDelete("/{id:int}", async (
            int id,
            IRoomTypeService service,
            CancellationToken ct) =>
        {
            var deleted = await service.DeactivateAsync(id, ct);

            return deleted
                ? Results.NoContent()
                : Results.NotFound();
        })
            .WithName("DeleteRoomType")
            .WithSummary("Delete a room type")
            .WithDescription("Deletes an existing room type.");
    }
}