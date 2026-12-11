namespace Availability.Application.Exceptions;

public sealed class InvalidReservationRequestException : ArgumentException
{
    public InvalidReservationRequestException(string message)
        : base(message)
    {
    }
}

public sealed class ReservationConflictException : InvalidOperationException
{
    public ReservationConflictException(string message)
        : base(message)
    {
    }
}
