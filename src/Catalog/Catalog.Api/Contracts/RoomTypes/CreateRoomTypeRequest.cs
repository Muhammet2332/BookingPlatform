
using System.ComponentModel.DataAnnotations;

namespace Catalog.Api.Contracts.RoomTypes;

public record CreateRoomTypeRequest(
    [Required]
    [StringLength(100)]
    string Name,

    [StringLength(500)]
    string Description
);
