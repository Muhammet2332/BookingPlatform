namespace Availability.Domain.Entities;

public sealed class ReservedNight
{
    public int RoomId { get; private set; }

    public DateOnly Night { get; private set; }

    public Guid ReservationId { get; private set; }

    public RoomReservation Reservation { get; private set; } = null!;

    private ReservedNight()
    {
    }

    internal ReservedNight(int roomId, DateOnly night, Guid reservationId)
    {
        RoomId = roomId;
        Night = night;
        ReservationId = reservationId;
    }
}
