using Availability.Application.Interfaces;
using Availability.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Availability.Infrastructure.Persistence;

public sealed class ReservationRepository : IReservationRepository
{
    private readonly AvailabilityDbContext _context;

    public ReservationRepository(AvailabilityDbContext context)
    {
        _context = context;
    }

    public async Task<ReservationWriteResult> CreateIfAvailableAsync(
        RoomReservation reservation,
        CancellationToken cancellationToken = default)
    {
        var existing = await FindByOperationIdAsync(
            reservation.OperationId,
            cancellationToken);

        if (existing is not null)
            return GetReplayResult(existing, reservation.RequestFingerprint);

        if (await HasConflictingNightAsync(reservation, cancellationToken))
        {
            return new ReservationWriteResult(
                ReservationWriteOutcome.DateConflict,
                Guid.Empty);
        }

        _context.Reservations.Add(reservation);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            return new ReservationWriteResult(
                ReservationWriteOutcome.Created,
                reservation.Id);
        }
        catch (DbUpdateException exception)
            when (TryGetUniqueConstraintName(exception, out var constraintName))
        {
            DetachReservation(reservation);

            if (constraintName == "IX_room_reservations_OperationId")
            {
                existing = await FindByOperationIdAsync(
                    reservation.OperationId,
                    cancellationToken);

                if (existing is not null)
                    return GetReplayResult(existing, reservation.RequestFingerprint);

                throw;
            }

            if (constraintName == "PK_reservation_nights")
            {
                return new ReservationWriteResult(
                    ReservationWriteOutcome.DateConflict,
                    Guid.Empty);
            }

            throw;
        }
    }

    private async Task<RoomReservation?> FindByOperationIdAsync(
        Guid operationId,
        CancellationToken cancellationToken)
    {
        return await _context.Reservations
            .AsNoTracking()
            .FirstOrDefaultAsync(
                reservation => reservation.OperationId == operationId,
                cancellationToken);
    }

    private async Task<bool> HasConflictingNightAsync(
        RoomReservation reservation,
        CancellationToken cancellationToken)
    {
        return await _context.ReservedNights
            .AsNoTracking()
            .AnyAsync(
                night => night.RoomId == reservation.RoomId
                    && night.Night >= reservation.CheckInDate
                    && night.Night < reservation.CheckOutDate,
                cancellationToken);
    }

    private static bool TryGetUniqueConstraintName(
        DbUpdateException exception,
        out string constraintName)
    {
        for (var current = exception.InnerException; current is not null; current = current.InnerException)
        {
            if (current is PostgresException postgresException
                && postgresException.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                constraintName = postgresException.ConstraintName ?? string.Empty;
                return true;
            }
        }

        constraintName = string.Empty;
        return false;
    }

    private static ReservationWriteResult GetReplayResult(
        RoomReservation existing,
        string requestFingerprint)
    {
        var outcome = string.Equals(
            existing.RequestFingerprint,
            requestFingerprint,
            StringComparison.Ordinal)
            ? ReservationWriteOutcome.Replayed
            : ReservationWriteOutcome.IdempotencyKeyConflict;

        return new ReservationWriteResult(outcome, existing.Id);
    }

    private void DetachReservation(RoomReservation reservation)
    {
        foreach (var entry in _context.ChangeTracker.Entries()
            .Where(entry => ReferenceEquals(entry.Entity, reservation)
                || entry.Entity is ReservedNight night
                    && night.ReservationId == reservation.Id)
            .ToList())
        {
            entry.State = EntityState.Detached;
        }
    }
}
