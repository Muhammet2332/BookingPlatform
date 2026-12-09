namespace Booking.Application.Interfaces;

public interface IRoomAvailabilityClient
{
    Task<AvailabilityReservationResult> ReserveAsync(
        Guid operationId,
        int roomId,
        DateOnly checkInDate,
        DateOnly checkOutDate,
        CancellationToken cancellationToken = default);
}

public sealed record AvailabilityReservationResult(
    bool IsAvailable,
    Guid? ReservationId);
