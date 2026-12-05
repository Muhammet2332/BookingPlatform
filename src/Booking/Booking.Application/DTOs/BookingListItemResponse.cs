using Booking.Domain.Enums;

namespace Booking.Application.DTOs;

public record BookingListItemResponse(
    Guid Id,
    int RoomId,
    DateOnly CheckInDate,
    DateOnly CheckOutDate,
    BookingStatus Status);