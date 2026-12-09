namespace Booking.Application.Interfaces;

public interface ICatalogRoomClient
{
    Task<CatalogRoom?> GetRoomAsync(
        int roomId,
        CancellationToken cancellationToken = default);
}
