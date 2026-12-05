using Booking.Application.Interfaces;
using Booking.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace Booking.Infrastructure.Persistence;

using Booking.Domain.Entities;

public class BookingDbContext : DbContext, IBookingDbContext
{
    public BookingDbContext(DbContextOptions<BookingDbContext> options)
        : base(options)
    {
    }

    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new BookingConfiguration());

        base.OnModelCreating(modelBuilder);
    }
}
