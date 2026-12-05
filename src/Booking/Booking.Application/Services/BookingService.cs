using Booking.Application.DTOs;
using Booking.Application.Interfaces;
using Booking.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Booking.Application.Services;

public class BookingService : IBookingService
{
    private readonly IBookingDbContext _context;

    public BookingService(IBookingDbContext context)
    {
        _context = context;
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

        if (booking is null)
            return null;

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

    public Task<BookingResponse> CreateAsync(
        CreateBookingRequest request,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException(
            "Creation will be implemented after Catalog and Availability integration.");
    }

    public Task<bool> CancelAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException(
            "Cancellation will be implemented with the booking lifecycle.");
    }
}