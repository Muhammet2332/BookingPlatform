using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Booking.Infrastructure.Clients;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Booking.Tests;

public sealed class ServiceHttpClientContractTests
{
    [Fact]
    public async Task CatalogClient_MapsTheCurrentRoomEndpointResponse()
    {
        var handler = new StubHttpMessageHandler((request, _) =>
        {
            Assert.Equal("/api/rooms/7", request.RequestUri?.AbsolutePath);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    "{\"id\":7,\"number\":\"101\",\"roomTypeId\":1," +
                    "\"roomTypeName\":\"Standard\",\"basePricePerNight\":120.25," +
                    "\"description\":\"Test room\",\"status\":\"Active\"}",
                    Encoding.UTF8,
                    "application/json")
            });
        });
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://catalog/")
        };
        var client = new CatalogRoomHttpClient(
            httpClient,
            NullLogger<CatalogRoomHttpClient>.Instance);

        var room = await client.GetRoomAsync(7);

        Assert.NotNull(room);
        Assert.Equal(7, room.Id);
        Assert.Equal(120.25m, room.BasePricePerNight);
        Assert.Equal("Active", room.Status);
    }

    [Fact]
    public async Task AvailabilityClient_SendsStableIdempotencyHeaderAndMapsReservation()
    {
        var operationId = Guid.NewGuid();
        var reservationId = Guid.NewGuid();
        var handler = new StubHttpMessageHandler(async (request, cancellationToken) =>
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("/api/availability/reservations", request.RequestUri?.AbsolutePath);
            Assert.Equal(operationId.ToString("D"), request.Headers.GetValues("Idempotency-Key").Single());

            var payload = await request.Content!.ReadFromJsonAsync<JsonElement>(
                cancellationToken: cancellationToken);
            Assert.Equal(7, payload.GetProperty("roomId").GetInt32());

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { reservationId })
            };
        });
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://availability/")
        };
        var client = new RoomAvailabilityHttpClient(
            httpClient,
            NullLogger<RoomAvailabilityHttpClient>.Instance);

        var result = await client.ReserveAsync(
            operationId,
            7,
            new DateOnly(2030, 4, 12),
            new DateOnly(2030, 4, 14));

        Assert.True(result.IsAvailable);
        Assert.Equal(reservationId, result.ReservationId);
    }

    [Fact]
    public async Task BookingAvailabilityClient_CanReserveThroughTheAvailabilityApi()
    {
        using var factory = new AvailabilityApiFactory();
        using var httpClient = factory.CreateClient();
        var client = new RoomAvailabilityHttpClient(
            httpClient,
            NullLogger<RoomAvailabilityHttpClient>.Instance);
        var operationId = Guid.NewGuid();
        var checkIn = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(20);

        var firstResult = await client.ReserveAsync(
            operationId,
            41,
            checkIn,
            checkIn.AddDays(2));
        var replayResult = await client.ReserveAsync(
            operationId,
            41,
            checkIn,
            checkIn.AddDays(2));
        var conflictResult = await client.ReserveAsync(
            Guid.NewGuid(),
            41,
            checkIn.AddDays(1),
            checkIn.AddDays(3));

        Assert.True(firstResult.IsAvailable);
        Assert.True(replayResult.IsAvailable);
        Assert.False(conflictResult.IsAvailable);
        Assert.NotNull(firstResult.ReservationId);
        Assert.Equal(firstResult.ReservationId, replayResult.ReservationId);
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _send;

        public StubHttpMessageHandler(
            Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send)
        {
            _send = send;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return _send(request, cancellationToken);
        }
    }
}
