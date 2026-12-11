using Availability.Application.DTOs;

namespace Availability.Application.Interfaces;

public interface IReservationService
{
    Task<(ReservationResponse Response, bool Created)> CreateAsync(
        CreateReservationRequest request,
        Guid operationId,
        CancellationToken cancellationToken = default);
}
