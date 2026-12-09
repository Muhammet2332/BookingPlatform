using System.Net;
using System.Net.Http.Json;
using Booking.Application.DTOs;
using Booking.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Booking.Tests;

public sealed class BookingCreationTests
{
    [Fact]
    public async Task CreateBooking_UsesCatalogPriceAndConfirmsAvailability()
    {
        using var factory = new BookingApiFactory();
        using var client = factory.CreateClient();
        var key = Guid.NewGuid();
        var request = CreateRequest();

        using var response = await PostBookingAsync(client, key, request);
        var booking = await response.Content.ReadFromJsonAsync<BookingResponse>();
        var availability = factory.Services.GetRequiredService<DeterministicAvailabilityAdapter>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(booking);
        Assert.Equal(7, booking.RoomId);
        Assert.Equal(2, booking.GuestsCount);
        Assert.Equal(360.75m, booking.TotalPrice);
        Assert.Equal(BookingStatus.Confirmed, booking.Status);
        Assert.Equal(1, availability.ReservationCount);
    }

    [Fact]
    public async Task CreateBooking_RepeatingTheSameKeyReturnsTheOriginalBooking()
    {
        using var factory = new BookingApiFactory();
        using var client = factory.CreateClient();
        var key = Guid.NewGuid();
        var request = CreateRequest();

        using var firstResponse = await PostBookingAsync(client, key, request);
        using var secondResponse = await PostBookingAsync(client, key, request);
        var firstBooking = await firstResponse.Content.ReadFromJsonAsync<BookingResponse>();
        var secondBooking = await secondResponse.Content.ReadFromJsonAsync<BookingResponse>();
        var availability = factory.Services.GetRequiredService<DeterministicAvailabilityAdapter>();

        Assert.Equal(HttpStatusCode.Created, secondResponse.StatusCode);
        Assert.NotNull(firstBooking);
        Assert.NotNull(secondBooking);
        Assert.Equal(firstBooking.Id, secondBooking.Id);
        Assert.Equal(1, availability.RequestCount);
        Assert.Equal(1, availability.ReservationCount);
    }

    [Fact]
    public async Task CreateBooking_ReusingKeyForDifferentRequestReturnsConflict()
    {
        using var factory = new BookingApiFactory();
        using var client = factory.CreateClient();
        var key = Guid.NewGuid();

        using var firstResponse = await PostBookingAsync(client, key, CreateRequest());
        using var secondResponse = await PostBookingAsync(
            client,
            key,
            CreateRequest(guestsCount: 3));

        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
    }

    [Fact]
    public async Task CreateBooking_RetryAfterLostAvailabilityResponseReusesReservation()
    {
        using var factory = new BookingApiFactory();
        using var client = factory.CreateClient();
        var availability = factory.Services.GetRequiredService<DeterministicAvailabilityAdapter>();
        availability.LoseFirstResponseAfterReservation = true;
        var key = Guid.NewGuid();
        var request = CreateRequest();

        using var firstResponse = await PostBookingAsync(client, key, request);
        using var secondResponse = await PostBookingAsync(client, key, request);
        var booking = await secondResponse.Content.ReadFromJsonAsync<BookingResponse>();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Created, secondResponse.StatusCode);
        Assert.NotNull(booking);
        Assert.Equal(BookingStatus.Confirmed, booking.Status);
        Assert.Equal(2, availability.RequestCount);
        Assert.Equal(1, availability.ReservationCount);
    }

    [Fact]
    public async Task CreateBooking_WhenAvailabilityRejectsDatesReturnsConflictAndIsNotRetried()
    {
        using var factory = new BookingApiFactory();
        using var client = factory.CreateClient();
        var availability = factory.Services.GetRequiredService<DeterministicAvailabilityAdapter>();
        availability.IsAvailable = false;
        var key = Guid.NewGuid();
        var request = CreateRequest();

        using var firstResponse = await PostBookingAsync(client, key, request);
        using var secondResponse = await PostBookingAsync(client, key, request);

        Assert.Equal(HttpStatusCode.Conflict, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
        Assert.Equal(1, availability.RequestCount);
    }

    [Fact]
    public async Task CreateBooking_WithInvalidDateRangeReturnsBadRequest()
    {
        using var factory = new BookingApiFactory();
        using var client = factory.CreateClient();
        var checkIn = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10);
        var request = new CreateBookingRequest(7, checkIn, checkIn, 2);

        using var response = await PostBookingAsync(client, Guid.NewGuid(), request);
        var catalog = factory.Services.GetRequiredService<FakeCatalogRoomClient>();
        var availability = factory.Services.GetRequiredService<DeterministicAvailabilityAdapter>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, catalog.RequestCount);
        Assert.Equal(0, availability.RequestCount);
    }

    [Fact]
    public async Task CreateBooking_WhenCatalogDoesNotContainRoomReturnsNotFound()
    {
        using var factory = new BookingApiFactory();
        using var client = factory.CreateClient();
        var catalog = factory.Services.GetRequiredService<FakeCatalogRoomClient>();
        catalog.Room = null;

        using var response = await PostBookingAsync(client, Guid.NewGuid(), CreateRequest());
        var availability = factory.Services.GetRequiredService<DeterministicAvailabilityAdapter>();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(0, availability.RequestCount);
    }

    [Fact]
    public async Task CreateBooking_WithoutIdempotencyKeyReturnsBadRequest()
    {
        using var factory = new BookingApiFactory();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/bookings")
        {
            Content = JsonContent.Create(CreateRequest())
        };

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static CreateBookingRequest CreateRequest(int guestsCount = 2)
    {
        var checkIn = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10);
        return new CreateBookingRequest(7, checkIn, checkIn.AddDays(3), guestsCount);
    }

    private static Task<HttpResponseMessage> PostBookingAsync(
        HttpClient client,
        Guid idempotencyKey,
        CreateBookingRequest request)
    {
        var message = new HttpRequestMessage(HttpMethod.Post, "/api/bookings")
        {
            Content = JsonContent.Create(request)
        };
        message.Headers.Add("Idempotency-Key", idempotencyKey.ToString("D"));
        return client.SendAsync(message);
    }
}
