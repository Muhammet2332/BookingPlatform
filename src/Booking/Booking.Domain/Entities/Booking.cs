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

    private Booking()
    {
    }

    public Booking(
        int roomId,
        DateOnly checkInDate,
        DateOnly checkOutDate,
        int guestsCount,
        decimal totalPrice)
    {
        Id = Guid.NewGuid();
        RoomId = roomId;
        CheckInDate = checkInDate;
        CheckOutDate = checkOutDate;
        GuestsCount = guestsCount;
        TotalPrice = totalPrice;
        Status = BookingStatus.Pending;
        CreatedAtUtc = DateTime.UtcNow;
    }
}
