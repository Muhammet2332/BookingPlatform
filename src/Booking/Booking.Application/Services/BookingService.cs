using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Booking.Application.DTOs;
using Booking.Application.Exceptions;
using Booking.Application.Interfaces;
using Booking.Domain.Entities;
using Booking.Domain.Enums;
using BookingEntity = Booking.Domain.Entities.Booking;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Booking.Application.Services;

public class BookingService : IBookingService
{
    private readonly IBookingDbContext _context;
    private readonly ICatalogRoomClient _catalogClient;
    private readonly IRoomAvailabilityClient _availabilityClient;
    private readonly ILogger<BookingService> _logger;

    public BookingService(
        IBookingDbContext context,
        ICatalogRoomClient catalogClient,
        IRoomAvailabilityClient availabilityClient,
        ILogger<BookingService> logger)
    {
        _context = context;
        _catalogClient = catalogClient;
        _availabilityClient = availabilityClient;
        _logger = logger;
    }

    public async Task<BookingResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var booking = await _context.Bookings
            .AsNoTracking()
            .FirstOrDefaultAsync(
                b => b.Id == id,
                cancellationToken);

        return booking is null ? null : MapToResponse(booking);
    }

    public async Task<IReadOnlyList<BookingListItemResponse>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.Bookings
            .AsNoTracking()
            .Select(b => new BookingListItemResponse(
                b.Id,
                b.RoomId,
                b.CheckInDate,
                b.CheckOutDate,
                b.Status))
            .ToListAsync(cancellationToken);
    }

    public async Task<BookingResponse> CreateAsync(
        CreateBookingRequest request,
        Guid idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        ValidateRequest(request, idempotencyKey);

        var fingerprint = CreateFingerprint(request);
        var booking = await _context.Bookings.FirstOrDefaultAsync(
            b => b.IdempotencyKey == idempotencyKey,
            cancellationToken);

        if (booking is not null)
        {
            EnsureSameRequest(booking, fingerprint);
            return await ContinuePendingBookingAsync(booking, cancellationToken);
        }

        var room = await _catalogClient.GetRoomAsync(
            request.RoomId,
            cancellationToken);

        if (room is null)
            throw new KeyNotFoundException("The requested room was not found.");

        if (!string.Equals(room.Status, "Active", StringComparison.Ordinal))
            throw new BookingConflictException("The requested room is not available for booking.");

        if (room.BasePricePerNight < 0)
            throw new UpstreamServiceException("Catalog returned an invalid room price.");

        var nights = request.CheckOutDate.DayNumber - request.CheckInDate.DayNumber;
        var totalPrice = room.BasePricePerNight * nights;

        booking = new BookingEntity(
            request.RoomId,
            request.CheckInDate,
            request.CheckOutDate,
            request.GuestsCount,
            totalPrice,
            idempotencyKey,
            fingerprint);

        _context.Bookings.Add(booking);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            var existingBooking = await _context.Bookings.FirstOrDefaultAsync(
                b => b.IdempotencyKey == idempotencyKey,
                cancellationToken);

            if (existingBooking is null)
                throw;

            EnsureSameRequest(existingBooking, fingerprint);
            booking = existingBooking;
        }

        return await ContinuePendingBookingAsync(booking, cancellationToken);
    }

    public Task<bool> CancelAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException(
            "Cancellation will be implemented with the booking lifecycle.");
    }

    private async Task<BookingResponse> ContinuePendingBookingAsync(
        BookingEntity booking,
        CancellationToken cancellationToken)
    {
        if (booking.Status == BookingStatus.Rejected)
            throw new BookingConflictException("The room is not available for this booking request.");

        if (booking.Status != BookingStatus.Pending)
        {
            _logger.LogInformation(
                "Returning the existing booking {BookingId} for an idempotent request.",
                booking.Id);
            return MapToResponse(booking);
        }

        var reservation = await _availabilityClient.ReserveAsync(
            booking.Id,
            booking.RoomId,
            booking.CheckInDate,
            booking.CheckOutDate,
            cancellationToken);

        if (!reservation.IsAvailable)
        {
            booking.Reject();
            await _context.SaveChangesAsync(cancellationToken);
            throw new BookingConflictException("The room is not available for the requested dates.");
        }

        if (reservation.ReservationId is not Guid reservationId || reservationId == Guid.Empty)
            throw new UpstreamServiceException("Availability returned an invalid reservation response.");

        booking.Confirm(reservationId);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Booking {BookingId} was confirmed for room {RoomId}.",
            booking.Id,
            booking.RoomId);

        return MapToResponse(booking);
    }

    private static void ValidateRequest(
        CreateBookingRequest request,
        Guid idempotencyKey)
    {
        if (idempotencyKey == Guid.Empty)
            throw new InvalidBookingRequestException("A non-empty Idempotency-Key UUID is required.");

        if (request.RoomId <= 0)
            throw new InvalidBookingRequestException("RoomId must be greater than zero.");

        if (request.CheckOutDate <= request.CheckInDate)
            throw new InvalidBookingRequestException("Check-out date must be after check-in date.");

        if (request.CheckInDate < DateOnly.FromDateTime(DateTime.UtcNow))
            throw new InvalidBookingRequestException("Check-in date cannot be in the past.");

        if (request.GuestsCount <= 0)
            throw new InvalidBookingRequestException("GuestsCount must be greater than zero.");
    }

    private static string CreateFingerprint(CreateBookingRequest request)
    {
        var canonicalRequest = string.Join(
            '|',
            request.RoomId.ToString(CultureInfo.InvariantCulture),
            request.CheckInDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            request.CheckOutDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            request.GuestsCount.ToString(CultureInfo.InvariantCulture));

        return Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(canonicalRequest)));
    }

    private static void EnsureSameRequest(BookingEntity booking, string fingerprint)
    {
        if (!string.Equals(booking.RequestFingerprint, fingerprint, StringComparison.Ordinal))
            throw new BookingConflictException(
                "The Idempotency-Key was already used with a different request.");
    }

    private static BookingResponse MapToResponse(BookingEntity booking)
    {
        return new BookingResponse(
            booking.Id,
            booking.RoomId,
            booking.CheckInDate,
            booking.CheckOutDate,
            booking.GuestsCount,
            booking.TotalPrice,
            booking.Status,
            booking.CreatedAtUtc);
    }
}
