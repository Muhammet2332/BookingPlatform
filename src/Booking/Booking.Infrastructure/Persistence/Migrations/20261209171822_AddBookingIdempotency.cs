using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Booking.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBookingIdempotency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AvailabilityReservationId",
                table: "bookings",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "IdempotencyKey",
                table: "bookings",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RequestFingerprint",
                table: "bookings",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE bookings SET \"IdempotencyKey\" = \"Id\", \"RequestFingerprint\" = 'legacy' " +
                "WHERE \"IdempotencyKey\" IS NULL OR \"RequestFingerprint\" IS NULL;");

            migrationBuilder.AlterColumn<Guid>(
                name: "IdempotencyKey",
                table: "bookings",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "RequestFingerprint",
                table: "bookings",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(64)",
                oldMaxLength: 64,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_bookings_IdempotencyKey",
                table: "bookings",
                column: "IdempotencyKey",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_bookings_IdempotencyKey",
                table: "bookings");

            migrationBuilder.DropColumn(
                name: "AvailabilityReservationId",
                table: "bookings");

            migrationBuilder.DropColumn(
                name: "IdempotencyKey",
                table: "bookings");

            migrationBuilder.DropColumn(
                name: "RequestFingerprint",
                table: "bookings");
        }
    }
}
