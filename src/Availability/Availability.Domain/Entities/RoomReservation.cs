namespace Availability.Domain.Entities;

public sealed class RoomReservation
{
    public Guid Id { get; private set; }

    public Guid OperationId { get; private set; }

    public int RoomId { get; private set; }

    public DateOnly CheckInDate { get; private set; }

    public DateOnly CheckOutDate { get; private set; }

    public string RequestFingerprint { get; private set; } = string.Empty;

    public DateTime CreatedAtUtc { get; private set; }

    public List<ReservedNight> ReservedNights { get; private set; } = [];

    private RoomReservation()
    {
    }

    public static RoomReservation Create(
        Guid operationId,
        int roomId,
        DateOnly checkInDate,
        DateOnly checkOutDate,
        string requestFingerprint)
    {
        if (operationId == Guid.Empty)
            throw new ArgumentException("Operation ID must not be empty.", nameof(operationId));

        if (roomId <= 0)
            throw new ArgumentOutOfRangeException(nameof(roomId));

        if (checkOutDate <= checkInDate)
            throw new ArgumentException("Check-out date must be after check-in date.", nameof(checkOutDate));

        if (string.IsNullOrWhiteSpace(requestFingerprint))
            throw new ArgumentException("A request fingerprint is required.", nameof(requestFingerprint));

        var reservation = new RoomReservation
        {
            Id = Guid.NewGuid(),
            OperationId = operationId,
            RoomId = roomId,
            CheckInDate = checkInDate,
            CheckOutDate = checkOutDate,
            RequestFingerprint = requestFingerprint,
            CreatedAtUtc = DateTime.UtcNow
        };

        for (var night = checkInDate; night < checkOutDate; night = night.AddDays(1))
            reservation.ReservedNights.Add(new ReservedNight(roomId, night, reservation.Id));

        return reservation;
    }
}
