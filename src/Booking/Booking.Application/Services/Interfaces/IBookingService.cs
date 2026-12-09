using Booking.Application.DTOs;

namespace Booking.Application.Interfaces;

public interface IBookingService
{
    Task<BookingResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BookingListItemResponse>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<BookingResponse> CreateAsync(
        CreateBookingRequest request,
        Guid idempotencyKey,
        CancellationToken cancellationToken = default);

    Task<bool> CancelAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}