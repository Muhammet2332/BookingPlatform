using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Booking.Application.Exceptions;
using Booking.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace Booking.Infrastructure.Clients;

public sealed class RoomAvailabilityHttpClient : IRoomAvailabilityClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<RoomAvailabilityHttpClient> _logger;

    public RoomAvailabilityHttpClient(
        HttpClient httpClient,
        ILogger<RoomAvailabilityHttpClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<AvailabilityReservationResult> ReserveAsync(
        Guid operationId,
        int roomId,
        DateOnly checkInDate,
        DateOnly checkOutDate,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "api/availability/reservations")
        {
            Content = JsonContent.Create(new ReserveRoomRequest(
                roomId,
                checkInDate,
                checkOutDate))
        };
        request.Headers.Add("Idempotency-Key", operationId.ToString("D"));

        using var response = await SendAsync(request, operationId, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Conflict)
            return new AvailabilityReservationResult(false, null);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning(
                "Availability returned HTTP {StatusCode} for operation {OperationId}.",
                (int)response.StatusCode,
                operationId);

            if ((int)response.StatusCode >= 500)
                throw new DependencyUnavailableException("Availability is temporarily unavailable.");

            throw new UpstreamServiceException("Availability returned an unexpected response.");
        }

        try
        {
            var result = await response.Content.ReadFromJsonAsync<ReserveRoomResponse>(
                cancellationToken: cancellationToken);

            if (result is null || result.ReservationId == Guid.Empty)
                throw new UpstreamServiceException("Availability returned an invalid reservation response.");

            return new AvailabilityReservationResult(true, result.ReservationId);
        }
        catch (JsonException exception)
        {
            _logger.LogWarning(
                exception,
                "Availability returned an invalid JSON response for operation {OperationId}.",
                operationId);
            throw new UpstreamServiceException("Availability returned an invalid response.", exception);
        }
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        Guid operationId,
        CancellationToken cancellationToken)
    {
        try
        {
            return await _httpClient.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(
                exception,
                "Availability request failed for operation {OperationId}.",
                operationId);
            throw new DependencyUnavailableException("Availability is temporarily unavailable.", exception);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(
                exception,
                "Availability request timed out for operation {OperationId}.",
                operationId);
            throw new DependencyUnavailableException("Availability request timed out.", exception);
        }
    }

    private sealed record ReserveRoomRequest(
        int RoomId,
        DateOnly CheckInDate,
        DateOnly CheckOutDate);

    private sealed record ReserveRoomResponse(Guid ReservationId);
}
