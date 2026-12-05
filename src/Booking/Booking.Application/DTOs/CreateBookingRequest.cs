namespace Booking.Application.DTOs;

public record CreateBookingRequest(
    int RoomId,
    DateOnly CheckInDate,
    DateOnly CheckOutDate,
    int GuestsCount);