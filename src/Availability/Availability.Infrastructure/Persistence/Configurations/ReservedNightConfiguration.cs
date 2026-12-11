using Availability.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Availability.Infrastructure.Persistence.Configurations;

public sealed class ReservedNightConfiguration : IEntityTypeConfiguration<ReservedNight>
{
    public void Configure(EntityTypeBuilder<ReservedNight> builder)
    {
        builder.ToTable("reservation_nights");

        builder.HasKey(night => new { night.RoomId, night.Night })
            .HasName("PK_reservation_nights");

        builder.Property(night => night.RoomId)
            .IsRequired();

        builder.Property(night => night.Night)
            .IsRequired();

        builder.Property(night => night.ReservationId)
            .IsRequired();

        builder.HasIndex(night => night.ReservationId);
    }
}
