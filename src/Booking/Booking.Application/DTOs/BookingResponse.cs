using Booking.Domain.Enums;

namespace Booking.Application.DTOs;

public record BookingResponse(
    Guid Id,
    int RoomId,
    DateOnly CheckInDate,
    DateOnly CheckOutDate,
    int GuestsCount,
    decimal TotalPrice,
    BookingStatus Status,
    DateTime CreatedAtUtc);