using Availability.Domain.Entities;

namespace Availability.Application.Interfaces;

public interface IReservationRepository
{
    Task<ReservationWriteResult> CreateIfAvailableAsync(
        RoomReservation reservation,
        CancellationToken cancellationToken = default);
}

public enum ReservationWriteOutcome
{
    Created,
    Replayed,
    DateConflict,
    IdempotencyKeyConflict
}

public sealed record ReservationWriteResult(
    ReservationWriteOutcome Outcome,
    Guid ReservationId);
