using Availability.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Availability.Infrastructure.Persistence.Configurations;

public sealed class RoomReservationConfiguration : IEntityTypeConfiguration<RoomReservation>
{
    public void Configure(EntityTypeBuilder<RoomReservation> builder)
    {
        builder.ToTable("room_reservations");

        builder.HasKey(reservation => reservation.Id);

        builder.Property(reservation => reservation.OperationId)
            .IsRequired();

        builder.HasIndex(reservation => reservation.OperationId)
            .IsUnique();

        builder.Property(reservation => reservation.RequestFingerprint)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(reservation => reservation.CreatedAtUtc)
            .IsRequired();

        builder.HasMany(reservation => reservation.ReservedNights)
            .WithOne(night => night.Reservation)
            .HasForeignKey(night => night.ReservationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
