using System.Collections.Concurrent;
using Booking.Application.Exceptions;
using Booking.Application.Interfaces;
using Booking.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Booking.Tests;

internal sealed class BookingApiFactory : WebApplicationFactory<Booking.Api.BookingApiMarker>
{
    private readonly string _databaseName = $"booking-tests-{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:BookingDatabase"] = "Host=localhost;Database=booking_tests"
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<BookingDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<BookingDbContext>>();
            services.RemoveAll<BookingDbContext>();
            services.RemoveAll<IBookingDbContext>();
            services.AddDbContext<BookingDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));
            services.AddScoped<IBookingDbContext>(provider =>
                provider.GetRequiredService<BookingDbContext>());

            services.RemoveAll<ICatalogRoomClient>();
            services.AddSingleton<FakeCatalogRoomClient>();
            services.AddSingleton<ICatalogRoomClient>(provider =>
                provider.GetRequiredService<FakeCatalogRoomClient>());

            services.RemoveAll<IRoomAvailabilityClient>();
            services.AddSingleton<DeterministicAvailabilityAdapter>();
            services.AddSingleton<IRoomAvailabilityClient>(provider =>
                provider.GetRequiredService<DeterministicAvailabilityAdapter>());
        });
    }
}

internal sealed class FakeCatalogRoomClient : ICatalogRoomClient
{
    public CatalogRoom? Room { get; set; } = new(7, 120.25m, "Active");

    public int RequestCount { get; private set; }

    public Task<CatalogRoom?> GetRoomAsync(
        int roomId,
        CancellationToken cancellationToken = default)
    {
        RequestCount++;
        return Task.FromResult(Room is { } room && room.Id == roomId ? room : null);
    }
}

internal sealed class DeterministicAvailabilityAdapter : IRoomAvailabilityClient
{
    private readonly ConcurrentDictionary<Guid, Guid> _reservations = new();
    private int _requestCount;
    private int _lostResponseCount;

    public bool IsAvailable { get; set; } = true;

    public bool LoseFirstResponseAfterReservation { get; set; }

    public int RequestCount => Volatile.Read(ref _requestCount);

    public int ReservationCount => _reservations.Count;

    public async Task<AvailabilityReservationResult> ReserveAsync(
        Guid operationId,
        int roomId,
        DateOnly checkInDate,
        DateOnly checkOutDate,
        CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _requestCount);

        if (!IsAvailable)
            return new AvailabilityReservationResult(false, null);

        var reservationId = _reservations.GetOrAdd(operationId, _ => Guid.NewGuid());

        if (LoseFirstResponseAfterReservation
            && Interlocked.CompareExchange(ref _lostResponseCount, 1, 0) == 0)
        {
            throw new DependencyUnavailableException("Simulated lost Availability response.");
        }

        await Task.CompletedTask;
        return new AvailabilityReservationResult(true, reservationId);
    }
}
