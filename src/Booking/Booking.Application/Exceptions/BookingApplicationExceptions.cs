namespace Booking.Application.Exceptions;

public sealed class InvalidBookingRequestException : Exception
{
    public InvalidBookingRequestException(string message)
        : base(message)
    {
    }
}

public sealed class BookingConflictException : InvalidOperationException
{
    public BookingConflictException(string message)
        : base(message)
    {
    }
}

public sealed class DependencyUnavailableException : Exception
{
    public DependencyUnavailableException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}

public sealed class UpstreamServiceException : Exception
{
    public UpstreamServiceException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
