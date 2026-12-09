using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booking.Infrastructure.Persistence.Configurations;

using Booking.Domain.Entities;
public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("bookings");

        builder.HasKey(b => b.Id);

        builder.Property(b => b.RoomId)
            .IsRequired();

        builder.Property(b => b.CheckInDate)
            .IsRequired();

        builder.Property(b => b.CheckOutDate)
            .IsRequired();

        builder.Property(b => b.GuestsCount)
            .IsRequired();

        builder.Property(b => b.TotalPrice)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(b => b.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(b => b.CreatedAtUtc)
            .IsRequired();

        builder.Property(b => b.IdempotencyKey)
            .IsRequired();

        builder.Property(b => b.RequestFingerprint)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(b => b.AvailabilityReservationId);

        builder.HasIndex(b => b.IdempotencyKey)
            .IsUnique();

        builder.HasIndex(b => b.RoomId);

        builder.HasIndex(b => new
        {
            b.RoomId,
            b.CheckInDate,
            b.CheckOutDate
        });
    }
}
