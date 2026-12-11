using Availability.Application.Interfaces;
using Availability.Domain.Entities;
using Availability.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace Availability.Infrastructure.Persistence;

public sealed class AvailabilityDbContext : DbContext
{
    public AvailabilityDbContext(DbContextOptions<AvailabilityDbContext> options)
        : base(options)
    {
    }

    public DbSet<RoomReservation> Reservations => Set<RoomReservation>();

    public DbSet<ReservedNight> ReservedNights => Set<ReservedNight>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new RoomReservationConfiguration());
        modelBuilder.ApplyConfiguration(new ReservedNightConfiguration());
        base.OnModelCreating(modelBuilder);
    }
}
