using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Availability.Application.DTOs;
using Availability.Application.Exceptions;
using Availability.Application.Interfaces;
using Availability.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Availability.Application.Services;

public sealed class ReservationService : IReservationService
{
    private const int MaximumStayNights = 365;

    private readonly IReservationRepository _repository;
    private readonly ILogger<ReservationService> _logger;

    public ReservationService(
        IReservationRepository repository,
        ILogger<ReservationService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<(ReservationResponse Response, bool Created)> CreateAsync(
        CreateReservationRequest request,
        Guid operationId,
        CancellationToken cancellationToken = default)
    {
        ValidateRequest(request, operationId);
        var fingerprint = CreateFingerprint(request);
        var reservation = RoomReservation.Create(
            operationId,
            request.RoomId,
            request.CheckInDate,
            request.CheckOutDate,
            fingerprint);

        var result = await _repository.CreateIfAvailableAsync(
            reservation,
            cancellationToken);

        switch (result.Outcome)
        {
            case ReservationWriteOutcome.DateConflict:
                throw new ReservationConflictException(
                    "The room is already reserved for one or more requested nights.");
            case ReservationWriteOutcome.IdempotencyKeyConflict:
                throw new ReservationConflictException(
                    "The Idempotency-Key was already used with a different request.");
            case ReservationWriteOutcome.Created:
                _logger.LogInformation(
                    "Reservation {ReservationId} created for room {RoomId}.",
                    result.ReservationId,
                    request.RoomId);
                return (new ReservationResponse(result.ReservationId), true);
            case ReservationWriteOutcome.Replayed:
                _logger.LogInformation(
                    "Returning existing reservation {ReservationId} for room {RoomId}.",
                    result.ReservationId,
                    request.RoomId);
                return (new ReservationResponse(result.ReservationId), false);
            default:
                throw new InvalidOperationException("Unknown reservation write outcome.");
        }
    }

    private static void ValidateRequest(
        CreateReservationRequest request,
        Guid operationId)
    {
        if (operationId == Guid.Empty)
            throw new InvalidReservationRequestException("A non-empty Idempotency-Key UUID is required.");

        if (request.RoomId <= 0)
            throw new InvalidReservationRequestException("RoomId must be greater than zero.");

        if (request.CheckOutDate <= request.CheckInDate)
            throw new InvalidReservationRequestException("Check-out date must be after check-in date.");

        if (request.CheckInDate < DateOnly.FromDateTime(DateTime.UtcNow))
            throw new InvalidReservationRequestException("Check-in date cannot be in the past.");

        if (request.CheckOutDate.DayNumber - request.CheckInDate.DayNumber > MaximumStayNights)
            throw new InvalidReservationRequestException(
                $"A reservation cannot exceed {MaximumStayNights} nights.");
    }

    private static string CreateFingerprint(CreateReservationRequest request)
    {
        var canonicalRequest = string.Join(
            '|',
            request.RoomId.ToString(CultureInfo.InvariantCulture),
            request.CheckInDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            request.CheckOutDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

        return Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(canonicalRequest)));
    }
}
