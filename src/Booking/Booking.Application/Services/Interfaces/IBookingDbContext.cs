
using Microsoft.EntityFrameworkCore;

namespace Booking.Application.Interfaces;

using Booking.Domain.Entities;

public interface IBookingDbContext
{
    DbSet<Booking> Bookings { get; }

    Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default);
}
