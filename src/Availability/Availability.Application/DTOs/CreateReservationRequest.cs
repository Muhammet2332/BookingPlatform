namespace Availability.Application.DTOs;

public sealed record CreateReservationRequest(
    int RoomId,
    DateOnly CheckInDate,
    DateOnly CheckOutDate);
