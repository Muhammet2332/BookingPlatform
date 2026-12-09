using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Booking.Application.Exceptions;
using Booking.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace Booking.Infrastructure.Clients;

public sealed class CatalogRoomHttpClient : ICatalogRoomClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<CatalogRoomHttpClient> _logger;

    public CatalogRoomHttpClient(
        HttpClient httpClient,
        ILogger<CatalogRoomHttpClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<CatalogRoom?> GetRoomAsync(
        int roomId,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(roomId, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning(
                "Catalog returned HTTP {StatusCode} while looking up room {RoomId}.",
                (int)response.StatusCode,
                roomId);

            if ((int)response.StatusCode >= 500)
                throw new DependencyUnavailableException("Catalog is temporarily unavailable.");

            throw new UpstreamServiceException("Catalog returned an unexpected response.");
        }

        try
        {
            var room = await response.Content.ReadFromJsonAsync<CatalogRoomResponse>(
                cancellationToken: cancellationToken);

            if (room is null || room.Id != roomId || string.IsNullOrWhiteSpace(room.Status))
                throw new UpstreamServiceException("Catalog returned an invalid room response.");

            return new CatalogRoom(room.Id, room.BasePricePerNight, room.Status);
        }
        catch (JsonException exception)
        {
            _logger.LogWarning(
                exception,
                "Catalog returned an invalid JSON response for room {RoomId}.",
                roomId);
            throw new UpstreamServiceException("Catalog returned an invalid response.", exception);
        }
    }

    private async Task<HttpResponseMessage> SendAsync(
        int roomId,
        CancellationToken cancellationToken)
    {
        try
        {
            return await _httpClient.GetAsync(
                $"api/rooms/{roomId}",
                cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(
                exception,
                "Catalog request failed for room {RoomId}.",
                roomId);
            throw new DependencyUnavailableException("Catalog is temporarily unavailable.", exception);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(
                exception,
                "Catalog request timed out for room {RoomId}.",
                roomId);
            throw new DependencyUnavailableException("Catalog request timed out.", exception);
        }
    }

    private sealed record CatalogRoomResponse(
        int Id,
        decimal BasePricePerNight,
        string Status);
}
