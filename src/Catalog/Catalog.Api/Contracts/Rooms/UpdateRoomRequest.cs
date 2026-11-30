
using Catalog.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Catalog.Api.Contracts.Rooms;

public record UpdateRoomRequest(
    [Required]
    [StringLength(20)]
    string Number,

    [Range(1, int.MaxValue)]
    int RoomTypeId,

    [Range(typeof(decimal), "0.01", "99999999.99")]
    decimal BasePricePerNight,

    [Required]
    [StringLength(1000)]
    string Description,

    [EnumDataType(typeof(RoomStatus))]
    RoomStatus Status
);
