using Booking.Domain.Enums;

namespace Booking.Domain.Entities;

public class Booking
{
    public Guid Id { get; private set; }

    public int RoomId { get; private set; }

    public DateOnly CheckInDate { get; private set; }

    public DateOnly CheckOutDate { get; private set; }

    public int GuestsCount { get; private set; }

    public decimal TotalPrice { get; private set; }

    public BookingStatus Status { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public Guid IdempotencyKey { get; private set; }

    public string RequestFingerprint { get; private set; } = string.Empty;

    public Guid? AvailabilityReservationId { get; private set; }

    private Booking()
    {
    }

    public Booking(
        int roomId,
        DateOnly checkInDate,
        DateOnly checkOutDate,
        int guestsCount,
        decimal totalPrice,
        Guid idempotencyKey,
        string requestFingerprint)
    {
        if (roomId <= 0)
            throw new ArgumentOutOfRangeException(nameof(roomId));

        if (checkOutDate <= checkInDate)
            throw new ArgumentException("Check-out must be after check-in.", nameof(checkOutDate));

        if (guestsCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(guestsCount));

        if (totalPrice < 0)
            throw new ArgumentOutOfRangeException(nameof(totalPrice));

        if (idempotencyKey == Guid.Empty)
            throw new ArgumentException("An idempotency key is required.", nameof(idempotencyKey));

        if (string.IsNullOrWhiteSpace(requestFingerprint))
            throw new ArgumentException("A request fingerprint is required.", nameof(requestFingerprint));

        Id = Guid.NewGuid();
        RoomId = roomId;
        CheckInDate = checkInDate;
        CheckOutDate = checkOutDate;
        GuestsCount = guestsCount;
        TotalPrice = totalPrice;
        IdempotencyKey = idempotencyKey;
        RequestFingerprint = requestFingerprint;
        Status = BookingStatus.Pending;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public void Confirm(Guid availabilityReservationId)
    {
        if (Status != BookingStatus.Pending)
            throw new InvalidOperationException("Only pending bookings can be confirmed.");

        if (availabilityReservationId == Guid.Empty)
            throw new ArgumentException("A reservation ID is required.", nameof(availabilityReservationId));

        AvailabilityReservationId = availabilityReservationId;
        Status = BookingStatus.Confirmed;
    }

    public void Reject()
    {
        if (Status != BookingStatus.Pending)
            throw new InvalidOperationException("Only pending bookings can be rejected.");

        Status = BookingStatus.Rejected;
    }
}
