using System.Net;
using System.Net.Http.Json;
using Availability.Application.DTOs;
using Xunit;

namespace Booking.Tests;

public sealed class AvailabilityReservationTests
{
    [Fact]
    public async Task CreateReservation_ReturnsReservationIdAndCreatedStatus()
    {
        using var factory = new AvailabilityApiFactory();
        using var client = factory.CreateClient();
        var operationId = Guid.NewGuid();

        using var response = await PostReservationAsync(client, operationId, CreateRequest());
        var body = await response.Content.ReadFromJsonAsync<ReservationResponse>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(body);
        Assert.NotEqual(Guid.Empty, body.ReservationId);
    }

    [Fact]
    public async Task CreateReservation_ReplayingSameOperationReturnsSameReservation()
    {
        using var factory = new AvailabilityApiFactory();
        using var client = factory.CreateClient();
        var operationId = Guid.NewGuid();
        var request = CreateRequest();

        using var firstResponse = await PostReservationAsync(client, operationId, request);
        using var replayResponse = await PostReservationAsync(client, operationId, request);
        var firstBody = await firstResponse.Content.ReadFromJsonAsync<ReservationResponse>();
        var replayBody = await replayResponse.Content.ReadFromJsonAsync<ReservationResponse>();

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, replayResponse.StatusCode);
        Assert.NotNull(firstBody);
        Assert.NotNull(replayBody);
        Assert.Equal(firstBody.ReservationId, replayBody.ReservationId);
    }

    [Fact]
    public async Task CreateReservation_OverlappingDatesForSameRoomReturnsConflict()
    {
        using var factory = new AvailabilityApiFactory();
        using var client = factory.CreateClient();
        var start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10);

        using var firstResponse = await PostReservationAsync(
            client,
            Guid.NewGuid(),
            new CreateReservationRequest(12, start, start.AddDays(3)));
        using var overlappingResponse = await PostReservationAsync(
            client,
            Guid.NewGuid(),
            new CreateReservationRequest(12, start.AddDays(2), start.AddDays(4)));

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, overlappingResponse.StatusCode);
    }

    [Fact]
    public async Task CreateReservation_AdjacentDatesForSameRoomAreAllowed()
    {
        using var factory = new AvailabilityApiFactory();
        using var client = factory.CreateClient();
        var start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10);

        using var firstResponse = await PostReservationAsync(
            client,
            Guid.NewGuid(),
            new CreateReservationRequest(12, start, start.AddDays(2)));
        using var adjacentResponse = await PostReservationAsync(
            client,
            Guid.NewGuid(),
            new CreateReservationRequest(12, start.AddDays(2), start.AddDays(4)));

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Created, adjacentResponse.StatusCode);
    }

    [Fact]
    public async Task CreateReservation_SameDatesForDifferentRoomsAreAllowed()
    {
        using var factory = new AvailabilityApiFactory();
        using var client = factory.CreateClient();
        var request = CreateRequest();

        using var firstResponse = await PostReservationAsync(client, Guid.NewGuid(), request);
        using var secondResponse = await PostReservationAsync(
            client,
            Guid.NewGuid(),
            request with { RoomId = request.RoomId + 1 });

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Created, secondResponse.StatusCode);
    }

    [Fact]
    public async Task CreateReservation_ReusingOperationIdWithDifferentRequestReturnsConflict()
    {
        using var factory = new AvailabilityApiFactory();
        using var client = factory.CreateClient();
        var operationId = Guid.NewGuid();
        var request = CreateRequest();

        using var firstResponse = await PostReservationAsync(client, operationId, request);
        using var secondResponse = await PostReservationAsync(
            client,
            operationId,
            request with { RoomId = request.RoomId + 1 });

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
    }

    [Fact]
    public async Task CreateReservation_InvalidDateRangeReturnsBadRequest()
    {
        using var factory = new AvailabilityApiFactory();
        using var client = factory.CreateClient();
        var start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10);

        using var response = await PostReservationAsync(
            client,
            Guid.NewGuid(),
            new CreateReservationRequest(12, start, start));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateReservation_StayLongerThanOneYearReturnsBadRequest()
    {
        using var factory = new AvailabilityApiFactory();
        using var client = factory.CreateClient();
        var start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10);

        using var response = await PostReservationAsync(
            client,
            Guid.NewGuid(),
            new CreateReservationRequest(12, start, start.AddDays(366)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateReservation_WithoutOperationIdReturnsBadRequest()
    {
        using var factory = new AvailabilityApiFactory();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/availability/reservations")
        {
            Content = JsonContent.Create(CreateRequest())
        };

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static CreateReservationRequest CreateRequest()
    {
        var start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10);
        return new CreateReservationRequest(12, start, start.AddDays(3));
    }

    private static Task<HttpResponseMessage> PostReservationAsync(
        HttpClient client,
        Guid operationId,
        CreateReservationRequest request)
    {
        var message = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/availability/reservations")
        {
            Content = JsonContent.Create(request)
        };
        message.Headers.Add("Idempotency-Key", operationId.ToString("D"));
        return client.SendAsync(message);
    }
}
